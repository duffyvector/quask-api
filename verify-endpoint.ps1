#!/usr/bin/env powershell
# ============================================
# Verify ReportsController Endpoint
# ============================================

Write-Host "?? Checking if ReportsController endpoint is available..." -ForegroundColor Cyan
Write-Host ""

$baseUrl = "http://localhost:44301"

# ============================================
# 1. Check if app is running
# ============================================
Write-Host "[1/3] Checking if server is running..." -ForegroundColor Yellow

try {
    $swaggerUrl = "$baseUrl/swagger/index.html"
    $response = Invoke-WebRequest -Uri $swaggerUrl -TimeoutSec 3 -SkipHttpErrorCheck
    
    if ($response.StatusCode -eq 200) {
        Write-Host "? Server is running" -ForegroundColor Green
    }
    else {
        Write-Host "? Server not responding properly" -ForegroundColor Red
        exit 1
    }
}
catch {
    Write-Host "? Server is NOT running" -ForegroundColor Red
    Write-Host "   Start with: dotnet run" -ForegroundColor Yellow
    exit 1
}

# ============================================
# 2. Check if Swagger has Reports endpoint
# ============================================
Write-Host "`n[2/3] Checking Swagger API..." -ForegroundColor Yellow

try {
    $swaggerJson = "$baseUrl/swagger/v1/swagger.json"
    $swaggerResponse = Invoke-RestMethod -Uri $swaggerJson -TimeoutSec 5
    
    # Look for reports endpoint
    $paths = $swaggerResponse.paths
    $reportsEndpoint = $paths."/api/reports/generate" -or $paths."/api/Reports/generate"
    
    if ($reportsEndpoint) {
        Write-Host "? Endpoint found in Swagger!" -ForegroundColor Green
        Write-Host "   Path: /api/reports/generate" -ForegroundColor Cyan
    }
    else {
        Write-Host "? Endpoint NOT found in Swagger" -ForegroundColor Red
        Write-Host "   Available paths containing 'report':" -ForegroundColor Yellow
        
        $reportPaths = $paths.Keys | Where-Object { $_ -like "*report*" }
        if ($reportPaths) {
            $reportPaths | ForEach-Object { Write-Host "   - $_" -ForegroundColor Yellow }
        }
        else {
            Write-Host "   (None found)" -ForegroundColor Yellow
        }
    }
}
catch {
    Write-Host "? Error checking Swagger: $($_.Exception.Message)" -ForegroundColor Red
}

# ============================================
# 3. Try direct access
# ============================================
Write-Host "`n[3/3] Trying direct endpoint access..." -ForegroundColor Yellow

try {
    $reportUrl = "$baseUrl/api/reports/generate"
    $directResponse = Invoke-WebRequest -Uri $reportUrl -Method Options -TimeoutSec 3 -SkipHttpErrorCheck
    
    $statusCode = $directResponse.StatusCode
    
    switch ($statusCode) {
        200 { Write-Host "? Endpoint accessible (200)" -ForegroundColor Green }
        405 { Write-Host "??  Endpoint exists but method not allowed (405)" -ForegroundColor Yellow }
        401 { Write-Host "??  Endpoint exists, authentication required (401)" -ForegroundColor Yellow }
        404 { Write-Host "? Endpoint not found (404)" -ForegroundColor Red }
        default { Write-Host "??  Status code: $statusCode" -ForegroundColor Yellow }
    }
}
catch {
    $statusCode = $_.Exception.Response.StatusCode.Value__
    
    if ($statusCode -eq 404) {
        Write-Host "? Endpoint NOT found (404)" -ForegroundColor Red
    }
    else {
        Write-Host "??  Got status code: $statusCode" -ForegroundColor Yellow
    }
}

# ============================================
# Summary
# ============================================
Write-Host "`n" + "="*50 -ForegroundColor Cyan
Write-Host "SUMMARY" -ForegroundColor Cyan
Write-Host "="*50 -ForegroundColor Cyan

Write-Host "`nIf you see ? for endpoint checks, everything is working."
Write-Host "`nIf you see ?, try:"
Write-Host "  1. dotnet clean"
Write-Host "  2. dotnet build"
Write-Host "  3. dotnet run"
Write-Host ""
