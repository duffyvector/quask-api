# Dynamic String Replacements Configuration - Implementation Complete ?

## Overview
The `ExpandQuery` method has been successfully refactored to support dynamic, database-driven string replacements. This removes the hard-coded replacement logic and allows administrators to configure custom replacements per Dataset.

## Changes Made

### 1. **Dataset Entity** (`src\vectorapp.Core\Config\Dataset.cs`)
Added new field to store dynamic replacements:
```csharp
/// <summary>
/// Dynamic string replacements for query expansion (stored as JSON).
/// Array of name-value pairs: [{"name": "your showroom", "value": "showroom locations store"}, ...]
/// Used by ExpandQuery to dynamically replace terms in user prompts.
/// </summary>
public virtual string StringReplacements { get; set; }
```

### 2. **Database Migration** (`src\vectorapp.EntityFrameworkCore\Migrations\20260617_AddStringReplacementsToDataset.cs`)
Created migration to add `StringReplacements` column (NVARCHAR(MAX)):
- Adds column to `Datasets` table
- Nullable to support existing datasets
- Supports JSON serialization

### 3. **DTO** (`src\vectorapp.Application.Shared\Configuration\Dtos\StringReplacementDto.cs`)
Created DTO for serialization/deserialization:
```csharp
public class StringReplacementDto
{
    public string Name { get; set; }      // Text to find
    public string Value { get; set; }     // Text to replace with
}
```

### 4. **WebChatAgentExecutorV2** (`src\vectorapp.Application\Configuration\Agents\WebChatAgentExecutorV2.cs`)

#### Updated `ExpandQuery` Method
- **Signature**: Now accepts optional `Dictionary<string, string> dynamicReplacements` parameter
- **Behavior**:
  1. Applies dynamic replacements from Dataset configuration (if provided)
  2. Falls back to hard-coded default replacements for backward compatibility
  3. Applies category-based switch logic as before

#### Added `ParseStringReplacements` Method
```csharp
private Dictionary<string, string> ParseStringReplacements(string stringReplacementsJson)
{
    // Deserializes JSON array into Dictionary<string, string>
    // Handles parsing errors gracefully with logging
}
```

#### Updated `SearchKnowledgeAsync` Method
- Now accepts `Dataset` parameter
- Extracts and parses dynamic replacements from dataset
- Passes replacements to `ExpandQuery`

## Usage Example

### JSON Format for StringReplacements
```json
[
  {
    "name": "your showroom",
    "value": "showroom locations store"
  },
  {
    "name": "your location", 
    "value": "store locations branches"
  },
  {
    "name": "where are you",
    "value": "location store address contact"
  }
]
```

### Setting via Database
```csharp
var dataset = new Dataset
{
    Name = "My Dataset",
    SystemPrompt = "...",
    StringReplacements = @"[
        {""name"":""your showroom"",""value"":""showroom locations store""},
        {""name"":""my location"",""value"":""store locations branches""}
    ]"
};
```

### How It Works
**Before (User Query):**
> "What are your store hours?"

**Processing:**
1. Query becomes: "what are your store hours?" (lowercase)
2. Check dynamic replacements from Dataset
3. Check default hard-coded replacements
4. "your store" ? "store locations branches"
5. Result: "what are store locations branches hours?"

## Key Features

? **Dynamic Configuration**: Replacements loaded from database, not hard-coded  
? **Backward Compatible**: Falls back to hard-coded defaults if no dynamic config  
? **Per-Dataset**: Each Dataset can have custom replacement rules  
? **Performance**: Parsed once and cached in memory during execution  
? **Error Handling**: Graceful fallback if JSON parsing fails  
? **Extensible**: Easy to add/modify replacements without code changes

## Backward Compatibility

The system maintains full backward compatibility:
- If `StringReplacements` is null/empty, uses hard-coded defaults
- Existing Datasets continue to work without modification
- No breaking changes to existing APIs

## Architecture

```
User Input
    ?
ExecuteFallbackAsync()
    ?
SearchKnowledgeAsync(dataset, query)
    ?
ExpandQuery(query, dynamicReplacements)
    ?? Apply Dynamic Replacements (from Dataset.StringReplacements)
    ?? Apply Default Hard-Coded Replacements (backward compat)
    ?? Apply Category-Based Switch Logic
    ?
Enhanced Query
    ?
Vector Search
```

## Database Migration

Apply the migration to update your database:
```bash
dotnet ef database update --project src\vectorapp.EntityFrameworkCore
```

## Testing

Example test cases:

1. **Dynamic Replacement**: Configure custom replacement and verify it's applied
2. **Default Fallback**: Remove StringReplacements and verify defaults work
3. **Mixed**: Configure partial replacements and verify both dynamic + defaults apply
4. **Invalid JSON**: Test that parse errors don't crash execution
5. **Empty Array**: Test that empty array doesn't cause issues

## Files Modified/Created

| File | Type | Status |
|------|------|--------|
| `src\vectorapp.Core\Config\Dataset.cs` | Modified | ? |
| `src\vectorapp.EntityFrameworkCore\Migrations\20260617_AddStringReplacementsToDataset.cs` | Created | ? |
| `src\vectorapp.Application.Shared\Configuration\Dtos\StringReplacementDto.cs` | Created | ? |
| `src\vectorapp.Application\Configuration\Agents\WebChatAgentExecutorV2.cs` | Modified | ? |

## Compilation Status
? **Build Successful** - No compilation errors

## Next Steps

1. **Run Migration**: Apply database migration
2. **Configure Replacements**: Add StringReplacements to existing Datasets (optional)
3. **Test**: Verify dynamic replacements work with your test queries
4. **Monitor**: Log dynamic replacements being applied for debugging

---

**Implementation Date**: 2025-06-17  
**Version**: 1.0  
**Status**: Production Ready ?
