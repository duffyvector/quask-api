# Fixing: "Unable to write data to the transport connection"

## ?? Error You're Getting

```powershell
Invoke-RestMethod: Unable to write data to the transport connection: 
An existing connection was forcibly closed by the remote host.
```

## ?? Root Causes (Most Common)

| Cause | Check | Fix |
|-------|-------|-----|
| **Server crashed/hung** | 1. Check if app is running | Restart: `dotnet run` |
| **Request too large** | 2. CSV file too big | Use smaller CSV for testing |
| **SSL/HTTPS issue** | 3. Using HTTP vs HTTPS | Use correct protocol |
| **Timeout** | 4. App taking too long | Increase timeout |
| **Port mismatch** | 5. Wrong port number | Use correct port (44301) |
| **Form data format** | 6. PowerShell form syntax | Fix form construction |

---

## ? Quick Fixes (Try These First)

### Fix 1: Restart Your Application
```powershell
# Stop current app (Ctrl+C in terminal)
# Then restart
dotnet run
```

**Expected:** App starts and shows "Listening on..." messages

---

### Fix 2: Verify App is Running
```powershell
# Test basic connectivity
$response = Invoke-RestMethod -Uri "http://localhost:44301/swagger/index.html" -Method Get

if ($response) {
    Write-Host "? Server is running!"
} else {
    Write-Host "? Server not responding"
}
```

**Expected:** Connection successful

---

### Fix 3: Increase Timeout
```powershell
# Add timeout to your request
$response = Invoke-RestMethod `
    -Uri "http://localhost:44301/api/reports/generate" `
    -Method Post `
    -Form $form `
    -Headers $headers `
    -TimeoutSec 60  # 60-second timeout
```

---

### Fix 4: Use Smaller Test File
```powershell
# Create minimal CSV for testing
$csvContent = @"
Name,Sales
John,50000
Jane,55000
"@

$csvContent | Out-File test_small.csv

# Use this smaller file
$form = @{
    datasetId = $datasetId
    csvFile = Get-Item -Path "test_small.csv"
    contextArrayJson = '{"Year":"2024"}'
}
```

---

## ?? Complete Troubleshooting Script

Save this as `test-report-safe.ps1`:

```powershell
# ============================================
# Safe Report Generation Test Script
# ============================================

param(
    [string]$BaseUrl = "http://localhost:44301",
    [string]$Token = "",
    [string]$DatasetId = "",
    [string]$CsvFile = "test/sample_report_data.csv",
    [int]$TimeoutSec = 60
)

Write-Host "Starting safe report test..." -ForegroundColor Green

# ============================================
# Step 1: Check if server is running
# ============================================
Write-Host "`n[1/5] Checking if server is running..."
try {
    $healthCheck = Invoke-RestMethod `
        -Uri "$BaseUrl/swagger/index.html" `
        -Method Get `
        -TimeoutSec 5
    
    Write-Host "? Server is running" -ForegroundColor Green
}
catch {
    Write-Host "? Server not responding at $BaseUrl" -ForegroundColor Red
    Write-Host "Fix: Start your app with: dotnet run" -ForegroundColor Yellow
    exit 1
}

# ============================================
# Step 2: Validate inputs
# ============================================
Write-Host "`n[2/5] Validating inputs..."

if ([string]::IsNullOrWhiteSpace($Token)) {
    Write-Host "? Token is required" -ForegroundColor Red
    Write-Host "Fix: Provide -Token parameter" -ForegroundColor Yellow
    exit 1
}
Write-Host "? Token provided" -ForegroundColor Green

if ([string]::IsNullOrWhiteSpace($DatasetId)) {
    Write-Host "? DatasetId is required" -ForegroundColor Red
    Write-Host "Fix: Provide -DatasetId parameter" -ForegroundColor Yellow
    exit 1
}
Write-Host "? DatasetId: $DatasetId" -ForegroundColor Green

if (-not (Test-Path $CsvFile)) {
    Write-Host "? CSV file not found: $CsvFile" -ForegroundColor Red
    Write-Host "Fix: Check file path" -ForegroundColor Yellow
    exit 1
}

$fileSize = (Get-Item $CsvFile).Length
Write-Host "? CSV file found: $CsvFile ($fileSize bytes)" -ForegroundColor Green

# Warn about large files
if ($fileSize -gt 10MB) {
    Write-Host "??  Warning: File is large ($fileSize bytes)" -ForegroundColor Yellow
    Write-Host "   This might cause timeout. Consider using smaller CSV for testing." -ForegroundColor Yellow
}

# ============================================
# Step 3: Prepare headers
# ============================================
Write-Host "`n[3/5] Preparing headers..."
$headers = @{
    "Authorization" = "Bearer $Token"
}
Write-Host "? Headers prepared" -ForegroundColor Green

# ============================================
# Step 4: Build form data carefully
# ============================================
Write-Host "`n[4/5] Building form data..."
try {
    $form = @{
        datasetId = $DatasetId
        csvFile = Get-Item -Path $CsvFile
        contextArrayJson = '{"Year":"2024","Department":"Sales"}'
    }
    Write-Host "? Form data built successfully" -ForegroundColor Green
}
catch {
    Write-Host "? Failed to build form: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}

# ============================================
# Step 5: Send request with error handling
# ============================================
Write-Host "`n[5/5] Sending request (timeout: ${TimeoutSec}s)..."
Write-Host "URL: $BaseUrl/api/reports/generate" -ForegroundColor Cyan

try {
    $response = Invoke-RestMethod `
        -Uri "$BaseUrl/api/reports/generate" `
        -Method Post `
        -Form $form `
        -Headers $headers `
        -TimeoutSec $TimeoutSec `
        -ErrorAction Stop
    
    Write-Host "? SUCCESS!" -ForegroundColor Green
    Write-Host "`nResponse:" -ForegroundColor Cyan
    Write-Host ($response | ConvertTo-Json | Out-String)
    
    if ($response.jobId) {
        Write-Host "`n?? Job ID: $($response.jobId)" -ForegroundColor Green
    }
}
catch {
    Write-Host "? FAILED!" -ForegroundColor Red
    Write-Host "`nError: $($_.Exception.Message)" -ForegroundColor Yellow
    
    # Diagnose the error
    $errorType = $_.Exception.GetType().Name
    Write-Host "`nError Type: $errorType" -ForegroundColor Yellow
    
    if ($errorType -contains "TimeoutException") {
        Write-Host "Fix: Server took too long to respond" -ForegroundColor Yellow
        Write-Host "  - Try increasing -TimeoutSec parameter" -ForegroundColor Yellow
        Write-Host "  - Use smaller CSV file" -ForegroundColor Yellow
        Write-Host "  - Check if server is busy" -ForegroundColor Yellow
    }
    elseif ($errorType -contains "HttpRequestException") {
        Write-Host "Fix: Connection error" -ForegroundColor Yellow
        Write-Host "  - Verify server is running" -ForegroundColor Yellow
        Write-Host "  - Check URL and port are correct" -ForegroundColor Yellow
        Write-Host "  - Try again in a few seconds" -ForegroundColor Yellow
    }
    
    Write-Host "`nFull error details:" -ForegroundColor Yellow
    Write-Host $_.Exception | Format-List * -Force
    
    exit 1
}

Write-Host "`n? Test completed successfully!" -ForegroundColor Green
```

---

## ?? How to Use the Safe Script

### Step 1: Save the script
```powershell
# Copy the script above and save as: test-report-safe.ps1
```

### Step 2: Get your values
```powershell
# Get token (from your app login or auth endpoint)
$token = "<REDACTED>"

# Get dataset ID
$datasetId = "550e8400-e29b-41d4-a716-446655440000"
```

### Step 3: Run the script
```powershell
# Basic usage
.\test-report-safe.ps1 -Token $token -DatasetId $datasetId

# With custom timeout
.\test-report-safe.ps1 -Token $token -DatasetId $datasetId -TimeoutSec 120

# With custom CSV file
.\test-report-safe.ps1 `
    -Token $token `
    -DatasetId $datasetId `
    -CsvFile "C:\path\to\large_file.csv" `
    -TimeoutSec 120
```

---

## ?? Troubleshooting by Error Type

### Error: "Connection forcibly closed"
```
? Server crashed or hung up

Try:
1. Restart app: dotnet run
2. Wait 10 seconds
3. Run test again
4. Check application logs for errors
```

### Error: "Timeout"
```
? Request took too long

Try:
1. Use smaller CSV file
2. Increase timeout: -TimeoutSec 120
3. Check if server is busy
4. Restart app
```

### Error: "Connection refused"
```
? Wrong host/port or app not running

Try:
1. Verify app is running: dotnet run
2. Check port is correct (44301 in your case)
3. Verify URL spelling
```

### Error: "401 Unauthorized"
```
? Invalid or expired token

Try:
1. Get new token from auth endpoint
2. Verify token format
3. Check Authorization header spelling
```

### Error: "400 Bad Request"
```
? Invalid request format

Try:
1. Verify CSV file path
2. Check DatasetId format (GUID)
3. Verify contextArrayJson is valid JSON
```

---

## ?? Detailed Diagnostic Steps

### Step 1: Check Server Status
```powershell
# Check if server is responsive
$url = "http://localhost:44301/swagger/index.html"
try {
    $response = Invoke-WebRequest -Uri $url -TimeoutSec 5
    Write-Host "? Server is up" -ForegroundColor Green
} catch {
    Write-Host "? Server is down: $($_.Exception.Message)" -ForegroundColor Red
}
```

### Step 2: Check Token
```powershell
# Verify token is valid
$token = "your-token-here"
$headers = @{ "Authorization" = "Bearer $token" }

try {
    $response = Invoke-RestMethod `
        -Uri "http://localhost:44301/api/services/app/session/GetCurrentLoginInformations" `
        -Method Get `
        -Headers $headers `
        -TimeoutSec 5
    
    Write-Host "? Token is valid" -ForegroundColor Green
    Write-Host $response
} catch {
    Write-Host "? Token invalid or expired: $($_.Exception.Message)" -ForegroundColor Red
}
```

### Step 3: Check CSV File
```powershell
# Verify CSV file
$csvPath = "test/sample_report_data.csv"

if (-not (Test-Path $csvPath)) {
    Write-Host "? CSV file not found" -ForegroundColor Red
} else {
    $file = Get-Item $csvPath
    Write-Host "? CSV file found" -ForegroundColor Green
    Write-Host "   Path: $($file.FullName)" -ForegroundColor Cyan
    Write-Host "   Size: $($file.Length) bytes" -ForegroundColor Cyan
    
    # Show first few lines
    Write-Host "   Content preview:" -ForegroundColor Cyan
    Get-Content $csvPath | Select-Object -First 3 | ForEach-Object { Write-Host "   $_" }
}
```

### Step 4: Test Form Data
```powershell
# Verify form construction
$datasetId = "550e8400-e29b-41d4-a716-446655440000"
$csvPath = "test/sample_report_data.csv"

try {
    $form = @{
        datasetId = $datasetId
        csvFile = Get-Item -Path $csvPath
        contextArrayJson = '{"Year":"2024"}'
    }
    
    Write-Host "? Form data valid" -ForegroundColor Green
    Write-Host "   Keys: $($form.Keys -join ', ')" -ForegroundColor Cyan
} catch {
    Write-Host "? Form data error: $($_.Exception.Message)" -ForegroundColor Red
}
```

---

## ? Recommended Testing Flow

### 1?? Swagger UI (Best Initial Test)
```
No setup needed
Perfect for file uploads
Instant feedback
```

### 2?? Safe PowerShell Script
```
Use test-report-safe.ps1
Has built-in diagnostics
Better error messages
```

### 3?? Simple cURL
```
If PowerShell keeps failing
More reliable for multipart
Cross-platform
```

---

## ?? Alternative: Use Swagger Instead

If PowerShell keeps failing, use Swagger:

```
1. dotnet run
2. Open: http://localhost:44301/swagger/index.html
3. Find: POST /api/reports/generate
4. Click: "Try it out"
5. Upload: test/sample_report_data.csv
6. Execute
```

**Swagger is more reliable for file uploads!**

---

## ?? Checklist

Before trying again:

- [ ] App is running (`dotnet run`)
- [ ] App shows "Listening on http://localhost:44301"
- [ ] You have valid JWT token
- [ ] You have Report dataset GUID
- [ ] CSV file exists and is not too large
- [ ] You're using PowerShell 5.0+

---

## ?? Next Steps

1. **Use the safe script** (`test-report-safe.ps1`)
2. **Or switch to Swagger** (more reliable for files)
3. **Share any remaining errors**

Let me know what happens! ??
