# Dynamic String Replacements - Quick Reference

## What Changed?
The hard-coded dictionary in `ExpandQuery` is now **configurable per Dataset** via JSON stored in the database.

## Quick Setup

### Step 1: Apply Migration
```bash
dotnet ef database update
```

### Step 2: Configure Replacements for a Dataset
Store JSON in `Dataset.StringReplacements`:

```json
[
  {"name": "your location", "value": "store locations"},
  {"name": "where are you", "value": "location address"},
  {"name": "how much", "value": "pricing cost"}
]
```

### Step 3: Use It
No code changes needed! When `WebChatAgentExecutorV2` executes:
1. Loads `StringReplacements` from Dataset
2. Applies your custom replacements
3. Falls back to defaults if needed

## Key Points

| Aspect | Detail |
|--------|--------|
| **Storage** | `Dataset.StringReplacements` (NVARCHAR(MAX)) |
| **Format** | JSON array of {name, value} objects |
| **Backward Compat** | Yes - falls back to hard-coded if empty |
| **Per-Dataset** | Yes - each Dataset has its own replacements |
| **Performance** | Parsed once per request |
| **Error Handling** | Gracefully ignored if JSON invalid |

## Example Configurations

### E-commerce Site
```json
[
  {"name": "your products", "value": "inventory catalog"},
  {"name": "how much", "value": "pricing"},
  {"name": "where are you", "value": "store location address"}
]
```

### Service Provider
```json
[
  {"name": "your service", "value": "service offerings availability"},
  {"name": "availability", "value": "appointment slots"},
  {"name": "your area", "value": "service coverage region"}
]
```

### Custom Industry
```json
[
  {"name": "your showroom", "value": "display location contact"},
  {"name": "my nearest", "value": "closest branch"},
  {"name": "opening times", "value": "hours of operation"}
]
```

## Code Flow

```csharp
// Before
var expandedQuery = ExpandQuery(userPrompt);  // Hard-coded only

// After
var dynamicReplacements = ParseStringReplacements(dataset?.StringReplacements);
var expandedQuery = ExpandQuery(userPrompt, dynamicReplacements);  // Dynamic + default
```

## Troubleshooting

| Issue | Solution |
|-------|----------|
| Replacements not applied | Check JSON format is valid array of {name, value} |
| Fall back to defaults | StringReplacements is null/empty/invalid JSON |
| Performance slow | Replacements are parsed once per request - normal |
| Query not expanding | Check hard-coded switch() cases still apply |

## Default Replacements (Fallback)

These are always applied if not overridden by dynamic config:
- `your showroom` ? `showroom locations store`
- `your location` ? `store locations branches`
- `your store` ? `store locations branches`
- `where are you` ? `location store address contact`
- And 16 more...

## Testing

```csharp
// Test dynamic replacement
var dataset = new Dataset { 
    StringReplacements = @"[{""name"":""test"",""value"":""replaced""}]" 
};
var result = executor.ExecuteAsync(dataset, "test query");
// Verifies: "test query" becomes "replaced query"
```

---

**Reference**: See `STRING_REPLACEMENTS_DYNAMIC_CONFIGURATION_COMPLETE.md` for full details
