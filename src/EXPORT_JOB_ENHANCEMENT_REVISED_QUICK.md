# ? ExportJob Enhancement - REVISED (Quick Summary)

## Your Insight
> "ExportConnectionId has the types that need to be supported"

**Exactly right!** Let's simplify.

---

## ?? What to Add (ONLY 3 Fields)

```csharp
public virtual string ExportFilename { get; set; }    // "Sales_{{Date}}"
public virtual string ExportFileFormat { get; set; }  // "CSV", "Excel", "JSON"
public virtual bool IsActive { get; set; } = true;    // Enable/disable
```

---

## ?? Connection Types Already Supported

```
ExportConnectionId ? Connection.ConnectionType

? SMTP         ? Send email with attachment
? Email        ? Send email with attachment
? FTP          ? Upload to FTP server
? AzureBlob    ? Upload to cloud storage
? SQL          ? (You won't use)
```

---

## ?? Step 8 Logic

```csharp
// Get the connection type from ExportConnectionId
switch (exportConnection.ConnectionType)
{
    case "smtp":
    case "email":
        await SendEmailAsync(exportJob, data);
        break;
    
    case "ftp":
        await UploadToFtpAsync(exportJob, data);
        break;
    
    case "azureblobstorage":
        await UploadToAzureBlobAsync(exportJob, data);
        break;
}
```

---

## ? No Need For:
- ? ExportDestination field
- ? ExportTableName field  
- ? ExportStoragePath field
- ? Extra complexity

**ExportConnectionId already has all this!**

---

## ? Timeline

| Task | Time |
|------|------|
| Add 3 fields | 10 min |
| Update DTOs | 5 min |
| Database migration | 5 min |
| Implement exports | 60-90 min |
| **Total** | **~90 min** |

---

## ?? Example

```csharp
var exportJob = new ExportJob
{
    Name = "Sales Report",
    Schedule = "0 2 * * *",
    DateRangeSchedule = "lastmonth",
    
    // NEW fields
    ExportFilename = "Sales_{{Date}}",
    ExportFileFormat = "CSV",
    IsActive = true,
    
    // Use existing connection
    ExportConnectionId = ftpConnectionId,  // FTP connection
};

// Execution:
// 1. Calculate dates
// 2. Query data
// 3. Build filename: "Sales_20240515.csv"
// 4. Convert to CSV
// 5. Get FTP connection type from ExportConnectionId
// 6. Upload via FTP
```

---

**See `EXPORT_JOB_ENHANCEMENT_REVISED_CONNECTION_BASED.md` for full details!**

? **Much cleaner than the original recommendation!**
