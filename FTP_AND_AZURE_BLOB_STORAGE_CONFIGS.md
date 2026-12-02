# FTP and Azure Blob Storage Connection Configs

## Overview

Two new connection configuration classes have been created to extend the connection configuration system:

1. **FTPConnectionConfig** - For FTP/SFTP/FTPS file transfer protocols
2. **AzureBlobStorageConnectionConfig** - For Azure cloud storage

## FTPConnectionConfig

### Purpose
Configuration for FTP server connections supporting multiple protocols:
- Standard FTP (File Transfer Protocol)
- SFTP (SSH File Transfer Protocol) - Secure, SSH-based
- FTPS (FTP over SSL/TLS) - FTP with encryption

### Properties

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| **Host** | string | - | FTP server hostname or IP address |
| **Port** | int | 21 | Server port (21 for FTP, 22 for SFTP, 990 for FTPS) |
| **Username** | string | - | Authentication username |
| **Password** | string | - | Authentication password |
| **UseSftp** | bool | false | Use SFTP instead of standard FTP |
| **UseFtps** | bool | false | Use FTPS (FTP with SSL/TLS) |
| **UsePassiveMode** | bool | true | Use passive mode (often required behind firewalls) |
| **ValidateSslCertificate** | bool | true | Validate SSL certificate (set false for self-signed) |
| **RemoteDirectory** | string | "/" | Default directory on FTP server |
| **ConnectionTimeout** | int | 30 | Connection timeout in seconds |
| **DataConnectionTimeout** | int | 30 | Data connection timeout in seconds |

### Example Configuration

#### Standard FTP
```json
{
  "Host": "ftp.example.com",
  "Port": 21,
  "Username": "myuser",
  "Password": "mypassword",
  "UseSftp": false,
  "UseFtps": false,
  "UsePassiveMode": true,
  "RemoteDirectory": "/uploads"
}
```

#### SFTP (Secure)
```json
{
  "Host": "sftp.example.com",
  "Port": 22,
  "Username": "myuser",
  "Password": "mypassword",
  "UseSftp": true,
  "UsePassiveMode": true,
  "RemoteDirectory": "/secure/uploads"
}
```

#### FTPS (Encrypted)
```json
{
  "Host": "ftps.example.com",
  "Port": 990,
  "Username": "myuser",
  "Password": "mypassword",
  "UseFtps": true,
  "ValidateSslCertificate": true
}
```

### Validation Rules
- Host is required
- Port must be between 1 and 65535
- Username is required
- Password is required
- ConnectionTimeout must be greater than 0
- DataConnectionTimeout must be greater than 0

---

## AzureBlobStorageConnectionConfig

### Purpose
Configuration for Azure Blob Storage cloud storage connections. Supports multiple authentication methods and cloud environments.

### Properties

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| **AccountName** | string | - | Azure Storage account name |
| **AccountKey** | string | - | Azure Storage account key (primary/secondary) |
| **ContainerName** | string | - | Blob container name |
| **ConnectionString** | string | - | Full connection string (alternative to AccountName + AccountKey) |
| **UseConnectionString** | bool | false | Use connection string instead of account name + key |
| **CloudEnvironment** | string | "AzureCloud" | Cloud environment (AzureCloud, AzureChinaCloud, etc.) |
| **CreateContainerIfNotExists** | bool | true | Auto-create container if missing |
| **DefaultAccessTier** | string | "Hot" | Access tier (Hot, Cool, Archive) |
| **UseManagedIdentity** | bool | false | Use managed identity authentication |
| **TenantId** | string | - | Tenant ID for managed identity (optional) |
| **ConnectionTimeout** | int | 30 | Connection timeout in seconds |
| **MaxConcurrentOperations** | int | 10 | Maximum concurrent operations |

### Authentication Methods

#### 1. Account Name + Key (Standard)
```json
{
  "AccountName": "mystorageaccount",
  "AccountKey": "DefaultEndpointsProtocol=https;AccountName=...",
  "ContainerName": "uploads",
  "UseConnectionString": false
}
```

#### 2. Connection String
```json
{
  "ConnectionString": "DefaultEndpointsProtocol=https;AccountName=mystorageaccount;AccountKey=...;EndpointSuffix=core.windows.net",
  "ContainerName": "uploads",
  "UseConnectionString": true
}
```

#### 3. Managed Identity (Azure App Service/Functions)
```json
{
  "AccountName": "mystorageaccount",
  "ContainerName": "uploads",
  "UseManagedIdentity": true,
  "TenantId": "optional-tenant-id"
}
```

### Access Tiers
- **Hot**: Frequently accessed data (higher access cost, lower storage cost)
- **Cool**: Infrequently accessed data (lower access cost, higher storage cost)
- **Archive**: Rarely accessed, long-term retention (lowest storage cost)

### Cloud Environments
- **AzureCloud**: Public Azure (default)
- **AzureChinaCloud**: Azure China
- **AzureUSGovernment**: Azure US Government
- **AzureGermanCloud**: Azure Germany

### Example Configurations

#### Public Azure with Account Key
```json
{
  "AccountName": "mystorageaccount",
  "AccountKey": "your-account-key-here",
  "ContainerName": "reports",
  "CloudEnvironment": "AzureCloud",
  "DefaultAccessTier": "Hot",
  "CreateContainerIfNotExists": true
}
```

#### Azure with Managed Identity
```json
{
  "AccountName": "mystorageaccount",
  "ContainerName": "reports",
  "UseManagedIdentity": true,
  "CloudEnvironment": "AzureCloud",
  "DefaultAccessTier": "Cool"
}
```

#### Azure China Cloud
```json
{
  "AccountName": "mystorageaccount",
  "AccountKey": "your-account-key",
  "ContainerName": "uploads",
  "CloudEnvironment": "AzureChinaCloud"
}
```

### Validation Rules
When **UseConnectionString = true**:
- ConnectionString is required

When **UseManagedIdentity = true**:
- AccountName is required
- AccountKey is NOT required

When neither is true (standard):
- AccountName is required
- AccountKey is required

Always required:
- ContainerName is required
- ConnectionTimeout must be > 0
- MaxConcurrentOperations must be > 0
- CloudEnvironment must be valid
- DefaultAccessTier must be valid (Hot, Cool, or Archive)

---

## Integration with Connection Factory

Both new connection types are automatically integrated with the `ConnectionConfigurationFactory`:

### Creating from JSON

#### FTP
```csharp
var ftpConfig = ConnectionConfigurationFactory.CreateFromJson(
    jsonString, 
    "ftp"  // or ConnectionType.Ftp
);
```

#### Azure Blob Storage
```csharp
var azureConfig = ConnectionConfigurationFactory.CreateFromJson(
    jsonString, 
    "azureblobstorage"  // or ConnectionType.AzureBlobStorage
);
```

### Validating Configuration

```csharp
var (isValid, errors) = ConnectionConfigurationFactory.ValidateConfiguration(
    jsonString, 
    "ftp"
);

if (!isValid)
{
    foreach (var error in errors)
        Console.WriteLine($"Validation error: {error}");
}
```

### Getting Configuration Type

```csharp
var configType = ConnectionConfigurationFactory.GetConfigurationType("azureblobstorage");
// Returns: typeof(AzureBlobStorageConnectionConfig)
```

---

## Updated Enum

The `ConnectionType` enum has been updated with two new values:

```csharp
public enum ConnectionType
{
    Smtp,                 // Existing
    Email,                // Existing
    Sql,                  // Existing
    Ftp,                  // NEW
    AzureBlobStorage      // NEW
}
```

---

## File Changes

### New Files Created
1. **src/vectorapp.Core.Shared/Configuration/Connections/FTPConnectionConfig.cs**
2. **src/vectorapp.Core.Shared/Configuration/Connections/AzureBlobStorageConnectionConfig.cs**

### Modified Files
1. **src/vectorapp.Core.Shared/Configuration/Connections/ConnectionConfigurationFactory.cs**
   - Added FTP and AzureBlobStorage cases to `CreateFromJson()`
   - Added FTP and AzureBlobStorage cases to `GetConfigurationType()`

2. **src/vectorapp.Core.Shared/Configuration/ConnectionTypeEnum.cs**
   - Added `Ftp` enum value
   - Added `AzureBlobStorage` enum value

---

## Next Steps

### To use these in your application:

1. **Create connections** through the Connection management UI or API
2. **Select the connection type** (FTP or AzureBlobStorage)
3. **Enter configuration details** specific to that type
4. **Use in your services** to access FTP or Azure storage

### Implementation Example

```csharp
// In ConnectionsAppService or any service
var connection = await _connectionRepository.FirstOrDefaultAsync(c => c.Id == connectionId);

// Deserialize based on type
var config = ConnectionConfigurationFactory.CreateFromJson(
    connection.Configuration,
    connection.ConnectionType
);

if (config is FTPConnectionConfig ftpConfig)
{
    // Use FTP connection
    // Example: Upload file to FTP server
}
else if (config is AzureBlobStorageConnectionConfig azureConfig)
{
    // Use Azure Blob Storage
    // Example: Upload file to Azure
}
```

---

## Build Status

? **New files created successfully**  
? **Factory updated**  
? **Enum updated**  
?? **Note**: Enum changes may require application restart when hot reload is active

---

## Summary

You now have two powerful new connection types:

- **FTP**: For file transfer protocols (FTP, SFTP, FTPS)
- **Azure Blob Storage**: For cloud-based file storage with multiple authentication methods

Both follow the same pattern as existing connection configs and integrate seamlessly with the connection factory system.
