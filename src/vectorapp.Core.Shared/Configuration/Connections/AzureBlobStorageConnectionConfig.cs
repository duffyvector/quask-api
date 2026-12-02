using System.Collections.Generic;

namespace vectorapp.Configuration.Connections;

/// <summary>
/// Configuration for Azure Blob Storage connections
/// Used for uploading/downloading files to/from Azure Blob Storage
/// </summary>
public class AzureBlobStorageConnectionConfig : IConnectionConfig
{
    /// <summary>
    /// Azure Storage account name
    /// Example: "mystorageaccount"
    /// This is the first part of your storage account URL
    /// </summary>
    public string AccountName { get; set; }

    /// <summary>
    /// Azure Storage account key (primary or secondary)
    /// Used for authentication to Azure Storage
    /// Found in: Azure Portal > Storage Accounts > Access Keys
    /// </summary>
    public string AccountKey { get; set; }

    /// <summary>
    /// Default blob container name
    /// Containers are like folders in Azure Blob Storage
    /// Example: "uploads", "files", "reports"
    /// </summary>
    public string ContainerName { get; set; }

    /// <summary>
    /// Connection string (alternative to AccountName + AccountKey)
    /// Format: DefaultEndpointsProtocol=https;AccountName=...;AccountKey=...;EndpointSuffix=core.windows.net
    /// If provided, AccountName and AccountKey are ignored
    /// </summary>
    public string ConnectionString { get; set; }

    /// <summary>
    /// Whether to use the connection string instead of account name + key
    /// </summary>
    public bool UseConnectionString { get; set; }

    /// <summary>
    /// Azure cloud environment
    /// Values: "AzureCloud" (public), "AzureChinaCloud", "AzureUSGovernment", "AzureGermanCloud"
    /// Default: "AzureCloud"
    /// </summary>
    public string CloudEnvironment { get; set; } = "AzureCloud";

    /// <summary>
    /// Whether to create the container if it doesn't exist
    /// Default: true
    /// </summary>
    public bool CreateContainerIfNotExists { get; set; } = true;

    /// <summary>
    /// Default access tier for blobs
    /// Values: "Hot", "Cool", "Archive"
    /// Default: "Hot" (most frequently accessed data)
    /// </summary>
    public string DefaultAccessTier { get; set; } = "Hot";

    /// <summary>
    /// Whether to use managed identity for authentication
    /// When true, AccountKey/ConnectionString are not needed
    /// Requires the application to be running with managed identity
    /// </summary>
    public bool UseManagedIdentity { get; set; }

    /// <summary>
    /// Tenant ID for managed identity (optional, uses default if not specified)
    /// </summary>
    public string TenantId { get; set; }

    /// <summary>
    /// Connection timeout in seconds
    /// Default: 30 seconds
    /// </summary>
    public int ConnectionTimeout { get; set; } = 30;

    /// <summary>
    /// Maximum number of concurrent operations
    /// Default: 10
    /// </summary>
    public int MaxConcurrentOperations { get; set; } = 10;

    /// <summary>
    /// Validates the Azure Blob Storage configuration
    /// </summary>
    public List<string> Validate()
    {
        var errors = new List<string>();

        // Check if using connection string or account name + key
        if (UseConnectionString)
        {
            if (string.IsNullOrWhiteSpace(ConnectionString))
                errors.Add("Connection String is required when UseConnectionString is true");
        }
        else if (UseManagedIdentity)
        {
            // Managed identity only requires AccountName
            if (string.IsNullOrWhiteSpace(AccountName))
                errors.Add("Azure Storage Account Name is required");
        }
        else
        {
            // Standard authentication requires both AccountName and AccountKey
            if (string.IsNullOrWhiteSpace(AccountName))
                errors.Add("Azure Storage Account Name is required");

            if (string.IsNullOrWhiteSpace(AccountKey))
                errors.Add("Azure Storage Account Key is required");
        }

        if (string.IsNullOrWhiteSpace(ContainerName))
            errors.Add("Azure Blob Container Name is required");

        if (ConnectionTimeout <= 0)
            errors.Add("Connection Timeout must be greater than 0");

        if (MaxConcurrentOperations <= 0)
            errors.Add("Max Concurrent Operations must be greater than 0");

        // Validate CloudEnvironment
        var validEnvironments = new[] { "AzureCloud", "AzureChinaCloud", "AzureUSGovernment", "AzureGermanCloud" };
        if (!string.IsNullOrWhiteSpace(CloudEnvironment) && !System.Array.Exists(validEnvironments, e => e == CloudEnvironment))
            errors.Add($"Invalid Cloud Environment. Must be one of: {string.Join(", ", validEnvironments)}");

        // Validate AccessTier
        var validTiers = new[] { "Hot", "Cool", "Archive" };
        if (!string.IsNullOrWhiteSpace(DefaultAccessTier) && !System.Array.Exists(validTiers, t => t == DefaultAccessTier))
            errors.Add($"Invalid Access Tier. Must be one of: {string.Join(", ", validTiers)}");

        return errors;
    }
}
