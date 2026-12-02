#!/usr/bin/env powershell
# ============================================
# Quick Diagnosis: Connection Error Fix
# ============================================

Write-Host "?? Diagnosing connection issue..." -ForegroundColor Cyan
Write-Host ""

# ============================================
# 1. Check if app is running
# ============================================
Write-Host "[1/4] Checking if server is running on port 44301..." -ForegroundColor Yellow

try {
    $testUrl = "http://localhost:44301/swagger/index.html"
    $response = Invoke-WebRequest -Uri $testUrl -TimeoutSec 3 -SkipHttpErrorCheck
    
    if ($response.StatusCode -eq 200) {
        Write-Host "? Server IS running" -ForegroundColor Green
        Write-Host "   Status: Online" -ForegroundColor Green
    }
}
catch {
    Write-Host "? Server is NOT running" -ForegroundColor Red
    Write-Host "   Fix: Start app with: dotnet run" -ForegroundColor Yellow
    Write-Host ""
    exit 1
}

# ============================================
# 2. Check network connectivity
# ============================================
Write-Host "`n[2/4] Testing basic connectivity..." -ForegroundColor Yellow

try {
    $result = Test-NetConnection -ComputerName "localhost" -Port 44301 -WarningAction SilentlyContinue
    
    if ($result.TcpTestSucceeded) {
        Write-Host "? Port 44301 is open" -ForegroundColor Green
    } else {
        Write-Host "? Port 44301 is not open" -ForegroundColor Red
        exit 1
    }
}
catch {
    Write-Host "??  Could not test port, trying alternative..." -ForegroundColor Yellow
}

# ============================================
# 3. Check form construction
# ============================================
Write-Host "`n[3/4] Checking form data construction..." -ForegroundColor Yellow

$csvFile = "test/sample_report_data.csv"

if (-not (Test-Path $csvFile)) {
    Write-Host "? CSV file not found: $csvFile" -ForegroundColor Red
    Write-Host "   Expected location: $(Get-Location)\$csvFile" -ForegroundColor Yellow
    exit 1
}

$fileSize = (Get-Item $csvFile).Length
Write-Host "? CSV file found: $csvFile" -ForegroundColor Green
Write-Host "   Size: $fileSize bytes" -ForegroundColor Cyan

if ($fileSize -eq 0) {
    Write-Host "? CSV file is empty!" -ForegroundColor Red
    exit 1
}

if ($fileSize -gt 50MB) {
    Write-Host "??  CSV file is very large ($fileSize bytes)" -ForegroundColor Yellow
    Write-Host "   This might cause timeout" -ForegroundColor Yellow
}

# ============================================
# 4. Recommend solution
# ============================================
Write-Host "`n[4/4] Checking PowerShell version..." -ForegroundColor Yellow

$psVersion = $PSVersionTable.PSVersion.Major
Write-Host "? PowerShell version: $psVersion" -ForegroundColor Green

if ($psVersion -lt 5) {
    Write-Host "??  PowerShell 5.0+ recommended for -Form parameter" -ForegroundColor Yellow
}

# ============================================
# Summary
# ============================================
Write-Host "`n" + "="*50 -ForegroundColor Cyan
Write-Host "DIAGNOSIS SUMMARY" -ForegroundColor Cyan
Write-Host "="*50 -ForegroundColor Cyan

Write-Host "`n? Good News:"
Write-Host "   - Server is running"
Write-Host "   - Port is open"
Write-Host "   - CSV file is ready"

Write-Host "`n?? Recommendation:"
Write-Host "   Use the safe script:" -ForegroundColor Green
Write-Host "   .\test-report-safe.ps1 -Token <YOUR_TOKEN> -DatasetId <YOUR_GUID>" -ForegroundColor Green

Write-Host "`n?? See: POWERSHELL_CONNECTION_ERROR_FIX.md" -ForegroundColor Cyan
Write-Host ""
