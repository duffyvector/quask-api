using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Extensions;
using Abp.UI;
using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using vectorapp.Authorization;
using vectorapp.Authorization.Users;
using vectorapp.Configuration;
using vectorapp.crm;
using vectorapp.Messaging.Dtos;
using vectorapp.MultiTenancy;

namespace vectorapp.Messaging;

[AbpAuthorize]
public class MessagingComposerAppService(
    IRepository<MessageTemplate, Guid> messageTemplateRepository,
    IRepository<EmailTemplate, Guid> emailTemplateRepository,
    IRepository<Contact, Guid> contactRepository,
    IRepository<ContactInformation, Guid> contactInformationRepository,
    IRepository<Opportunity, Guid> opportunityRepository,
    IRepository<Appointment, Guid> appointmentRepository,
    IRepository<TemplateRecordType, Guid> templateRecordTypeRepository,
    IRepository<Connection, Guid> connectionRepository,
    IRepository<Tenant> tenantRepository,
    IRepository<User, long> userRepository,
    IRepository<TextMessageOutbox, Guid> textMessageOutboxRepository,
    IRepository<EmailQueue, Guid> emailQueueRepository,
    IConfiguration configuration)
    : vectorappAppServiceBase, IMessagingComposerAppService
{
    private static readonly Regex TokenRegex = new("{{\\s*(.*?)\\s*}}", RegexOptions.Compiled);

    private readonly IRepository<MessageTemplate, Guid> _messageTemplateRepository = messageTemplateRepository;
    private readonly IRepository<EmailTemplate, Guid> _emailTemplateRepository = emailTemplateRepository;
    private readonly IRepository<Contact, Guid> _contactRepository = contactRepository;
    private readonly IRepository<ContactInformation, Guid> _contactInformationRepository = contactInformationRepository;
    private readonly IRepository<Opportunity, Guid> _opportunityRepository = opportunityRepository;
    private readonly IRepository<Appointment, Guid> _appointmentRepository = appointmentRepository;
    private readonly IRepository<TemplateRecordType, Guid> _templateRecordTypeRepository = templateRecordTypeRepository;
    private readonly IRepository<Connection, Guid> _connectionRepository = connectionRepository;
    private readonly IRepository<Tenant> _tenantRepository = tenantRepository;
    private readonly IRepository<User, long> _userRepository = userRepository;
    private readonly IRepository<TextMessageOutbox, Guid> _textMessageOutboxRepository = textMessageOutboxRepository;
    private readonly IRepository<EmailQueue, Guid> _emailQueueRepository = emailQueueRepository;
    private readonly IConfiguration _configuration = configuration;

    [AbpAuthorize(AppPermissions.Pages_Contacts)]
    public async Task<TextMessagePreviewDto> PreviewTextMessage(PreviewTextMessageInput input)
    {
        var template = await _messageTemplateRepository.FirstOrDefaultAsync(input.TextMessageTemplateId)
            ?? throw new UserFriendlyException("Text message template was not found.");

        var contact = await ResolveContactAsync(input.ContactId, input.RelatedType, input.RelatedId);
        var mergeFields = await BuildMergeFieldsAsync(template.TemplateRecordTypeId, contact, input.RelatedType, input.RelatedId);

        var unresolvedTokens = new List<string>();
        var hydratedMessage = RenderTemplate(template.Message, mergeFields, unresolvedTokens);

        var primarySms = await ResolvePrimaryContactInformationAsync(contact?.Id, isEmail: false);

        return new TextMessagePreviewDto
        {
            TextMessageTemplateId = template.Id,
            TemplateMessage = template.Message,
            HydratedMessage = hydratedMessage,
            ContactId = contact?.Id,
            ToNumber = primarySms?.Value,
            ContactInformationId = primarySms?.Id,
            MergeFields = mergeFields,
            UnresolvedTokens = unresolvedTokens
        };
    }

    [AbpAuthorize(AppPermissions.Pages_Administration_TextMessageOutboxes_Create)]
    public async Task<QueueMessageResultDto> QueueTextMessage(QueueTextMessageInput input)
    {
        var template = await _messageTemplateRepository.FirstOrDefaultAsync(input.TextMessageTemplateId)
            ?? throw new UserFriendlyException("Text message template was not found.");

        var connection = await ResolveTextConnectionAsync(input.ConnectionId, template.TextMessagePurpose);

        var contact = await _contactRepository.FirstOrDefaultAsync(input.ContactId)
            ?? throw new UserFriendlyException("Contact was not found.");

        if (contact.DoNotText)
        {
            throw new UserFriendlyException("This contact is marked Do Not Text.");
        }

        var toNumber = input.ToNumber;
        if (toNumber.IsNullOrWhiteSpace())
        {
            var primarySms = await ResolvePrimaryContactInformationAsync(input.ContactId, isEmail: false);
            toNumber = primarySms?.Value;
            input.ContactInformationId ??= primarySms?.Id;
        }

        if (toNumber.IsNullOrWhiteSpace())
        {
            throw new UserFriendlyException("No active SMS destination was found for this contact.");
        }

        var outboxId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var queueRecord = new TextMessageOutbox
        {
            Id = outboxId,
            TenantId = AbpSession.TenantId,
            ConversationId = input.ConversationId ?? Guid.NewGuid(),
            TextMessageTemplateId = input.TextMessageTemplateId,
            OutboxPriority = input.OutboxPriority,
            OutboxStatus = OutboxStatus.Pending,
            Message = input.Message,
            ScheduleDeliveryDtm = input.ScheduleDeliveryDtm,
            Attempts = 0,
            RelatedType = input.RelatedType,
            ThreadId = input.ThreadId ?? Guid.NewGuid(),
            RelatedId = input.RelatedId,
            ConnectionId = connection.Id,
            ToNumber = toNumber,
            ContactInformationId = input.ContactInformationId,
            NextRetryDtm = DateTime.UtcNow
        };

        await _textMessageOutboxRepository.InsertAsync(queueRecord);

        await PublishOutboundAsync(
            topicName: _configuration["ServiceBus:Topics:OutboundTexts"] ?? "outbound-texts",
            payload: new
            {
                MessageType = "OutboundText",
                OutboxId = outboxId,
                TenantId = AbpSession.TenantId
            },
            correlationId);

        return new QueueMessageResultDto
        {
            QueueId = outboxId,
            CorrelationId = correlationId,
            MessageType = "OutboundText"
        };
    }

    private async Task<Connection> ResolveTextConnectionAsync(Guid? requestedConnectionId, TextMessagePurpose purpose)
    {
        if (requestedConnectionId.HasValue && requestedConnectionId.Value != Guid.Empty)
        {
            var selected = await _connectionRepository.FirstOrDefaultAsync(requestedConnectionId.Value);
            if (selected == null)
            {
                throw new UserFriendlyException("The selected messaging connection was not found for the current tenant.");
            }

            ValidateTextConnection(selected, purpose, "selected");
            return selected;
        }

        var fallback = await _connectionRepository.GetAll()
            .Where(connection => connection.TenantId == AbpSession.TenantId)
            .Where(connection => connection.ConnectionType == "Twilio")
            .Where(connection => connection.IsActive)
            .OrderBy(connection => connection.Name)
            .ThenBy(connection => connection.Id)
            .FirstOrDefaultAsync();

        if (fallback == null)
        {
            throw new UserFriendlyException($"No active Twilio connection is configured for {purpose} text messages.");
        }

        ValidateTextConnection(fallback, purpose, "default");
        return fallback;
    }

    private static void ValidateTextConnection(Connection connection, TextMessagePurpose purpose, string selectionKind)
    {
        if (!connection.ConnectionType.Equals("Twilio", StringComparison.OrdinalIgnoreCase))
        {
            throw new UserFriendlyException($"The {selectionKind} connection '{connection.Name}' is not a Twilio connection and cannot send {purpose} texts.");
        }

        if (!connection.IsActive)
        {
            throw new UserFriendlyException($"The {selectionKind} connection '{connection.Name}' is inactive.");
        }
    }

    [AbpAuthorize(AppPermissions.Pages_EmailQueues)]
    public async Task<EmailMessagePreviewDto> PreviewEmailMessage(PreviewEmailMessageInput input)
    {
        var template = await _emailTemplateRepository.FirstOrDefaultAsync(input.EmailTemplateId)
            ?? throw new UserFriendlyException("Email template was not found.");

        var contact = await ResolveContactAsync(input.ContactId, input.RelatedType, input.RelatedId);
        var mergeFields = await BuildMergeFieldsAsync(null, contact, input.RelatedType, input.RelatedId);

        var unresolvedTokens = new List<string>();
        var hydratedSubject = RenderTemplate(template.Subject, mergeFields, unresolvedTokens);
        var hydratedHtml = RenderTemplate(template.Html ?? string.Empty, mergeFields, unresolvedTokens);

        var primaryEmail = await ResolvePrimaryContactInformationAsync(contact?.Id, isEmail: true);

        return new EmailMessagePreviewDto
        {
            EmailTemplateId = template.Id,
            TemplateSubject = template.Subject,
            TemplateHtml = template.Html,
            HydratedSubject = hydratedSubject,
            HydratedHtml = hydratedHtml,
            HydratedText = StripHtml(hydratedHtml),
            ContactId = contact?.Id,
            EmailTo = primaryEmail?.Value,
            ContactInformationId = primaryEmail?.Id,
            MergeFields = mergeFields,
            UnresolvedTokens = unresolvedTokens.Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        };
    }

    [AbpAuthorize(AppPermissions.Pages_EmailQueues_Create)]
    public async Task<QueueMessageResultDto> QueueEmailMessage(QueueEmailMessageInput input)
    {
        var contact = await _contactRepository.FirstOrDefaultAsync(input.ContactId)
            ?? throw new UserFriendlyException("Contact was not found.");

        if (contact.DoNotEmail)
        {
            throw new UserFriendlyException("This contact is marked Do Not Email.");
        }

        var emailTo = input.EmailTo;
        if (emailTo.IsNullOrWhiteSpace())
        {
            var primaryEmail = await ResolvePrimaryContactInformationAsync(input.ContactId, isEmail: true);
            emailTo = primaryEmail?.Value;
        }

        if (emailTo.IsNullOrWhiteSpace())
        {
            throw new UserFriendlyException("No active email destination was found for this contact.");
        }

        var queueId = Guid.NewGuid();
        var correlationId = Guid.NewGuid();

        var queueRecord = new EmailQueue
        {
            Id = queueId,
            TenantId = AbpSession.TenantId,
            EmailTemplateId = input.EmailTemplateId,
            ConnectionId = input.ConnectionId,
            Subject = input.Subject,
            Content = input.Content,
            EmailTo = emailTo,
            EmailFrom = input.EmailFrom,
            EmailCC = input.EmailCc,
            EmailBCC = input.EmailBcc,
            Status = "Pending",
            RetryCount = 0,
            MaxRetries = 5,
            NextRetryTime = input.ScheduleForDtm ?? DateTime.UtcNow,
            SentDtm = null
        };

        await _emailQueueRepository.InsertAsync(queueRecord);

        await PublishOutboundAsync(
            topicName: _configuration["ServiceBus:Topics:OutboundEmails"] ?? "outbound-emails",
            payload: new
            {
                MessageType = "OutboundEmail",
                EmailQueueId = queueId,
                TenantId = AbpSession.TenantId
            },
            correlationId);

        return new QueueMessageResultDto
        {
            QueueId = queueId,
            CorrelationId = correlationId,
            MessageType = "OutboundEmail"
        };
    }

    private async Task<Contact> ResolveContactAsync(Guid? contactId, string relatedType, Guid? relatedId)
    {
        if (contactId.HasValue)
        {
            return await _contactRepository.FirstOrDefaultAsync(contactId.Value);
        }

        if (!relatedId.HasValue || relatedType.IsNullOrWhiteSpace())
        {
            return null;
        }

        if (relatedType.Equals("Opportunity", StringComparison.OrdinalIgnoreCase))
        {
            var opportunity = await _opportunityRepository.FirstOrDefaultAsync(relatedId.Value);
            if (opportunity != null)
            {
                return await _contactRepository.FirstOrDefaultAsync(opportunity.ContactId);
            }
        }

        if (relatedType.Equals("Contact", StringComparison.OrdinalIgnoreCase))
        {
            return await _contactRepository.FirstOrDefaultAsync(relatedId.Value);
        }

        return null;
    }

    private async Task<ContactInformation> ResolvePrimaryContactInformationAsync(Guid? contactId, bool isEmail)
    {
        if (!contactId.HasValue)
        {
            return null;
        }

        var typeNeedle = isEmail ? "email" : "phone";

        var info = _contactInformationRepository.GetAll()
            .Where(x => x.ContactId == contactId.Value && x.IsActive && !x.OptedOut)
            .Where(x => x.Type != null && x.Type != string.Empty && x.Type.Contains(typeNeedle))
            .OrderByDescending(x => x.IsPrimary)
            .FirstOrDefault();

        if (info != null)
        {
            return info;
        }

        if (!isEmail)
        {
            return _contactInformationRepository.GetAll()
                .Where(x => x.ContactId == contactId.Value && x.IsActive && !x.OptedOut)
                .Where(x => x.Type != null && x.Type != string.Empty && x.Type.Contains("mobile"))
                .OrderByDescending(x => x.IsPrimary)
                .FirstOrDefault();
        }

        return null;
    }

    private async Task<Dictionary<string, string>> BuildMergeFieldsAsync(Guid? templateRecordTypeId, Contact contact, string relatedType, Guid? relatedId)
    {
        var mergeFields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var allowedTokens = await LoadAllowedTokensAsync(templateRecordTypeId);

        Opportunity opportunity = null;
        Appointment appointment = null;

        if (relatedId.HasValue && !relatedType.IsNullOrWhiteSpace())
        {
            if (relatedType.Equals("Opportunity", StringComparison.OrdinalIgnoreCase))
            {
                opportunity = await _opportunityRepository.FirstOrDefaultAsync(relatedId.Value);
            }
            else if (relatedType.Equals("Appointment", StringComparison.OrdinalIgnoreCase))
            {
                appointment = await _appointmentRepository.FirstOrDefaultAsync(relatedId.Value);
            }
        }

        if (contact != null)
        {
            TryAddToken(allowedTokens, mergeFields, "Contact.Id", contact.Id.ToString());
            TryAddToken(allowedTokens, mergeFields, "Contact.FirstName", contact.FirstName);
            TryAddToken(allowedTokens, mergeFields, "Contact.LastName", contact.LastName);
            TryAddToken(allowedTokens, mergeFields, "Contact.FullName", contact.FullName);
            TryAddToken(allowedTokens, mergeFields, "Contact.CompanyName", contact.CompanyName);

            TryAddToken(allowedTokens, mergeFields, "FirstName", contact.FirstName);
            TryAddToken(allowedTokens, mergeFields, "LastName", contact.LastName);
        }

        if (opportunity != null)
        {
            TryAddToken(allowedTokens, mergeFields, "Opportunity.Id", opportunity.Id.ToString());
            TryAddToken(allowedTokens, mergeFields, "Opportunity.Name", opportunity.Name);
            TryAddToken(allowedTokens, mergeFields, "Opportunity.Status", opportunity.Status);
            TryAddToken(allowedTokens, mergeFields, "Opportunity.FirstAppointmentDtm", opportunity.FirstAppointmentDtm?.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
            TryAddToken(allowedTokens, mergeFields, "Opportunity.FirstContractDtm", opportunity.FirstContractDtm?.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
        }

        if (appointment != null)
        {
            TryAddToken(allowedTokens, mergeFields, "Appointment.Id", appointment.Id.ToString());
            TryAddToken(allowedTokens, mergeFields, "Appointment.ApppointmentDate", appointment.ApppointmentDate.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
            TryAddToken(allowedTokens, mergeFields, "Appointment.AppointmentTime", appointment.AppointmentTime);
            TryAddToken(allowedTokens, mergeFields, "Appointment.ComputedStartDtm", appointment.ComputedStartDtm.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
            TryAddToken(allowedTokens, mergeFields, "Appointment.ComputedEndDtm", appointment.ComputedEndDtm.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
        }

        if (AbpSession.TenantId.HasValue)
        {
            var tenant = await _tenantRepository.FirstOrDefaultAsync(AbpSession.TenantId.Value);
            if (tenant != null)
            {
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.Name", tenant.Name);
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.WebSite", tenant.Website);
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.Phone", tenant.Phone);
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.Email", tenant.Email);
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.SocialLinksJson", tenant.SocialLinksJson);
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.LicenseInformation", tenant.LicenseInformation);
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.DocumentHeader", tenant.DocumentHeader);
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.DocumentFooter", tenant.DocumentFooter);
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.EmailSignature", tenant.EmailSignature);
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.TextSignature", tenant.TextSignature);
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.Address", tenant.Address);
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.City", tenant.City);
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.State", tenant.State);
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.PostalCode", tenant.PostalCode);
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.County", tenant.County);
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.Latitude", tenant.Latitude?.ToString(CultureInfo.InvariantCulture));
                TryAddToken(allowedTokens, mergeFields, "CompanyInfo.Longitude", tenant.Longitude?.ToString(CultureInfo.InvariantCulture));
            }
        }

        if (AbpSession.UserId.HasValue)
        {
            var sender = await _userRepository.FirstOrDefaultAsync(AbpSession.UserId.Value);
            if (sender != null)
            {
                TryAddToken(allowedTokens, mergeFields, "User.Sender.UserFullName", sender.UserFullName);
                TryAddToken(allowedTokens, mergeFields, "User.Sender.Name", sender.Name);
                TryAddToken(allowedTokens, mergeFields, "User.Sender.Surname", sender.Surname);
                TryAddToken(allowedTokens, mergeFields, "User.Sender.EmailAddress", sender.EmailAddress);
            }
        }

        var ownerUserId = opportunity?.OwnerId ?? appointment?.AssingedToUser1Id;
        if (ownerUserId.HasValue)
        {
            var owner = await _userRepository.FirstOrDefaultAsync(ownerUserId.Value);
            if (owner != null)
            {
                TryAddToken(allowedTokens, mergeFields, "User.Owner.UserFullName", owner.UserFullName);
                TryAddToken(allowedTokens, mergeFields, "User.Owner.Name", owner.Name);
                TryAddToken(allowedTokens, mergeFields, "User.Owner.Surname", owner.Surname);
                TryAddToken(allowedTokens, mergeFields, "User.Owner.EmailAddress", owner.EmailAddress);
            }
        }

        return mergeFields;
    }

    private static void TryAddToken(HashSet<string> allowedTokens, IDictionary<string, string> mergeFields, string token, string value)
    {
        if (value.IsNullOrWhiteSpace())
        {
            value = "";
        }

        if (allowedTokens.Count > 0 && !allowedTokens.Contains(token))
        {
            return;
        }

        mergeFields[token] = value;
    }

    private async Task<HashSet<string>> LoadAllowedTokensAsync(Guid? templateRecordTypeId)
    {
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!templateRecordTypeId.HasValue)
        {
            return allowed;
        }

        var templateRecordType = await _templateRecordTypeRepository.FirstOrDefaultAsync(templateRecordTypeId.Value);
        if (templateRecordType?.Json.IsNullOrWhiteSpace() ?? true)
        {
            return allowed;
        }

        try
        {
            using var doc = JsonDocument.Parse(templateRecordType.Json);
            if (!doc.RootElement.TryGetProperty("model", out var modelNode))
            {
                return allowed;
            }

            CollectAllowedTokens(modelNode, string.Empty, allowed);
        }
        catch
        {
            return allowed;
        }

        return allowed;
    }

    private static void CollectAllowedTokens(JsonElement node, string prefix, ISet<string> tokens)
    {
        if (node.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in node.EnumerateObject())
            {
                var nextPrefix = prefix.IsNullOrWhiteSpace() ? property.Name : $"{prefix}.{property.Name}";
                CollectAllowedTokens(property.Value, nextPrefix, tokens);
            }

            return;
        }

        if (node.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in node.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    var tokenName = item.GetString();
                    if (!tokenName.IsNullOrWhiteSpace())
                    {
                        tokens.Add(prefix.IsNullOrWhiteSpace() ? tokenName : $"{prefix}.{tokenName}");
                    }
                }
                else
                {
                    CollectAllowedTokens(item, prefix, tokens);
                }
            }

            return;
        }

        if (!prefix.IsNullOrWhiteSpace())
        {
            tokens.Add(prefix);
        }
    }

    private static string RenderTemplate(string template, IDictionary<string, string> mergeFields, ICollection<string> unresolvedTokens)
    {
        if (template.IsNullOrWhiteSpace())
        {
            return string.Empty;
        }

        return TokenRegex.Replace(template, match =>
        {
            var expr = match.Groups[1].Value.Trim();
            if (expr.IsNullOrWhiteSpace())
            {
                return string.Empty;
            }

            var helperResult = TryRenderHelper(expr, mergeFields);
            if (helperResult.Handled)
            {
                return helperResult.Value;
            }

            if (mergeFields.TryGetValue(expr, out var value))
            {
                return value;
            }

            unresolvedTokens.Add(expr);
            return match.Value;
        });
    }

    private static (bool Handled, string Value) TryRenderHelper(string expr, IDictionary<string, string> mergeFields)
    {
        var parts = expr.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 1)
        {
            return (false, string.Empty);
        }

        if (parts[0].Equals("addHours", StringComparison.OrdinalIgnoreCase) && parts.Length >= 3)
        {
            if (!mergeFields.TryGetValue(parts[1], out var sourceDate) || sourceDate.IsNullOrWhiteSpace())
            {
                return (true, string.Empty);
            }

            if (!double.TryParse(parts[2], NumberStyles.Any, CultureInfo.InvariantCulture, out var hours))
            {
                return (true, string.Empty);
            }

            if (!DateTime.TryParse(sourceDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
            {
                return (true, string.Empty);
            }

            return (true, dt.AddHours(hours).ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
        }

        if (parts[0].Equals("formatDate", StringComparison.OrdinalIgnoreCase) && parts.Length >= 2)
        {
            if (!mergeFields.TryGetValue(parts[1], out var sourceDate) || sourceDate.IsNullOrWhiteSpace())
            {
                return (true, string.Empty);
            }

            var format = parts.Length >= 3 ? parts[2] : "O";
            if (!DateTime.TryParse(sourceDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
            {
                return (true, string.Empty);
            }

            return (true, dt.ToUniversalTime().ToString(format, CultureInfo.InvariantCulture));
        }

        return (false, string.Empty);
    }

    private async Task PublishOutboundAsync(string topicName, object payload, Guid correlationId)
    {
        var connectionString = ResolveServiceBusConnectionString();
        if (connectionString.IsNullOrWhiteSpace())
        {
            throw new UserFriendlyException("Service Bus connection string is not configured. Configure one of: ServiceBus:ConnectionString, ServiceBusConnectionString, ConnectionStrings:ServiceBus.");
        }

        await using var client = new ServiceBusClient(connectionString);
        var sender = client.CreateSender(topicName);

        var message = new ServiceBusMessage(JsonSerializer.Serialize(payload))
        {
            CorrelationId = correlationId.ToString()
        };

        if (AbpSession.TenantId.HasValue)
        {
            message.ApplicationProperties["TenantId"] = AbpSession.TenantId.Value.ToString(CultureInfo.InvariantCulture);
        }

        await sender.SendMessageAsync(message);
    }

    private string ResolveServiceBusConnectionString()
    {
        var candidates = new[]
        {
            _configuration["ServiceBus:ConnectionString"],
            _configuration["ServiceBusConnectionString"],
            _configuration["ConnectionStrings:ServiceBus"]
        };

        return candidates.FirstOrDefault(value => !value.IsNullOrWhiteSpace());
    }

    private static string StripHtml(string html)
    {
        if (html.IsNullOrWhiteSpace())
        {
            return string.Empty;
        }

        return Regex.Replace(html, "<.*?>", string.Empty).Trim();
    }
}
