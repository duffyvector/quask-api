using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Options;
using vectorapp.ServiceBusWorker.Configuration;
using vectorapp.ServiceBusWorker.Handlers;
using vectorapp.ServiceBusWorker.Models.Payloads;
using vectorapp.ServiceBusWorker.Resilience;
using vectorapp.ServiceBusWorker.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddEnvironmentVariables();

var configuration = builder.Configuration;

// â”€â”€ Options â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
builder.Services.Configure<ServiceBusOptions>(configuration.GetSection("ServiceBus"));
builder.Services.Configure<TwilioOptions>(configuration.GetSection("Twilio"));
builder.Services.Configure<SmtpOptions>(configuration.GetSection("Smtp"));
builder.Services.Configure<ProcessingOptions>(configuration.GetSection("Processing"));
builder.Services.Configure<ResilienceOptions>(configuration.GetSection("Resilience"));

// â”€â”€ Azure Service Bus â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
var sbConnectionString = configuration["ServiceBus:ConnectionString"]
    ?? throw new InvalidOperationException("Missing ServiceBus:ConnectionString");
builder.Services.AddSingleton(_ => new ServiceBusClient(
    sbConnectionString,
    new ServiceBusClientOptions
    {
        RetryOptions = new ServiceBusRetryOptions
        {
            Mode = ServiceBusRetryMode.Exponential,
            Delay = TimeSpan.FromSeconds(10),
            MaxDelay = TimeSpan.FromMinutes(1),
            MaxRetries = 5,
            TryTimeout = TimeSpan.FromSeconds(30)
        }
    }));

// â”€â”€ Resilience â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
builder.Services.AddSingleton<RetryPolicy>();

// â”€â”€ Handlers â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
builder.Services.AddSingleton<TextMessageHandler>();
builder.Services.AddSingleton<EmailMessageHandler>();
builder.Services.AddSingleton<InboundTextHandler>();

// â”€â”€ Background Services â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
builder.Services.AddHostedService<RealTimeOutboxProcessor>();
builder.Services.AddHostedService<BatchOutboxProcessor>();
builder.Services.AddHostedService<ScheduledMessageActivator>();
builder.Services.AddHostedService<InboundSubscriberService>();
builder.Services.AddHostedService<OutboundTextSubscriberService>();
builder.Services.AddHostedService<OutboundEmailSubscriberService>();

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var app = builder.Build();

// â”€â”€ Twilio inbound webhook â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
// URL format: POST /webhook/twilio/inbound/{tenantId}/{connectionId}
// Twilio POSTs form-encoded fields; publish to the inbound-texts Service Bus
// topic and return an empty TwiML response. InboundSubscriberService picks it
// up and routes to InboundTextHandler.
//
// Configure this URL in the Twilio console for each phone number / messaging
// service. The tenantId drives ABP/AspNetZero DB routing; the connectionId
// identifies which Twilio account/number received the message.
app.MapPost("/webhook/twilio/inbound/{tenantId:int}/{connectionId:guid}", async (
    int tenantId,
    Guid connectionId,
    HttpRequest request,
    ServiceBusClient serviceBusClient,
    IOptions<ServiceBusOptions> sbOptions,
    ILogger<Program> logger) =>
{
    var form = await request.ReadFormAsync();

    var payload = new InboundTextPayload
    {
        From     = form["From"].ToString(),
        To       = form["To"].ToString(),
        Body     = form["Body"].ToString(),
        Provider = "Twilio",
        ProviderMessageSid = form["MessageSid"].ToString(),
        ConnectionId = connectionId,
        RawFields = form.ToDictionary(k => k.Key, v => v.Value.ToString())
    };

    if (string.IsNullOrWhiteSpace(payload.From) || string.IsNullOrWhiteSpace(payload.To))
    {
        logger.LogWarning("Inbound webhook missing From/To. TenantId={TenantId} ConnectionId={ConnectionId}",
            tenantId, connectionId);
        return Results.Content("<Response/>", "application/xml");
    }

    var sbMessage = new ServiceBusMessage(JsonSerializer.Serialize(payload))
    {
        CorrelationId = Guid.NewGuid().ToString(),
        Subject       = "InboundText",
        SessionId     = payload.From,   // per-phone-number ordering in InboundSubscriberService
        ApplicationProperties =
        {
            ["TenantId"]    = tenantId.ToString(),
            ["ConnectionId"] = connectionId.ToString()
        }
    };

    var sender = serviceBusClient.CreateSender(sbOptions.Value.Topics.InboundTexts);
    await sender.SendMessageAsync(sbMessage);

    logger.LogInformation(
        "Inbound webhook queued. From={From} To={To} TenantId={TenantId} ConnectionId={ConnectionId} Sid={Sid}",
        payload.From, payload.To, tenantId, connectionId, payload.ProviderMessageSid);

    return Results.Content("<Response/>", "application/xml");
});

await app.RunAsync();
