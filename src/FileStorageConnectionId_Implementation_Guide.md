# FileStorageConnectionId Implementation for ExportJob

## Overview

Added `FileStorageConnectionId` to the `ExportJob` entity to allow configurable file storage destinations instead of hardcoded Azure Blob Storage configuration.

## What Changed

### 1. **ExportJob Entity** (`src/vectorapp.Core/Configuration/ExportJob.cs`)

Added new property:
```csharp
public virtual Guid? FileStorageConnectionId { get; set; }

[ForeignKey("FileStorageConnectionId")]
public Connection FileStorageConnectionFk { get; set; }
```

This allows each ExportJob to reference a specific Azure Blob Storage connection.

### 2. **DTOs**

#### ExportJobDto (`src/vectorapp.Application.Shared/Configuration/Dtos/ExportJobDto.cs`)
```csharp
public Guid? FileStorageConnectionId { get; set; }
```

#### CreateOrEditExportJobDto (`src/vectorapp.Application.Shared/Configuration/Dtos/CreateOrEditExportJobDto.cs`)
```csharp
public Guid? FileStorageConnectionId { get; set; }
```

### 3. **ExportJobsAppService** (`src/vectorapp.Application/Configuration/ExportJobsAppService.cs`)

Updated `UploadExportToBlobStorageAsync` method:

**Before:**
```csharp
private async Task<string> UploadExportToBlobStorageAsync(byte[] fileContent, Guid exportJobId, string filename)
{
    // Hardcoded to use appsettings configuration only
    var accountName = _appConfiguration["AzureBlob:AccountName"];
    var accountKey = _appConfiguration["AzureBlob:AccountKey"];
    // ...
}
```

**After:**
```csharp
private async Task<string> UploadExportToBlobStorageAsync(
    byte[] fileContent, 
    Guid exportJobId, 
    string filename, 
    Guid? fileStorageConnectionId = null)
{
    // Step 1: Try to use FileStorageConnectionId if provided
    if (fileStorageConnectionId.HasValue)
    {
        var storageConnection = await _lookupConnectionRepository.FirstOrDefaultAsync(fileStorageConnectionId.Value);
        // Parse Azure Blob Storage configuration from Connection
        var blobConfig = storageConnection.GetParsedConfiguration() as AzureBlobStorageConnectionConfig;
        accountName = blobConfig.AccountName;
        accountKey = blobConfig.AccountKey;
    }
    else
    {
        // Step 2: Fall back to appsettings if FileStorageConnectionId is not configured
        accountName = _appConfiguration["AzureBlob:AccountName"];
        accountKey = _appConfiguration["AzureBlob:AccountKey"];
    }
    // ...
}
```

Updated the call in `ExportViaEmailAsync`:
```csharp
string downloadLink = await UploadExportToBlobStorageAsync(fileContent, exportJob.Id, filename, exportJob.FileStorageConnectionId);
```

### 4. **Database Migration**

Created two migration files:
- `20260801_Added FileStorageConnectionId to ExportJob.cs`
- `20260801_Added FileStorageConnectionId to ExportJob.Designer.cs`

The migration adds:
- New column: `FileStorageConnectionId` (uniqueidentifier, nullable)
- Foreign key to `AppConnections` table
- Index on `FileStorageConnectionId`

```sql
ALTER TABLE ExportJobs
ADD FileStorageConnectionId UNIQUEIDENTIFIER NULL;

CREATE INDEX IX_ExportJobs_FileStorageConnectionId
ON ExportJobs(FileStorageConnectionId);

ALTER TABLE ExportJobs
ADD CONSTRAINT FK_ExportJobs_AppConnections_FileStorageConnectionId
FOREIGN KEY (FileStorageConnectionId)
REFERENCES AppConnections(Id);
```

## Usage

### Configuration Options

**Option 1: Use FileStorageConnectionId (Recommended)**
```csharp
var exportJobDto = new CreateOrEditExportJobDto
{
    Name = "My Export Job",
    // ... other properties ...
    FileStorageConnectionId = Guid.Parse("12345678-1234-1234-1234-123456789012")
    // Points to an existing Connection configured with Azure Blob Storage credentials
};
```

**Option 2: Fall back to appsettings (Default)**
```csharp
var exportJobDto = new CreateOrEditExportJobDto
{
    Name = "My Export Job",
    // ... other properties ...
    FileStorageConnectionId = null  // Will use config["AzureBlob:AccountName"] and config["AzureBlob:AccountKey"]
};
```

### appsettings.json Configuration (Fallback)

```json
{
  "AzureBlob": {
    "AccountName": "mystorageaccount",
    "AccountKey": "your-account-key-here"
  }
}
```

### Connection Configuration (Recommended)

Create an `AzureBlobStorage` type Connection in the UI:
- **Name**: "Export Job Storage"
- **ConnectionType**: "AzureBlobStorage"
- **Configuration JSON**:
```json
{
  "accountName": "mystorageaccount",
  "accountKey": "your-account-key-here",
  "containerName": "exports"
}
```

Then reference it in ExportJob:
- **FileStorageConnectionId**: Select the connection from the dropdown

## Benefits

1. **? No Hardcoded Configuration**
   - Each ExportJob can use a different storage account
   - Easy to rotate credentials without code changes

2. **? Flexible Multi-Tenant Support**
   - Different tenants can use different storage accounts
   - Credentials are managed in the Connection entity

3. **? Connection Reusability**
   - Multiple ExportJobs can share the same storage connection
   - Centralized credential management

4. **? Backward Compatible**
   - Existing ExportJobs without FileStorageConnectionId still work
   - Falls back to appsettings automatically
   - No breaking changes

5. **? UI-Friendly**
   - Users can select from existing connections
   - No need to enter credentials in ExportJob form

## Migration Steps

1. **Apply Database Migration**
   ```powershell
   cd src/vectorapp.EntityFrameworkCore
   dotnet ef database update
   ```

2. **Create Storage Connections**
   - Go to Connections management UI
   - Create new `AzureBlobStorage` type connections with your Azure credentials

3. **Update Existing ExportJobs** (Optional)
   - Edit each ExportJob
   - Set `FileStorageConnectionId` to point to the appropriate storage connection
   - Or leave blank to use appsettings fallback

4. **Create New ExportJobs**
   - Select `FileStorageConnectionId` when creating new jobs
   - System will validate the connection type

## Logging

The method includes detailed logging:

```
INFO: Using FileStorageConnectionId: 12345678-1234-1234-1234-123456789012
INFO: Loaded storage config from connection: Export Job Storage
INFO: Uploading file to blob: exportjobs/...
INFO: ? File uploaded successfully (45678 bytes)
INFO: ? SAS URL generated with 7-day expiry
```

Or if using appsettings:
```
INFO: FileStorageConnectionId not configured, using appsettings
INFO: Uploading file to blob: exportjobs/...
```

## Error Handling

The method throws `UserFriendlyException` if:
- FileStorageConnectionId is specified but connection not found
- Connection type is not "AzureBlobStorage"
- Connection JSON configuration is invalid
- Neither FileStorageConnectionId nor appsettings are configured

Example errors:
```
"File storage connection not found for ID: 12345678-1234-1234-1234-123456789012"
"Invalid file storage connection type: FTP"
"Invalid Azure Blob Storage configuration for: MyConnection"
"Blob storage is not properly configured."
```

## Testing

### Test Case 1: With FileStorageConnectionId
1. Create an AzureBlobStorage connection
2. Create ExportJob with FileStorageConnectionId set
3. Execute the job
4. Verify file is uploaded to the specified storage account
5. Verify logs show "Loaded storage config from connection"

### Test Case 2: Fallback to appsettings
1. Create ExportJob without FileStorageConnectionId
2. Ensure appsettings has valid AzureBlob configuration
3. Execute the job
4. Verify file is uploaded using appsettings credentials
5. Verify logs show "using appsettings"

### Test Case 3: Error Handling
1. Create ExportJob with invalid FileStorageConnectionId
2. Execute the job
3. Verify error is thrown with friendly message
4. Verify error is logged

## Files Modified

| File | Changes | Status |
|------|---------|--------|
| `src/vectorapp.Core/Configuration/ExportJob.cs` | Added FileStorageConnectionId property + FK | ? Complete |
| `src/vectorapp.Application.Shared/Configuration/Dtos/ExportJobDto.cs` | Added FileStorageConnectionId property | ? Complete |
| `src/vectorapp.Application.Shared/Configuration/Dtos/CreateOrEditExportJobDto.cs` | Added FileStorageConnectionId property | ? Complete |
| `src/vectorapp.Application/Configuration/ExportJobsAppService.cs` | Updated UploadExportToBlobStorageAsync method | ? Complete |
| `src/vectorapp.EntityFrameworkCore/Migrations/20260801_*.cs` | Added migration files | ? Complete |

## Build Status

- ? All files compile successfully
- ? No compilation errors
- ? No breaking changes
- ? Ready for migration and deployment

## Next Steps

1. Apply database migration
2. Test with existing and new ExportJobs
3. Update UI to show FileStorageConnectionId field
4. Document the feature for end users
5. Update any related documentation
