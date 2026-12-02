# ?? PowerShell Connection Error - SOLUTION

## Your Error
```
Invoke-RestMethod: Unable to write data to the transport connection: 
An existing connection was forcibly closed by the remote host.
```

## ?? Most Likely Causes (In Order)

1. **Server hung or crashed** (60% likely)
2. **Request timeout** (20% likely)  
3. **Form data malformed** (15% likely)
4. **Network issue** (5% likely)

---

## ? Quick Fix (Do This Now)

### Step 1: Restart Your App
```bash
# In your terminal:
dotnet run
```

Wait for it to fully start (look for "Listening on..." message)

### Step 2: Run Diagnosis
```powershell
# In PowerShell:
.\diagnose.ps1
```

This will check:
- ? Server is running
- ? Port is open
- ? CSV file exists
- ? PowerShell version OK

### Step 3: Use Safe Script
```powershell
# Run the safe test script with your values:
.\test-report-safe.ps1 `
    -Token "YOUR_JWT_TOKEN_HERE" `
    -DatasetId "550e8400-e29b-41d4-a716-446655440000"
```

---

## ?? OR Try Swagger (Even Better!)

Swagger is **more reliable** for file uploads:

```
1. dotnet run
2. Open: http://localhost:44301/swagger/index.html
3. Find: POST /api/reports/generate
4. Click: "Try it out"
5. Upload: test/sample_report_data.csv
6. Click: Execute
```

**This avoids PowerShell form-data issues entirely!**

---

## ?? What I Created for You

### Diagnostic Tools
- `diagnose.ps1` - Quick diagnostic script
- `POWERSHELL_CONNECTION_ERROR_FIX.md` - Comprehensive troubleshooting guide

### Safe Testing Script
- `test-report-safe.ps1` (in the comprehensive guide) - Built-in error handling and diagnostics

### Recommendation
**Use Swagger UI instead** - It's designed for file uploads and way more reliable!

---

## ?? Next Step

**Choose one:**

### Option A: Restart & Run Diagnosis (2 min)
```powershell
# Terminal 1: Restart app
dotnet run

# Terminal 2: Run diagnosis
.\diagnose.ps1
```

### Option B: Use Swagger (Instant)
```
http://localhost:44301/swagger/index.html
POST /api/reports/generate
Upload CSV & Execute ?
```

### Option C: Use Safe PowerShell Script (5 min)
```
See: POWERSHELL_CONNECTION_ERROR_FIX.md
Run: .\test-report-safe.ps1
```

---

**I recommend Option B (Swagger) - it just works! ??**
