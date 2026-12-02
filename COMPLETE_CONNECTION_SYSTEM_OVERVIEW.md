# Complete Connection System - Now with FTP & Azure

## System Overview

The connection configuration system now supports 5 connection types:

```
ConnectionConfigurationFactory
??? Smtp          (Email via SMTP)
??? Email         (Email services like SendGrid)
??? Sql           (SQL databases)
??? Ftp           (File transfer - FTP/SFTP/FTPS) ? NEW
??? AzureBlobStorage (Azure cloud storage)    ? NEW
```

---

## Connection Flow

### 1. Create Connection (UI/API)
```
User Interface / REST API
        ?
ConnectionsController.Create()
        ?
Connection Entity
??? Id: Guid
??? Name: string
??? ConnectionType: string ("Ftp", "AzureBlobStorage", etc.)
??? Configuration: string (JSON)
??? (Other properties)
```

### 2. Store Configuration
```
Configuration JSON stored as string:

FTP Example:
{
  "Host": "sftp.example.com",
  "Port": 22,
  "Username": "user",
  "Password": "pass",
  "UseSftp": true
}

Azure Example:
{
  "AccountName": "storage",
  "ContainerName": "uploads",
  "UseManagedIdentity": true
}
```

### 3. Retrieve & Deserialize
```csharp
var connection = await _connectionRepository.GetAsync(id);

// Factory handles deserialization
var config = ConnectionConfigurationFactory.CreateFromJson(
    connection.Configuration,
    connection.ConnectionType
);

// Type-safe config object
if (config is FTPConnectionConfig ftpConfig)
{
    // Use FTP-specific properties
    var host = ftpConfig.Host;
    var port = ftpConfig.Port;
}
```

### 4. Use in Services
```csharp
// Any service can now use the config
public class FileUploadService
{
    public async Task UploadAsync(IConnectionConfig config, Stream file)
    {
        if (config is FTPConnectionConfig ftpConfig)
        {
            // Upload via FTP
        }
        else if (config is AzureBlobStorageConnectionConfig azureConfig)
        {
            // Upload via Azure
        }
    }
}
```

---

## Implementation Map

### Connection Storage
```
Database: Connections Table
??? Id (Guid)
??? Name (string) - "Production FTP", "Azure Uploads"
??? ConnectionType (string) - "Ftp", "AzureBlobStorage"
??? Configuration (string) - JSON serialized config
??? TenantId (int?) - Multi-tenant support
```

### Configuration Deserialization
```
ConnectionConfigurationFactory.CreateFromJson()
    ?
    ?? Matches ConnectionType
        ?? "smtp" ? SmtpConnectionConfig
        ?? "email" ? EmailConnectionConfig
        ?? "sql" ? SqlConnectionConfig
        ?? "ftp" ? FTPConnectionConfig ? NEW
        ?? "azureblobstorage" ? AzureBlobStorageConnectionConfig ? NEW
    ?
    JsonSerializer.Deserialize<T>(json)
    ?
    Returns IConnectionConfig typed object
```

### Validation
```
ConnectionConfigurationFactory.ValidateConfiguration()
    ?
    Deserializes configuration
    ?
    Calls config.Validate()
    ?
    Returns (bool isValid, List<string> errors)
```

---

## Code Examples

### Example 1: FTP File Upload Service

```csharp
public class FtpFileUploadService
{
    private readonly IRepository<Connection> _connectionRepository;
    
    public async Task UploadFileAsync(Guid connectionId, string filePath)
    {
        var connection = await _connectionRepository.GetAsync(connectionId);
        
        var ftpConfig = ConnectionConfigurationFactory.CreateFromJson(
            connection.Configuration,
            ConnectionType.Ftp
        ) as FTPConnectionConfig;
        
        if (ftpConfig == null)
            throw new Exception("Invalid FTP configuration");
        
        var errors = ftpConfig.Validate();
        if (errors.Count > 0)
            throw new Exception($"Configuration invalid: {string.Join(", ", errors)}");
        
        // Use FTP config to upload
        using var client = new FtpClient(ftpConfig.Host, ftpConfig.Port);
        client.Credentials = new NetworkCredential(ftpConfig.Username, ftpConfig.Password);
        
        if (ftpConfig.UseSftp)
            client.EncryptionType = FtpEncryptionType.Ssl;
        else if (ftpConfig.UseFtps)
            client.EncryptionType = FtpEncryptionType.Explicit;
        
        client.Connect();
        await client.UploadFileAsync(filePath, ftpConfig.RemoteDirectory + Path.GetFileName(filePath));
        client.Disconnect();
    }
}
```

### Example 2: Azure Blob Storage Service

```csharp
public class AzureStorageService
{
    private readonly IRepository<Connection> _connectionRepository;
    
    public async Task UploadBlobAsync(Guid connectionId, string fileName, Stream content)
    {
        var connection = await _connectionRepository.GetAsync(connectionId);
        
        var azureConfig = ConnectionConfigurationFactory.CreateFromJson(
            connection.Configuration,
            ConnectionType.AzureBlobStorage
        ) as AzureBlobStorageConnectionConfig;
        
        if (azureConfig == null)
            throw new Exception("Invalid Azure configuration");
        
        var errors = azureConfig.Validate();
        if (errors.Count > 0)
            throw new Exception($"Configuration invalid: {string.Join(", ", errors)}");
        
        // Create blob client
        BlobContainerClient containerClient;
        
        if (azureConfig.UseManagedIdentity)
        {
            var credential = new DefaultAzureCredential();
            containerClient = new BlobContainerClient(
                new Uri($"https://{azureConfig.AccountName}.blob.core.windows.net/{azureConfig.ContainerName}"),
                credential
            );
        }
        else if (azureConfig.UseConnectionString)
        {
            containerClient = new BlobContainerClient(
                azureConfig.ConnectionString,
                azureConfig.ContainerName
            );
        }
        else
        {
            containerClient = new BlobContainerClient(
                new Uri($"https://{azureConfig.AccountName}.blob.core.windows.net/{azureConfig.ContainerName}"),
                new StorageSharedKeyCredential(azureConfig.AccountName, azureConfig.AccountKey)
            );
        }
        
        // Upload blob
        await containerClient.UploadBlobAsync(fileName, content, overwrite: true);
    }
}
```

### Example 3: Generic Connection Manager

```csharp
public class ConnectionManager
{
    private readonly IRepository<Connection> _connectionRepository;
    
    public async Task<IConnectionConfig> GetConnectionConfigAsync(Guid connectionId)
    {
        var connection = await _connectionRepository.GetAsync(connectionId);
        
        var config = ConnectionConfigurationFactory.CreateFromJson(
            connection.Configuration,
            connection.ConnectionType
        );
        
        if (config == null)
            throw new Exception($"Unable to deserialize {connection.ConnectionType} configuration");
        
        var errors = config.Validate();
        if (errors.Count > 0)
            throw new Exception($"Configuration invalid: {string.Join(", ", errors)}");
        
        return config;
    }
    
    public async Task<bool> TestConnectionAsync(Guid connectionId)
    {
        try
        {
            var config = await GetConnectionConfigAsync(connectionId);
            
            return config switch
            {
                FTPConnectionConfig ftpConfig => await TestFtpConnectionAsync(ftpConfig),
                AzureBlobStorageConnectionConfig azureConfig => await TestAzureConnectionAsync(azureConfig),
                _ => false
            };
        }
        catch
        {
            return false;
        }
    }
    
    private async Task<bool> TestFtpConnectionAsync(FTPConnectionConfig config)
    {
        try
        {
            using var client = new FtpClient(config.Host, config.Port);
            client.Credentials = new NetworkCredential(config.Username, config.Password);
            await client.ConnectAsync();
            client.Disconnect();
            return true;
        }
        catch
        {
            return false;
        }
    }
    
    private async Task<bool> TestAzureConnectionAsync(AzureBlobStorageConnectionConfig config)
    {
        try
        {
            BlobContainerClient containerClient;
            
            if (config.UseManagedIdentity)
            {
                var credential = new DefaultAzureCredential();
                containerClient = new BlobContainerClient(
                    new Uri($"https://{config.AccountName}.blob.core.windows.net/{config.ContainerName}"),
                    credential
                );
            }
            else if (config.UseConnectionString)
            {
                containerClient = new BlobContainerClient(
                    config.ConnectionString,
                    config.ContainerName
                );
            }
            else
            {
                containerClient = new BlobContainerClient(
                    new Uri($"https://{config.AccountName}.blob.core.windows.net/{config.ContainerName}"),
                    new StorageSharedKeyCredential(config.AccountName, config.AccountKey)
                );
            }
            
            // Try to get container properties
            await containerClient.GetPropertiesAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }
}
```

---

## Integration Points

### UI/API Layer
- ? ConnectionsController (Create, Update, Delete, GetAll)
- ? Connection DTO validation
- ? Configuration JSON validation

### Application Layer
- ? ConnectionsAppService (CRUD operations)
- ? File upload services
- ? Cloud storage services

### Data Layer
- ? Connection entity
- ? Migrations (already include new fields)
- ? Repository pattern

### Factory Layer
- ? ConnectionConfigurationFactory (NEW)
- ? Configuration deserialization
- ? Type routing

---

## New Connection Types

### ConnectionType.Ftp
```csharp
public class FTPConnectionConfig : IConnectionConfig
{
    public string Host { get; set; }
    public int Port { get; set; } = 21;
    public string Username { get; set; }
    public string Password { get; set; }
    public bool UseSftp { get; set; }
    public bool UseFtps { get; set; }
    public bool UsePassiveMode { get; set; } = true;
    public string RemoteDirectory { get; set; } = "/";
    public int ConnectionTimeout { get; set; } = 30;
    public int DataConnectionTimeout { get; set; } = 30;
    
    public List<string> Validate() { ... }
}
```

### ConnectionType.AzureBlobStorage
```csharp
public class AzureBlobStorageConnectionConfig : IConnectionConfig
{
    public string AccountName { get; set; }
    public string AccountKey { get; set; }
    public string ContainerName { get; set; }
    public string ConnectionString { get; set; }
    public bool UseConnectionString { get; set; }
    public string CloudEnvironment { get; set; } = "AzureCloud";
    public bool CreateContainerIfNotExists { get; set; } = true;
    public string DefaultAccessTier { get; set; } = "Hot";
    public bool UseManagedIdentity { get; set; }
    public string TenantId { get; set; }
    public int ConnectionTimeout { get; set; } = 30;
    public int MaxConcurrentOperations { get; set; } = 10;
    
    public List<string> Validate() { ... }
}
```

---

## Database Schema

```sql
CREATE TABLE dbo.Connections (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    Name NVARCHAR(255) NOT NULL,
    ConnectionType NVARCHAR(50) NOT NULL, -- "Smtp", "Email", "Sql", "Ftp", "AzureBlobStorage"
    Configuration NVARCHAR(MAX), -- JSON string
    CreatedDate DATETIME NOT NULL,
    ModifiedDate DATETIME,
    TenantId INT
);
```

Example rows:
```
Id: 550e8400-e29b-41d4-a716-446655440000
Name: "Production SFTP"
ConnectionType: "Ftp"
Configuration: {"Host":"sftp.example.com","Port":22,"Username":"user","Password":"***","UseSftp":true}

Id: 550e8400-e29b-41d4-a716-446655440001
Name: "Azure Uploads"
ConnectionType: "AzureBlobStorage"
Configuration: {"AccountName":"storage","ContainerName":"uploads","UseManagedIdentity":true}
```

---

## Testing Connections

```csharp
// UI Button: "Test Connection"
[HttpPost]
[Route("test")]
public async Task<IActionResult> TestConnection(Guid connectionId)
{
    var connection = await _connectionRepository.GetAsync(connectionId);
    var config = ConnectionConfigurationFactory.CreateFromJson(
        connection.Configuration,
        connection.ConnectionType
    );
    
    var isValid = config != null && config.Validate().Count == 0;
    
    if (!isValid)
        return BadRequest("Configuration is invalid");
    
    var canConnect = await _connectionManager.TestConnectionAsync(connectionId);
    
    return Ok(new { success = canConnect });
}
```

---

## Summary

The connection system now supports:

| Type | Purpose | Status |
|------|---------|--------|
| SMTP | Email delivery | ? Existing |
| Email | Email services | ? Existing |
| SQL | Database access | ? Existing |
| FTP | File transfer | ? NEW |
| Azure | Cloud storage | ? NEW |

All integrate seamlessly with:
- ? Factory deserialization
- ? Validation system
- ? Service layer
- ? UI/API layer
- ? Multi-tenant support

**Ready for production use!** ??
