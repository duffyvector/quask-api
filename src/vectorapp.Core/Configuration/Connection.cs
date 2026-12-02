using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Runtime.Security;
using vectorapp.Configuration.Connections;

namespace vectorapp.Configuration;

[Table("Connections")]
public class Connection : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    public virtual string Name { get; set; }

    /// <summary>
    /// JSON string containing the configuration for this connection
    /// The structure depends on the ConnectionType
    /// NOTE: This is stored encrypted in the database
    /// </summary>
    public virtual string Configuration { get; set; }

    [StringLength(ConnectionConsts.MaxConnectionTypeLength, MinimumLength = ConnectionConsts.MinConnectionTypeLength)]
    public virtual string ConnectionType { get; set; }

    [StringLength(100)]
    public virtual string TwilioAccountSid { get; set; }
    [StringLength(100)]
    public virtual string TwilioAuthToken { get; set; }
    [StringLength(20)]
    public virtual string TwilioFromNumber { get; set; }
    [StringLength(100)]
    public virtual string TwilioMessageService { get; set; }

    public virtual bool IsActive { get; set; } = true;


    /// <summary>
    /// Gets the parsed configuration object based on the ConnectionType
    /// Handles both encrypted and plain JSON configurations for backward compatibility
    /// Attempts decryption first (preferred), falls back to plain JSON if needed
    /// </summary>
    /// <returns>An IConnectionConfig implementation, or null if parsing fails</returns>
    public IConnectionConfig GetParsedConfiguration()
    {
        if (string.IsNullOrWhiteSpace(Configuration))
            return null;

        // Strategy 1: Try to decrypt first (most likely scenario for encrypted configs)
        try
        {
            var decryptedConfiguration = SimpleStringCipher.Instance.Decrypt(Configuration);
            var config = ConnectionConfigurationFactory.CreateFromJson(decryptedConfiguration, ConnectionType);
            if (config != null)
                return config;
        }
        catch (Exception decryptionEx)
        {
            // Log but don't fail - try next strategy
            System.Diagnostics.Debug.WriteLine($"Decryption failed for connection {Name}: {decryptionEx.Message}");
        }

        // Strategy 2: Try to parse as plain JSON (backward compatibility for unencrypted configs)
        try
        {
            var config = ConnectionConfigurationFactory.CreateFromJson(Configuration, ConnectionType);
            if (config != null)
                return config;
        }
        catch (Exception plainJsonEx)
        {
            // Log but don't fail
            System.Diagnostics.Debug.WriteLine($"Plain JSON parsing failed for connection {Name}: {plainJsonEx.Message}");
        }

        // Both strategies failed
        return null;
    }

    /// <summary>
    /// Sets the configuration from an IConnectionConfig object
    /// Serializes the object to JSON and encrypts it before storing
    /// </summary>
    /// <param name="config">The configuration object to set</param>
    public void SetConfiguration(IConnectionConfig config)
    {
        if (config == null)
        {
            Configuration = null;
            return;
        }

        var jsonConfiguration = ConnectionConfigurationFactory.ToJson(config);
        if (jsonConfiguration != null)
        {
            // Encrypt the configuration before storing
            Configuration = SimpleStringCipher.Instance.Encrypt(jsonConfiguration);
        }
    }
}