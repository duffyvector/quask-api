# Enhanced Blob Upload - Diagnostic & Resolution Guide

## Changes Made

I've enhanced the `UploadHtmlToBlobStorageAsync` method with:

1. **Unique Filenames** - Added millisecond timestamp to force new uploads
   ```csharp
   var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
   htmlFileName = Path.GetFileNameWithoutExtension(htmlFileName) + $"_{timestamp}.html";
   ```

2. **Comprehensive Logging** - Added diagnostic logs at every step:
   - Account key length verification
   - Container access/creation
   - Upload success/failure
   - SAS URL generation with URL display
   - Error details at each stage

3. **Error Handling** - Wrapped each operation in try-catch for detailed error reporting

---

## The Real Issue: Account Key in Database

The **timestamp forcing a unique filename** is a workaround. The real problem is still likely:

### Problem Indicators

If you're still getting `AuthenticationFailed` errors, it means:

1. ? The account key in your database is **corrupted/wrong**
2. ? The account key in `appsettings.json` is **corrupted/wrong**
3. ? The SAS URL is being generated but signature validation fails

### How to Verify the Account Key is Actually Wrong

Run this SQL query:

```sql
SELECT 
    Configuration
FROM Connections
WHERE ConnectionType = 'AzureBlobStorage'
```

Look at the JSON. Extract the `AccountKey` value and copy it exactly.

Then go to **Azure Portal** ? Your Storage Account ? **Access Keys** ? Copy the **Key** value

**Compare them:** Do they match exactly (character for character)?

- **If they match**: Skip to section "If Keys Match"
- **If they don't match**: Skip to section "If Keys Don't Match"

---

## If Keys Don't Match

### Step 1: Get the Correct Key from Azure

1. Open Azure Portal
2. Navigate to your storage account (ww360prod)
3. Click **Access Keys** on left sidebar
4. Copy the full **Key** value (it's a very long base64 string)
5. Example format: `AbcDefGhijk...very long...==`

### Step 2: Update Database

Run this SQL UPDATE:

```sql
UPDATE Connections
SET Configuration = JSON_OBJECT(
    'AccountName', 'ww360prod',
    'AccountKey', 'PASTE_YOUR_CORRECT_KEY_HERE',
    'ContainerName', 'aireports'
)
WHERE ConnectionType = 'AzureBlobStorage'
AND Id = '{your-connection-id}'  -- Optional: filter to specific connection
```

Or update via UI if you have a Connections management page.

### Step 3: Restart App

```bash
Ctrl+C
dotnet run
```

### Step 4: Test

Generate a new report. Check logs for:

```
Account key length: 88 characters
Container ready
Blob uploaded successfully
SAS URL generated successfully
SAS URL: https://ww360prod.blob.core.windows.net/aireports/...
```

---

## If Keys Match

If the keys match but you're still getting auth errors, the issue is **encoding/whitespace**:

### Step 1: Check for Whitespace

The stored key might have leading/trailing spaces. In SQL:

```sql
SELECT 
    JSON_EXTRACT(Configuration, '$.AccountKey') as key,
    LEN(JSON_EXTRACT(Configuration, '$.AccountKey')) as key_length
FROM Connections
WHERE ConnectionType = 'AzureBlobStorage'
```

Look at the `key_length`. It should be around **88 characters**.

If it's significantly different, there might be extra whitespace or corruption.

### Step 2: Clean Up the Key

If there's extra whitespace, update it:

```sql
UPDATE Connections
SET Configuration = JSON_SET(
    Configuration,
    '$.AccountKey',
    TRIM(JSON_EXTRACT(Configuration, '$.AccountKey'))
)
WHERE ConnectionType = 'AzureBlobStorage'
```

### Step 3: Restart & Test

```bash
Ctrl+C
dotnet run
```

Generate a report and check if the SAS URL works now.

---

## Testing the SAS URL Now

### What to Check in Logs

After generating a report, look for:

```
[INFO] Uploading HTML to blob storage with dynamic archive path...
[INFO] Using StorageConnectionId: {guid}
[INFO] Loaded storage config from connection: {name}
[INFO] Creating blob container client for: https://ww360prod.blob.core.windows.net/aireports
[INFO] Account key length: 88 characters
[INFO] Ensuring container exists...
[INFO] Container ready
[INFO] Uploading HTML blob: {path}/{filename_with_timestamp}.html
[INFO] HTML content size: {size} bytes
[INFO] Blob uploaded successfully
[INFO] Content-Type header set successfully
[INFO] HTML blob uploaded successfully to archive: {path}
[INFO] Generating SAS URL...
[INFO] SAS URL generated successfully
[INFO] SAS URL: https://ww360prod.blob.core.windows.net/aireports/{path}/{filename}.html?sv=2023-11-09&se=...
```

If you see all these, the upload worked and SAS URL was generated correctly.

### Testing the URL

1. Copy the SAS URL from the logs or email
2. Open it in a browser
3. It should:
   - ? Display the HTML report (not download)
   - ? Show no authentication errors
   - ? Render the report content

If you get `AuthenticationFailed`, the account key is definitely wrong.

---

## Code Changes Summary

**File:** `src/vectorapp.Application/Configuration/Agents/ReportAgentExecutor.cs`

**Method:** `UploadHtmlToBlobStorageAsync()`

**Changes:**
- Added `System.IO` using statement (for Path class)
- Added timestamp to filenames (ensures unique files, forces new uploads)
- Added comprehensive error logging at each step
- Changed `BlobSasUri` to `Uri` type (correct type)
- Wrapped all operations in try-catch for detailed error handling
- Added container access validation
- Added SAS URL display in logs

**Lines Changed:** ~40 lines (enhanced error handling & diagnostics)

**Build Status:** ? Successful

---

## Next Steps

### Immediate Action

1. **Check your account key** using the SQL queries above
2. **Compare with Azure Portal** - do they match?
3. **If they don't match** - update the database with the correct key
4. **Restart the app** and test

### If You Need Help

Provide:
1. Output from the SQL query showing your stored account key
2. The actual key from Azure Portal (for comparison - NOT in shared screenshots!)
3. The full error message from the browser when clicking the SAS URL
4. The complete logs from the report generation

---

## Why the Timestamp Helps

Even if the key is wrong, adding a timestamp to the filename:
- Forces a new blob to be created
- Means old cached credentials won't interfere
- Gives you a fresh SAS URL to test
- Helps isolate whether it's a key problem or a caching problem

If the new SAS URL STILL fails with the same error, the key is definitely the issue.

---

## Summary Checklist

```
? Run SQL query to check stored account key
? Compare with Azure Portal key
? If different: Update database with correct key
? If same: Check for whitespace/encoding issues
? Trim whitespace if present
? Restart app (Ctrl+C, dotnet run)
? Generate new report
? Check logs for SAS URL generation
? Copy SAS URL from logs
? Open URL in browser
? Verify it displays the report (not error)
? If it works: Problem solved! ??
? If it fails: Account key is definitely wrong, must replace
```

---

**The enhanced logging will tell you exactly where the problem is!** Check the logs carefully when generating the next report. They'll show you precisely which step is failing.
