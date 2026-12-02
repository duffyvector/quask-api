using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using vectorapp.ServiceBusWorker.Configuration;
using vectorapp.ServiceBusWorker.Models;

namespace vectorapp.ServiceBusWorker.Handlers;

public class EmailMessageHandler
{
    private readonly SmtpOptions _smtpOptions;
    private readonly ILogger<EmailMessageHandler> _logger;

    public EmailMessageHandler(IOptions<SmtpOptions> smtpOptions, ILogger<EmailMessageHandler> logger)
    {
        _smtpOptions = smtpOptions.Value;
        _logger = logger;
    }

    public async Task<HandleResult> HandleAsync(EmailQueueMessage message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(message.EmailTo))
            return HandleResult.Fail("EmailQueue is missing 'EmailTo'.");

        if (string.IsNullOrWhiteSpace(message.Subject) && string.IsNullOrWhiteSpace(message.Content))
            return HandleResult.Fail("EmailQueue is missing both subject and content.");

        if (string.IsNullOrWhiteSpace(_smtpOptions.Host))
            return HandleResult.Fail("SMTP host is not configured.");

        try
        {
            var mime = new MimeMessage();

            var fromAddress = string.IsNullOrWhiteSpace(message.EmailFrom)
                ? _smtpOptions.FromAddress
                : message.EmailFrom;

            if (string.IsNullOrWhiteSpace(fromAddress))
                return HandleResult.Fail("Email sender address is missing.");

            mime.From.Add(new MailboxAddress(_smtpOptions.FromName ?? string.Empty, fromAddress));
            AddAddresses(mime.To, message.EmailTo);
            AddAddresses(mime.Cc, message.EmailCC);
            AddAddresses(mime.Bcc, message.EmailBCC);

            mime.Subject = message.Subject ?? string.Empty;
            mime.Body = new BodyBuilder
            {
                HtmlBody = message.Content ?? string.Empty,
                TextBody = message.Content ?? string.Empty
            }.ToMessageBody();

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync(
                _smtpOptions.Host,
                _smtpOptions.Port,
                _smtpOptions.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto,
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(_smtpOptions.Username))
            {
                await smtp.AuthenticateAsync(_smtpOptions.Username, _smtpOptions.Password, cancellationToken);
            }

            await smtp.SendAsync(mime, cancellationToken);
            await smtp.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation("Email sent via SMTP. QueueId={QueueId} To={To}", message.Id, message.EmailTo);
            return HandleResult.Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Email send failed for QueueId={QueueId} To={To}", message.Id, message.EmailTo);
            return HandleResult.Fail(ex);
        }
    }

    private static void AddAddresses(InternetAddressList list, string? addresses)
    {
        if (string.IsNullOrWhiteSpace(addresses))
        {
            return;
        }

        foreach (var part in addresses.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            list.Add(MailboxAddress.Parse(part));
        }
    }
}
