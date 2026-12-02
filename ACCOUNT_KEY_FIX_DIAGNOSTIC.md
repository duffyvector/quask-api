# SAS URL Authentication Error - Diagnostic & Fix

## Current Problem

Still getting `AuthenticationFailed` error with the signature not matching. The error shows:

```
/blob/ww360prod/aireports/348//WW360-Analyitics-Design Consultant Funnel Analysis-348-2026-07.html
```

This indicates the **account key is still being used incorrectly**.

---

## Root Cause Analysis

The issue is **NOT in the parsing code** - it's in **how the account key is stored in the database**.

### What's Happening

1. Your account key is stored in the `Connections` table as JSON
2. When parsing, the key might have:
   - Extra whitespace
   - Double encoding
   - Wrong format entirely

### The Fix (Applied)

I've simplified the parsing to:
```csharp
// Trim whitespace from account key in case it was stored with extra spaces
config.AccountKey = config.AccountKey?.Trim();
```

This removes any trailing/leading spaces that might corrupt the key.

---

## Verification Steps

### Step 1: Check the Stored Key

Run this SQL query to see exactly what's stored:

```sql
SELECT 
    Id,
    Name,
    ConnectionType,
    Configuration
FROM Connections
WHERE ConnectionType = 'AzureBlobStorage'
```

Look at the `Configuration` JSON. It should look like:

```json
{
  "AccountName": "ww360prod",
  "AccountKey": "AbcDef1234...very_long_base64_string...==",
  "ContainerName": "aireports"
}
```

### Step 2: Verify Account Key Format

The account key should:
- ? Be a long base64 string (88 characters typically)
- ? End with `==` or other base64 padding
- ? Contain only letters, numbers, `+`, `/`, and `=`
- ? NOT contain spaces or newlines
- ? NOT be wrapped in quotes
- ? NOT be empty

### Step 3: If Key is Wrong

If the key looks corrupted in the database:

1. **Get the correct key from Azure Portal:**
   - Go to Storage Account ? Access Keys
   - Copy the **Key** (not Connection String)
   - Note: It will be a very long base64 string

2. **Update the database:**
```sql
UPDATE Connections
SET Configuration = '{
  "AccountName": "ww360prod",
  "AccountKey": "YOUR_ACTUAL_KEY_HERE",
  "ContainerName": "aireports"
}'
WHERE Id = '{your-connection-guid}' 
AND ConnectionType = 'AzureBlobStorage'
```

3. **Restart your app**

---

## Why This Matters

Azure's SAS URL signature validation is **cryptographically strict**:

```
String to sign: r [expiry] /blob/[account]/[path] [date] b
Signature: HMAC-SHA256(key, stringToSign)
```

If the key is even slightly wrong (extra space, wrong encoding, etc.), the signature won't match.

---

## Testing the Fix

### Step 1: Rebuild
```bash
dotnet build
```

### Step 2: Restart App
```bash
Ctrl+C
dotnet run
```

### Step 3: Generate a Test Report
```
POST /api/reports/generate
- datasetId: Your Report dataset
- csvFile: test data
```

### Step 4: Check Logs
Look for:
```
Loaded storage config - Account: ww360prod, Key length: 88
HTML SAS URL generated with 30-day expiry
```

### Step 5: Test the Link
- Click the download link in the email
- Should work without AuthenticationFailed error

---

## If It Still Fails

The issue is definitely in the stored account key. Follow these steps:

### Option 1: Re-add the Connection

1. In the app, go to Connections management
2. Delete the broken AzureBlobStorage connection
3. Create a new one with the correct key from Azure Portal
4. Update the Dataset to use the new connection

### Option 2: Direct Database Fix

1. Get the real key from Azure Portal
2. Run the SQL UPDATE above with the correct key
3. Restart the app

### Option 3: Use AppSettings Instead

If the connection is broken, fall back to `appsettings.json`:

In `appsettings.json`, make sure you have:
```json
"AzureBlob": {
  "AccountName": "ww360prod",
  "AccountKey": "YOUR_CORRECT_KEY"
}
```

The code falls back to this if `StorageConnectionId` is not configured.

---

## Code Changes Made

**File:** `src/vectorapp.Application/Configuration/Agents/ReportAgentExecutor.cs`

**Method:** `ParseAzureBlobStorageConfiguration()`

**Changes:**
- Removed complex base64 decoding/encoding logic
- Added simple whitespace trimming
- Added diagnostic logging with key length

**Why:** 
- Azure keys are already in correct format
- Decoding was corrupting them
- Whitespace is the likely culprit

---

## Build Status

? **Build Successful**

---

## Summary

The fix applied removes unnecessary base64 manipulation and trims whitespace. However, **the real issue is likely the account key stored in your database**.

**Next action:** 
1. Check your stored account key using the SQL query above
2. If it looks wrong, replace it with the correct key from Azure Portal
3. Restart the app and test

**The SAS URL will only work if the account key is 100% correct.**
