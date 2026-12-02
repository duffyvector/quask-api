# FTP & Azure Blob Storage - Quick Reference

## Files Created

? `FTPConnectionConfig.cs`  
? `AzureBlobStorageConnectionConfig.cs`  
? Updated `ConnectionConfigurationFactory.cs`  
? Updated `ConnectionTypeEnum.cs`  

## FTP Configuration - Quick Setup

### Minimal FTP Config
```json
{
  "Host": "ftp.example.com",
  "Port": 21,
  "Username": "user",
  "Password": "pass"
}
```

### SFTP (Recommended for Security)
```json
{
  "Host": "sftp.example.com",
  "Port": 22,
  "Username": "user",
  "Password": "pass",
  "UseSftp": true
}
```

### FTPS (FTP over SSL)
```json
{
  "Host": "ftps.example.com",
  "Port": 990,
  "Username": "user",
  "Password": "pass",
  "UseFtps": true
}
```

## Azure Blob Storage - Quick Setup

### Account Key Authentication
```json
{
  "AccountName": "mystorageaccount",
  "AccountKey": "your-account-key",
  "ContainerName": "uploads"
}
```

### Connection String
```json
{
  "ConnectionString": "DefaultEndpointsProtocol=https;AccountName=...;AccountKey=...;",
  "ContainerName": "uploads",
  "UseConnectionString": true
}
```

### Managed Identity (Recommended for Azure)
```json
{
  "AccountName": "mystorageaccount",
  "ContainerName": "uploads",
  "UseManagedIdentity": true
}
```

## FTP Properties Reference

| Property | Required | Type | Default |
|----------|----------|------|---------|
| Host | ? | string | - |
| Port | ? | int | 21 |
| Username | ? | string | - |
| Password | ? | string | - |
| UseSftp | ? | bool | false |
| UseFtps | ? | bool | false |
| UsePassiveMode | ? | bool | true |
| ValidateSslCertificate | ? | bool | true |
| RemoteDirectory | ? | string | "/" |
| ConnectionTimeout | ? | int | 30 |
| DataConnectionTimeout | ? | int | 30 |

## Azure Properties Reference

| Property | Required | Type | Default |
|----------|----------|------|---------|
| AccountName | ?* | string | - |
| AccountKey | ?* | string | - |
| ContainerName | ? | string | - |
| ConnectionString | ?* | string | - |
| UseConnectionString | ? | bool | false |
| UseManagedIdentity | ? | bool | false |
| CloudEnvironment | ? | string | AzureCloud |
| DefaultAccessTier | ? | string | Hot |
| CreateContainerIfNotExists | ? | bool | true |

*One authentication method required (AccountKey, ConnectionString, or ManagedIdentity)

## FTP Port Reference

| Protocol | Default Port | Security |
|----------|--------------|----------|
| FTP | 21 | None |
| SFTP | 22 | SSH Encrypted |
| FTPS Implicit | 990 | SSL |
| FTPS Explicit | 21 | TLS |

## Azure Access Tiers

| Tier | Use Case | Cost |
|------|----------|------|
| Hot | Frequent access | Highest storage, lowest access |
| Cool | Infrequent access | Medium storage, medium access |
| Archive | Long-term storage | Lowest storage, highest access |

## Usage in Code

### Get FTP Configuration
```csharp
var config = ConnectionConfigurationFactory.CreateFromJson(
    jsonString, 
    ConnectionType.Ftp
) as FTPConnectionConfig;
```

### Get Azure Configuration
```csharp
var config = ConnectionConfigurationFactory.CreateFromJson(
    jsonString, 
    ConnectionType.AzureBlobStorage
) as AzureBlobStorageConnectionConfig;
```

### Validate Configuration
```csharp
var (isValid, errors) = ConnectionConfigurationFactory.ValidateConfiguration(
    jsonString, 
    "ftp"
);
```

## Enum Values

```csharp
public enum ConnectionType
{
    Smtp,               // Existing
    Email,              // Existing
    Sql,                // Existing
    Ftp,                // NEW - FTP/SFTP/FTPS
    AzureBlobStorage    // NEW - Azure Cloud Storage
}
```

## Integration Points

These configs are automatically supported by:
- ? ConnectionConfigurationFactory
- ? Connection entity deserialization
- ? Configuration validation system
- ? All existing connection management services

## Next Steps

1. Create connection via UI/API with type "FTP" or "AzureBlobStorage"
2. Configure with appropriate credentials
3. Use in your services via factory deserialization
4. Build implementation services that use these configs

## Example: Using FTP Config

```csharp
// Deserialize
var ftpConfig = ConnectionConfigurationFactory.CreateFromJson(
    connection.Configuration,
    connection.ConnectionType
) as FTPConnectionConfig;

// Validate
var errors = ftpConfig.Validate();
if (errors.Count > 0) throw new Exception("Invalid config");

// Connect and upload
using var ftp = new FtpClient(ftpConfig.Host, ftpConfig.Port);
ftp.Credentials = new NetworkCredential(ftpConfig.Username, ftpConfig.Password);
ftp.Connect();
ftp.UploadFile(localFile, ftpConfig.RemoteDirectory + fileName);
```

## Example: Using Azure Config

```csharp
// Deserialize
var azureConfig = ConnectionConfigurationFactory.CreateFromJson(
    connection.Configuration,
    connection.ConnectionType
) as AzureBlobStorageConnectionConfig;

// Validate
var errors = azureConfig.Validate();
if (errors.Count > 0) throw new Exception("Invalid config");

// Create client
var blobClient = new BlobContainerClient(
    new Uri($"https://{azureConfig.AccountName}.blob.core.windows.net/{azureConfig.ContainerName}"),
    new StorageSharedKeyCredential(azureConfig.AccountName, azureConfig.AccountKey)
);

// Upload blob
await blobClient.UploadBlobAsync(fileName, stream);
```

---

? **Ready to use!** Both connection types are integrated and ready for implementation.
