# ?? Quick Reference: StorageConnectionId + ArchivePathTemplate

## Two Configuration Levels

### Level 1: WHERE Reports Are Stored (Path)
**Field:** `Dataset.ArchivePathTemplate`
```
Template: reports/{{year}}/{{month}}/{{franchiseNumber}}/{{reportName}}
Result:   reports/2025/06/F001/SalesReport/SalesReport-F001-2025-06.html
```

### Level 2: WHICH Azure Account Stores Reports (Storage)
**Field:** `Dataset.StorageConnectionId`
```
Points to Connection ? Loads AzureBlob Config ? Gets AccountName + AccountKey
                   ? Stores in that account
```

---

## Setup Flow

### Step 1??: Create Connection (if needed)
```
Name: "Production Storage"
ConnectionType: "AzureBlob"
Configuration: JSON with accountName, accountKey, containerName
```

### Step 2??: Assign to Dataset
```csharp
dataset.StorageConnectionId = connectionId;      // Which account
dataset.ArchivePathTemplate = "reports/{{...}}"; // Where in account
```

### Step 3??: Generate Report
```
API Call ? Uses Dataset ? Gets Connection ? Gets Credentials 
        ? Gets Template ? Generates Path ? Uploads to Account
```

---

## Code Changes Summary

### Added to ReportAgentExecutor

```csharp
// New dependency
private readonly IRepository<Connection, Guid> _connectionRepository;

// New method to parse configuration
private AzureBlobStorageConnectionConfig ParseAzureBlobStorageConfiguration(string configJson)

// Updated methods now accept Dataset parameter
private async Task<string> UploadHtmlToBlobStorageAsync(..., Dataset dataset, ...)
private async Task<string> UploadPdfToBlobStorageAsync(..., Dataset dataset = null)
```

### Flow in Upload Methods

```csharp
if (dataset?.StorageConnectionId.HasValue == true)
{
    // Load from Connection
    var connection = await _connectionRepository.FirstOrDefaultAsync(dataset.StorageConnectionId.Value);
    var config = ParseAzureBlobStorageConfiguration(connection.Configuration);
    accountName = config.AccountName;
    accountKey = config.AccountKey;
}
else
{
    // Fall back to appsettings
    accountName = _appConfiguration["AzureBlob:AccountName"];
    accountKey = _appConfiguration["AzureBlob:AccountKey"];
}
```

---

## Multi-Dataset Scenario

```
Dataset A: "Sales Report"
??? StorageConnectionId: NULL
??? ArchivePathTemplate: aireports/{{...}}
??? Uses: appsettings account + template

Dataset B: "Compliance Report"
??? StorageConnectionId: {GUID-prod}
??? ArchivePathTemplate: compliance/{{...}}
??? Uses: Production account + compliance path

Dataset C: "Test Report"
??? StorageConnectionId: {GUID-dev}
??? ArchivePathTemplate: test/{{...}}
??? Uses: Dev account + test path
```

---

## Connection Configuration JSON

### Minimal (Account Key):
```json
{
  "accountName": "myaccount",
  "accountKey": "account-key-here",
  "containerName": "reports"
}
```

### Full (All Options):
```json
{
  "accountName": "myaccount",
  "accountKey": "account-key-here",
  "containerName": "reports",
  "useConnectionString": false,
  "useManagedIdentity": false,
  "cloudEnvironment": "AzureCloud",
  "createContainerIfNotExists": true,
  "defaultAccessTier": "Hot",
  "connectionTimeout": 30,
  "maxConcurrentOperations": 10
}
```

---

## Logging Output

When StorageConnectionId is used:

```
INFO: Using StorageConnectionId: {GUID}
INFO: Loaded storage config from connection: {NAME}
INFO: Account: {accountName}, Container: {containerName}
INFO: Uploading blob to: path/file.html
INFO: SAS URL generated with 7-day expiry
```

---

## Error Scenarios

| Situation | Result |
|-----------|--------|
| StorageConnectionId = NULL | Uses appsettings (OK) |
| StorageConnectionId = Invalid GUID | Error: Connection not found |
| ConnectionType ? AzureBlob | Error: Invalid type |
| Bad JSON in Configuration | Error: Parse failed |
| Missing AccountName/Key | Error: Validation failed |

---

## Key Points

? **Backward Compatible:** NULL StorageConnectionId uses appsettings
? **Per-Dataset:** Each dataset can use different account
? **Combined:** Works with ArchivePathTemplate for full control
? **Flexible:** Supports Account Key, Connection String, Managed Identity
? **Secure:** Credentials stored in database Connection table
? **Logged:** Detailed logging for debugging

---

## You Now Have

1. **ArchivePathTemplate** ? Controls WHERE (path) in account
2. **StorageConnectionId** ? Controls WHICH (account)
3. Together ? Complete flexibility for report storage!

---

**Status:** ? Production Ready

**Build:** ? Successful

**Breaking Changes:** ? None (fully backward compatible)
