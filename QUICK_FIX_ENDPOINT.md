# ? Quick Fix: Endpoint Not Showing

## Problem
Endpoint not available in Postman or Swagger

## Solution (Most Likely Works)

```bash
# Stop app (Ctrl+C)

dotnet clean
dotnet build  
dotnet run
```

Then check Swagger:
```
http://localhost:44301/swagger/index.html
```

Look for **"Reports"** ? **"POST /api/reports/generate"**

## If Still Missing

Run:
```powershell
.\verify-endpoint.ps1
```

This diagnoses the issue.

## Status Codes

- **200** = ? Works!
- **401** = ? Needs auth (works, add token)
- **404** = ? Missing (rebuild!)
- **405** = ? Found but wrong method

## Most Likely Cause

Stale build cache. The `dotnet clean` + rebuild should fix it.

**Try that first! ??**
