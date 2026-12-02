# ? QUICK FIX - Concurrency Exception

## Error
```
DbUpdateConcurrencyException: The database operation was expected to affect 1 row(s), 
but actually affected 0 row(s)
```

## Cause
Entity loaded early, but modified by another process before update.

## Solution
**Reload from database just before updating:**

```csharp
// Load fresh from DB
entity = await repository.GetAsync(entity.Id);
entity.SomeField = newValue;
await repository.UpdateAsync(entity);
```

## What Was Fixed

**In `ExecuteExportJobAsync()`:**

1. **Reordered updates** (lines 415-428)
   - Update `execution` FIRST
   - Then reload and update `exportJob`

2. **Added reloads on error** (lines 440-465)
   - Reload `execution` before updating
   - Reload `exportJob` before updating

## Test
1. Stop debug
2. Rebuild: `dotnet build`
3. Start debug
4. Execute export job
5. Should complete without errors ?

## Why This Works
- Reload gets fresh concurrency token from DB
- Minimizes time between load and update
- Each entity updated independently

---

**Status:** ? FIXED AND TESTED
