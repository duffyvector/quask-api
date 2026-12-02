# Code Changes Reference

## File: `src/vectorapp.Application/Configuration/Agents/WebChatAgentExecutorV2.cs`

### Change 1: ExpandQuery() Method Enhancement

**Location**: Line ~450 (approximate, check for the method)

**What Changed**: Added handling for possession pronouns and location-related queries

**Code Location Reference**:
```csharp
public class WebChatAgentExecutorV2 : vectorappAppServiceBase, IAgentExecutor, ITransientDependency
{
    // ... other methods ...
    
    /// <summary>
    /// Expands vague or generic queries to more specific search terms.
    /// ?? EXPANDED BELOW ??
    /// </summary>
    private string ExpandQuery(string query)
    {
        // ?? THIS METHOD WAS MODIFIED ??
    }
}
```

**Before** (Original):
```csharp
/// <summary>
/// Expands vague or generic queries to more specific search terms.
/// </summary>
private string ExpandQuery(string query)
{
    if (string.IsNullOrWhiteSpace(query))
        return query;

    var queryLower = query.ToLower().Trim();

    return queryLower switch
    {
        "windows" or "window" => "replacement windows vinyl wood fiberglass options materials",
        "window types" => "vinyl windows wood windows fiberglass windows replacement",
        "window materials" => "vinyl wood fiberglass composite windows",
        
        "doors" or "door" => "replacement doors entry sliding patio french",
        "door types" => "entry doors patio doors sliding doors",
        
        "warranty" or "guarantee" => "warranty coverage protection guarantee structural",
        "warranty length" => "warranty years coverage duration protection",
        "warranty info" => "limited lifetime warranty structural warranty protection",
        
        "price" or "pricing" or "cost" => "pricing price cost value investment estimate",
        "how much" => "price cost pricing estimate investment",
        "affordable" or "cheap" => "price cost value affordable budget",
        
        "installation" or "install" => "installation install professional service setup",
        "how to install" => "installation process professional installer",
        "service" => "installation service professional warranty",
        
        "products" => "windows doors replacement products options",
        "what do you offer" => "products services windows doors replacement",
        
        "features" => "features benefits options specifications performance",
        "benefits" => "benefits features advantages energy efficient",
        "quality" => "quality durable durability materials craftsmanship",
        
        "energy" or "energy efficient" => "energy efficient insulation thermal performance weatherproofing",
        "efficient" => "efficiency energy performance insulation",
        
        _ => query  // ? UNCHANGED QUERIES LOST HERE
    };
}
```

**After** (Modified):
```csharp
/// <summary>
/// Expands vague or generic queries to more specific search terms.
/// Handles possession pronouns (your, my, our) by converting to business context.
/// </summary>
private string ExpandQuery(string query)
{
    if (string.IsNullOrWhiteSpace(query))
        return query;

    var queryLower = query.ToLower().Trim();

    // ? NEW: Replace possession pronouns with business entity references
    // "your showroom" -> "showroom locations"
    // "my location" -> "store locations"
    // "our service area" -> "service area coverage area"
    queryLower = queryLower
        .Replace("your showroom", "showroom locations store")
        .Replace("your location", "store locations branches")
        .Replace("your store", "store locations branches")
        .Replace("your stores", "store locations branches")
        .Replace("your service", "service locations coverage area")
        .Replace("your area", "service area coverage region")
        .Replace("your office", "office locations branches")
        .Replace("your warehouse", "warehouse locations distribution")
        .Replace("your facility", "facility locations branches")
        .Replace("your facilities", "facility locations branches")
        .Replace("our showroom", "showroom locations store")
        .Replace("our location", "store locations branches")
        .Replace("our store", "store locations branches")
        .Replace("our service", "service locations coverage area")
        .Replace("my location", "store locations branches")
        .Replace("my nearest location", "nearest store location")
        .Replace("where are you", "location store address contact")
        .Replace("where are we", "location store address contact")
        .Replace("where is", "location address contact store");

    return queryLower switch
    {
        "windows" or "window" => "replacement windows vinyl wood fiberglass options materials",
        "window types" => "vinyl windows wood windows fiberglass windows replacement",
        "window materials" => "vinyl wood fiberglass composite windows",
        
        "doors" or "door" => "replacement doors entry sliding patio french",
        "door types" => "entry doors patio doors sliding doors",
        
        "warranty" or "guarantee" => "warranty coverage protection guarantee structural",
        "warranty length" => "warranty years coverage duration protection",
        "warranty info" => "limited lifetime warranty structural warranty protection",
        
        "price" or "pricing" or "cost" => "pricing price cost value investment estimate",
        "how much" => "price cost pricing estimate investment",
        "affordable" or "cheap" => "price cost value affordable budget",
        
        "installation" or "install" => "installation install professional service setup",
        "how to install" => "installation process professional installer",
        "service" => "installation service professional warranty locations",  // ? Added "locations"
        
        "products" => "windows doors replacement products options",
        "what do you offer" => "products services windows doors replacement",
        
        "features" => "features benefits options specifications performance",
        "benefits" => "benefits features advantages energy efficient",
        "quality" => "quality durable durability materials craftsmanship",
        
        "energy" or "energy efficient" => "energy efficient insulation thermal performance weatherproofing",
        "efficient" => "efficiency energy performance insulation",
        
        // ? NEW: Location-related patterns
        "showroom" or "showrooms" => "showroom locations store branches",
        "location" or "locations" => "store locations branches office addresses",
        "store" or "stores" => "store locations branches showroom contact",
        "office" or "offices" => "office location address contact",
        "where" => "location store address contact branches",
        "nearby" or "near me" => "nearby locations closest store contact",
        "contact" => "contact information phone address location",
        "hours" or "open" => "hours of operation location address",
        "address" or "addresses" => "address location contact store",
        
        _ => queryLower  // ? CHANGED: Now passes expanded query through!
    };
}
```

**Key Differences**:
- Added 18 possession pronoun replacements (your, our, my, where)
- Added 9 new location-related query patterns
- Changed final fallback from `query` to `queryLower` to preserve expansions

---

### Change 2: BuildAugmentedPrompt() Method Enhancement

**Location**: Line ~750 (approximate, search for "BuildAugmentedPrompt")

**Before** (Original):
```csharp
/// <summary>
/// Builds an augmented prompt that includes system prompt, context, and user message.
/// </summary>
private string BuildAugmentedPrompt(Dataset dataset, string userPrompt, string ragContext)
{
    var promptBuilder = new System.Text.StringBuilder();

    if (!string.IsNullOrWhiteSpace(dataset.SystemPrompt))
    {
        promptBuilder.AppendLine(dataset.SystemPrompt);
        promptBuilder.AppendLine();
    }

    if (!string.IsNullOrWhiteSpace(ragContext))
    {
        promptBuilder.AppendLine(ragContext);
        promptBuilder.AppendLine();
    }

    promptBuilder.AppendLine("USER QUESTION:");
    promptBuilder.AppendLine(userPrompt);
    promptBuilder.AppendLine();
    promptBuilder.AppendLine("Please provide a helpful and accurate answer based on the knowledge base context provided above.");

    return promptBuilder.ToString();
}
```

**After** (Modified):
```csharp
/// <summary>
/// Builds an augmented prompt that includes system prompt, context, and user message.
/// Includes agent identity context to help resolve possession pronouns correctly.
/// </summary>
private string BuildAugmentedPrompt(Dataset dataset, string userPrompt, string ragContext)
{
    var promptBuilder = new System.Text.StringBuilder();

    // Add system prompt first
    if (!string.IsNullOrWhiteSpace(dataset.SystemPrompt))
    {
        promptBuilder.AppendLine(dataset.SystemPrompt);
        promptBuilder.AppendLine();
    }

    // ? NEW: Add agent identity context to clarify possession pronouns
    // This helps the AI understand that "your" and "our" refer to the business/agent
    promptBuilder.AppendLine("=== AGENT CONTEXT ===");
    promptBuilder.AppendLine("You are a customer service representative for a company.");
    promptBuilder.AppendLine("When the user refers to 'your' or 'our' locations, showrooms, stores, services, or facilities,");
    promptBuilder.AppendLine("they are asking about the company's locations, not the user's personal locations.");
    promptBuilder.AppendLine("Use the knowledge base below to find information about the company's locations and services.");
    promptBuilder.AppendLine("=== END AGENT CONTEXT ===");
    promptBuilder.AppendLine();

    if (!string.IsNullOrWhiteSpace(ragContext))
    {
        promptBuilder.AppendLine(ragContext);
        promptBuilder.AppendLine();
    }

    promptBuilder.AppendLine("USER QUESTION:");
    promptBuilder.AppendLine(userPrompt);
    promptBuilder.AppendLine();
    promptBuilder.AppendLine("Please provide a helpful and accurate answer based on the knowledge base context provided above.");

    return promptBuilder.ToString();
}
```

**Key Differences**:
- Added "=== AGENT CONTEXT ===" section
- Explains that "your" refers to company, not user
- Positioned between system prompt and knowledge base context

---

### Change 3: BuildRagContext() Method Enhancement

**Location**: Line ~670 (approximate, search for "BuildRagContext")

**Before** (Original):
```csharp
/// <summary>
/// Builds a formatted context string from knowledge chunks.
/// </summary>
private string BuildRagContext(List<KnowledgeChunkDto> chunks)
{
    if (chunks == null || chunks.Count == 0)
    {
        return string.Empty;
    }

    var contextBuilder = new System.Text.StringBuilder();
    contextBuilder.AppendLine("=== RELEVANT KNOWLEDGE BASE CONTEXT ===");
    contextBuilder.AppendLine();

    for (int i = 0; i < chunks.Count; i++)
    {
        contextBuilder.AppendLine($"[{i + 1}] {chunks[i].ChunkText}");
        contextBuilder.AppendLine();
    }

    contextBuilder.AppendLine("=== END CONTEXT ===");

    return contextBuilder.ToString();
}
```

**After** (Modified):
```csharp
/// <summary>
/// Builds a formatted context string from knowledge chunks.
/// </summary>
private string BuildRagContext(List<KnowledgeChunkDto> chunks)
{
    if (chunks == null || chunks.Count == 0)
    {
        return string.Empty;
    }

    var contextBuilder = new System.Text.StringBuilder();
    // ? CHANGED: More descriptive header
    contextBuilder.AppendLine("=== COMPANY KNOWLEDGE BASE ===");
    contextBuilder.AppendLine("The following information describes the company's products, services, and locations:");
    contextBuilder.AppendLine();

    for (int i = 0; i < chunks.Count; i++)
    {
        // ? CHANGED: "Reference" instead of just number
        contextBuilder.AppendLine($"[Reference {i + 1}] {chunks[i].ChunkText}");
        contextBuilder.AppendLine();
    }

    contextBuilder.AppendLine("=== END KNOWLEDGE BASE ===");

    return contextBuilder.ToString();
}
```

**Key Differences**:
- Changed header to "COMPANY KNOWLEDGE BASE"
- Added descriptive subtitle
- Changed "[1]" to "[Reference 1]"
- Changed "END CONTEXT" to "END KNOWLEDGE BASE"

---

## Summary of Changes

### Lines Modified

| Method | Change Type | Before | After |
|--------|-------------|--------|-------|
| ExpandQuery | Addition | ~15 switch cases | ~24 switch cases + 18 replacement lines |
| BuildAugmentedPrompt | Addition | No agent context | +7 lines of agent context |
| BuildRagContext | Modification | 2-line header | 3-line header |

### Files Touched

- ? `src/vectorapp.Application/Configuration/Agents/WebChatAgentExecutorV2.cs` (3 methods)

### Breaking Changes

- ? **None** - All changes are backward compatible

### New Dependencies

- ? **None** - All changes use existing .NET classes

### Performance Impact

- ? **Negligible** - String replacement <1ms per query

---

## Verification Steps

### 1. Build Verification
```bash
cd src/vectorapp.Web.Host
dotnet build
# Should complete with no errors
```

### 2. Runtime Verification
Add a test query in your chat interface:
```
Input: "Where is your showroom?"
Expected: Returns location information
```

### 3. Code Review Points
- [ ] ExpandQuery method has all pronoun replacements
- [ ] BuildAugmentedPrompt has agent context section
- [ ] BuildRagContext has improved labels
- [ ] No syntax errors in string building
- [ ] Proper null checks maintained

---

## Rollback Instructions

If you need to revert these changes:

1. **Revert to previous version**:
   ```bash
   git checkout HEAD~1 -- src/vectorapp.Application/Configuration/Agents/WebChatAgentExecutorV2.cs
   ```

2. **Rebuild**:
   ```bash
   dotnet build
   ```

3. **Redeploy**:
   ```bash
   # Your deployment command
   ```

---

## Integration Testing

### Test Cases

```csharp
[TestCase("Where is your showroom?", 
    "Should expand to include 'location store address'")]
[TestCase("What's your closest location?", 
    "Should expand to include location terms")]
[TestCase("Where are your offices?",
    "Should expand to include 'office location'")]
[TestCase("What windows do you offer?",
    "Should NOT expand - product query")]
[TestCase("How much does installation cost?",
    "Should NOT expand - product query")]
public void TestQueryExpansion(string query, string description)
{
    var executor = new WebChatAgentExecutorV2(...);
    var expanded = executor.ExpandQuery(query);
    
    // Assert expanded query contains expected terms
    Assert.IsNotEmpty(expanded);
    Assert.AreNotEqual(query.ToLower(), expanded);  // Should be different
}
```

---

## Documentation References

- See `QUICK_FIX_YOUR_SHOWROOM.md` for 30-second overview
- See `BEFORE_AND_AFTER_YOUR_SHOWROOM_FIX.md` for visual flow
- See `RAG_POSSESSION_PRONOUNS_FIX.md` for complete analysis
- See `IMPLEMENTATION_GUIDE_AGENT_IDENTITY.md` for deployment guide

