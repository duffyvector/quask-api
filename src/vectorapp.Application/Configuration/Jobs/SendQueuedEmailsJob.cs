using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Mail;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using Castle.Core.Logging;
using vectorapp.Configuration.Connections;
using vectorapp.MultiTenancy;

namespace vectorapp.Configuration.Jobs;

/// <summary>
/// Background job that sends queued export emails
/// Runs every 5 minutes (configured in Hangfire)
/// Handles retry logic with exponential backoff
/// </summary>
public class SendQueuedEmailsJob : ITransientDependency
{
    private readonly IRepository<EmailQueue, Guid> _emailQueueRepository;
    private readonly IRepository<Connection, Guid> _connectionRepository;
    private readonly IRepository<Tenant> _tenantRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public ILogger Logger { get; set; } = NullLogger.Instance;

    public SendQueuedEmailsJob(
        IRepository<EmailQueue, Guid> emailQueueRepository,
        IRepository<Connection, Guid> connectionRepository,
        IRepository<Tenant> tenantRepository,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _emailQueueRepository = emailQueueRepository;
        _connectionRepository = connectionRepository;
        _tenantRepository = tenantRepository;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public void SendQueuedEmails()
    {
        try
        {
            Logger.Info("[SendQueuedEmailsJob] Starting...");

            // Record the execution time
            var executionTime = DateTime.UtcNow;

            // Get all active tenants from the host database
            using (var unitOfWork = _unitOfWorkManager.Begin())
            {
                // First, get all tenant IDs that have pending emails
                // We need to query the host database for the list of tenants
                using (_unitOfWorkManager.Current.SetTenantId(null))  // Null = Host database
                {
                    // Get all tenant IDs from AbpTenants that are active
                    // This is in the host database
                    var activeTenants = _tenantRepository.GetAll()
                        .Where(t => t.IsActive)
                        .Select(t => t.Id)
                        .ToList();

                    Logger.Info($"[SendQueuedEmailsJob] Found {activeTenants.Count} active tenants");

                    // Process each tenant's database separately
                    foreach (var tenantId in activeTenants)
                    {
                        try
                        {
                            ProcessTenantEmails(tenantId);
                        }
                        catch (Exception ex)
                        {
                            Logger.Error($"[SendQueuedEmailsJob] Error processing tenant {tenantId}: {ex.Message}", ex);
                            // Continue with next tenant even if this one fails
                        }
                    }
                }

                unitOfWork.Complete();
                Logger.Info("[SendQueuedEmailsJob] Completed");
            }
        }
        catch (Exception ex)
        {
            Logger.Error("[SendQueuedEmailsJob] Critical error:", ex);
            throw;
        }
    }

    private void ProcessTenantEmails(int tenantId)
    {
        // Create a new UnitOfWork for this specific tenant
        using (var tenantUow = _unitOfWorkManager.Begin())
        {
            using (_unitOfWorkManager.Current.SetTenantId(tenantId))
            {
                Logger.Info($"[SendQueuedEmailsJob] Processing emails for TenantId={tenantId}");

                // Now this query will run against Tenant's database
                var pendingEmails = _emailQueueRepository.GetAll()
                    .Where(e => e.Status == "Pending" && e.NextRetryTime <= DateTime.UtcNow)
                    .ToList();

                Logger.Info($"[SendQueuedEmailsJob] Found {pendingEmails.Count} pending emails for TenantId={tenantId}");

                foreach (var email in pendingEmails)
                {
                    try
                    {
                        SendEmail(email);
                    }
                    catch (Exception ex)
                    {
                        Logger.Error($"[SendQueuedEmailsJob] Error sending email {email.Id} (TenantId={tenantId}): {ex.Message}", ex);
                        // Continue with next email even if this one fails
                    }
                }

                tenantUow.Complete();
            }
        }
    }

    private void SendEmail(EmailQueue email)
    {
        try
        {
            // Mark as sending
            email.Status = "Sending";
            email.RetryCount++;
            _emailQueueRepository.Update(email);

            Logger.Info($"[SendEmail] Sending email {email.Id} (Attempt {email.RetryCount}/{email.MaxRetries})");

            //this needs fixed and/or to use app settings
            if (email.ConnectionId == null)
            {
                email.ConnectionId = new Guid("D59BD7E0-B484-45C5-BBB5-08DED940A577");
            }
            // Get SMTP connection
            Connection smtpConnection = null;
            if (email.ConnectionId.HasValue)
            {
                smtpConnection = _connectionRepository.FirstOrDefault(email.ConnectionId.Value);
            }

            if (smtpConnection == null)
            {
                throw new Exception($"SMTP connection not found: {email.ConnectionId}");
            }

            var smtpConfig = smtpConnection.GetParsedConfiguration() as SmtpConnectionConfig;
            if (smtpConfig == null)
            {
                throw new Exception($"Invalid SMTP configuration for {smtpConnection.Name}");
            }

            // Send email via SMTP
            SendViaSmtp(email, smtpConfig);

            // Mark as sent
            email.Status = "Sent";
            email.SentDtm = DateTime.UtcNow;
            email.ErrorMessage = null;
            email.NextRetryTime = null;
            _emailQueueRepository.Update(email);

            Logger.Info($"[SendEmail] ✓ Email {email.Id} sent successfully");
        }
        catch (Exception ex)
        {
            HandleSendFailure(email, ex);
        }
    }

    private void SendViaSmtp(EmailQueue email, SmtpConnectionConfig smtpConfig)
    {
        using (var mailMessage = new MailMessage())
        {
            // Set from address
            var fromAddress = !string.IsNullOrWhiteSpace(email.EmailFrom)
                ? email.EmailFrom
                : (!string.IsNullOrWhiteSpace(smtpConfig.FromEmail)
                    ? smtpConfig.FromEmail
                    : $"noreply@{smtpConfig.Host.Replace("smtp.", "")}");

            mailMessage.From = new MailAddress(fromAddress);

            // Add to recipients
            foreach (var recipient in email.EmailTo.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                mailMessage.To.Add(recipient.Trim());
            }

            // Add CC if present
            if (!string.IsNullOrWhiteSpace(email.EmailCC))
            {
                foreach (var recipient in email.EmailCC.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    mailMessage.CC.Add(recipient.Trim());
                }
            }

            // Add BCC if present
            if (!string.IsNullOrWhiteSpace(email.EmailBCC))
            {
                foreach (var recipient in email.EmailBCC.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    mailMessage.Bcc.Add(recipient.Trim());
                }
            }

            // Set subject and body
            mailMessage.Subject = email.Subject;
            mailMessage.Body = email.Content;
            mailMessage.IsBodyHtml = true;

            // TODO: Add attachment if present
            // if (email.Attachment != null && email.Attachment.Length > 0)
            // {
            //     var attachment = new Attachment(
            //         new System.IO.MemoryStream(email.Attachment),
            //         email.AttachmentFileName);
            //     mailMessage.Attachments.Add(attachment);
            // }

            // Send via SMTP
            using (var smtpClient = new SmtpClient(smtpConfig.Host, smtpConfig.Port))
            {
                smtpClient.Credentials = new System.Net.NetworkCredential(
                    smtpConfig.Username,
                    smtpConfig.Password);
                smtpClient.EnableSsl = smtpConfig.UseSsl || smtpConfig.UseTls;
                smtpClient.Timeout = 30000; // 30 second timeout

                smtpClient.Send(mailMessage);
            }
        }
    }

    private void HandleSendFailure(EmailQueue email, Exception ex)
    {
        email.ErrorMessage = ex.Message;

        if (email.RetryCount >= email.MaxRetries)
        {
            // Max retries exceeded - mark as failed
            email.Status = "Failed";
            email.NextRetryTime = null;
            Logger.Error($"[SendEmail] ? Email {email.Id} failed after {email.MaxRetries} attempts: {ex.Message}");
        }
        else
        {
            // Schedule next retry with exponential backoff
            // Retry delays: 2, 4, 8, 16, 32 minutes
            int minuteDelay = (int)Math.Pow(2, email.RetryCount);
            email.NextRetryTime = DateTime.UtcNow.AddMinutes(minuteDelay);
            email.Status = "Pending";
            Logger.Warn($"[SendEmail] Email {email.Id} will retry in {minuteDelay} minutes: {ex.Message}");
        }

        _emailQueueRepository.Update(email);
    }
}

