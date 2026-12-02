using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Abp.Runtime.Security;
using vectorapp.Configuration;

namespace vectorapp.EntityFrameworkCore.Configurations;

/// <summary>
/// Configures the Connection entity to automatically encrypt/decrypt sensitive Configuration data
/// Protects passwords, connection strings, and API keys stored in the Configuration property
/// </summary>
public class ConnectionEntityConfiguration : IEntityTypeConfiguration<Connection>
{
    /// <summary>
    /// Configures the Connection entity with automatic encryption/decryption of the Configuration property
    /// </summary>
    /// <param name="builder">The entity type builder for Connection</param>
    public void Configure(EntityTypeBuilder<Connection> builder)
    {
        // Automatically encrypt the Configuration property when saving to database
        // Automatically decrypt the Configuration property when loading from database
        builder
            .Property(c => c.Configuration)
            .HasConversion(
                // Convert to database: encrypt sensitive data
                v => EncryptConfiguration(v),
                // Convert from database: decrypt sensitive data
                v => DecryptConfiguration(v)
            )
            .HasColumnType("nvarchar(max)");
    }

    /// <summary>
    /// Encrypts the configuration string for storage in the database
    /// </summary>
    private static string EncryptConfiguration(string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        return SimpleStringCipher.Instance.Encrypt(value, AppConsts.DefaultPassPhrase);
    }

    /// <summary>
    /// Decrypts the configuration string when loading from the database
    /// </summary>
    private static string DecryptConfiguration(string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        return SimpleStringCipher.Instance.Decrypt(value, AppConsts.DefaultPassPhrase);
    }
}
