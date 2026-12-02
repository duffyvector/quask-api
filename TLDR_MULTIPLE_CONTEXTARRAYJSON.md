# Multiple contextArrayJson Fields - TL;DR (60 seconds)

## Your Problem
```bash
-F 'contextArrayJson={"CurrentYear":"Jan-May 2026"}'  # ? Got this
-F 'contextArrayJson={"PriorYear":"Jan-May 2025"}'    # ? Lost this
-F 'contextArrayJson={"Store":"ABC"}'                  # ? Lost this
-F 'contextArrayJson={"Region":"NE"}'                  # ? Lost this
```

Only `CurrentYear` was extracted. Others were ignored. ?

## The Root Cause
Code only looked at first value: `field.Value[0]`  
When you have multiple fields with same name, they form a collection: `field.Value[0], field.Value[1], field.Value[2], ...`  
The code never checked indices 1, 2, 3, etc.

## The Fix
Changed from:
```csharp
var value = field.Value[0];  // Only first ?
```

To:
```csharp
foreach (var value in field.Value)  // All values ?
```

## Now It Works
```bash
-F 'contextArrayJson={"CurrentYear":"Jan-May 2026"}'  # ?
-F 'contextArrayJson={"PriorYear":"Jan-May 2025"}'    # ?
-F 'contextArrayJson={"Store":"ABC"}'                  # ?
-F 'contextArrayJson={"Region":"NE"}'                  # ?
```

All 4 fields extracted and merged! ?

## Result
All context variables available:
```csharp
contextArray = {
    "CurrentYear": "Jan-May 2026",
    "PriorYear": "Jan-May 2025",
    "Store": "ABC",
    "Region": "NE"
}
```

Template substitution works perfectly! ??

## Build Status
? Successful

Done!
