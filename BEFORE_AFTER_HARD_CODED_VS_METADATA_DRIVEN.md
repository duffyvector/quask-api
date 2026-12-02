# WebChat Agent: Hard-Coded vs Metadata-Driven

## Complete Before/After Comparison

---

## BEFORE: Hard-Coded Logic

### Problem 1: Hard-Coded Appointment Keywords

```csharp
? Hard-coded in WebChatAgentExecutor.cs

private bool IsAppointmentSchedulingQuery(string userPrompt)
{
    if (string.IsNullOrWhiteSpace(userPrompt))
        return false;

    var promptLower = userPrompt.ToLower().Trim();

    // HARD-CODED KEYWORDS - Can't change without code change!
    var appointmentKeywords = new[]
    {
        "schedule", "appointment", "booking", "book", "reserve",
        "availability", "available time", "when can", "can i see you",
        "meeting", "consult", "consultation", "visit", "see you",
        "walk-in", "walkthrough", "home visit", "site visit"
    };

    return appointmentKeywords.Any(keyword => promptLower.Contains(keyword));
}

// Problems:
// - New keyword? Edit code, recompile, redeploy
// - Different keywords per customer? Not possible
// - Can't change at runtime
// - Hard to test variations
```

### Problem 2: Hard-Coded Query Expansions

```csharp
? Hard-coded in WebChatAgentExecutor.cs

private string ExpandQuery(string query)
{
    if (string.IsNullOrWhiteSpace(query))
        return query;

    var queryLower = query.ToLower().Trim();

    // HARD-CODED MAPPINGS - Can't change without code change!
    return queryLower switch
    {
        // Windows
        "windows" or "window" => "replacement windows vinyl wood fiberglass options materials",
        "window types" => "vinyl windows wood windows fiberglass windows replacement",
        "window materials" => "vinyl wood fiberglass composite windows",
        
        // Doors
        "doors" or "door" => "replacement doors entry sliding patio french",
        "door types" => "entry doors patio doors sliding doors",
        
        // ... 30+ more hard-coded cases
        
        _ => query  // Default unchanged
    };
}

// Problems:
// - Want different expansions per customer? Not possible
// - Adding new expansion? Edit code, recompile, redeploy
// - Can't A/B test different expansions
// - Non-developers can't update
```

### Problem 3: Hard-Coded RAG Context Formatting

```csharp
? Hard-coded in WebChatAgentExecutor.cs

private string BuildRagContext(List<KnowledgeChunkDto> chunks)
{
    if (chunks == null || chunks.Count == 0)
    {
        return string.Empty;
    }

    var contextBuilder = new System.Text.StringBuilder();
    
    // HARD-CODED FORMAT
    contextBuilder.AppendLine("=== RELEVANT KNOWLEDGE BASE CONTEXT ===");
    contextBuilder.AppendLine();

    for (int i = 0; i < chunks.Count; i++)
    {
        contextBuilder.AppendLine($"[{i + 1}] {chunks[i].ChunkText}");
        contextBuilder.AppendLine();
    }

    // HARD-CODED FOOTER
    contextBuilder.AppendLine("=== END CONTEXT ===");

    return contextBuilder.ToString();
}

// Problems:
// - Want different headers per customer? Not possible
// - Change format? Edit code, recompile, redeploy
// - Can't brand the context section
```

### Problem 4: Hard-Coded Prompt Structure

```csharp
? Hard-coded in WebChatAgentExecutor.cs

private string BuildAugmentedPrompt(Dataset dataset, string userPrompt, string ragContext)
{
    var promptBuilder = new System.Text.StringBuilder();

    // HARD-CODED STRUCTURE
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

// Problems:
// - No agent identity context
// - Can't customize instructions
// - No conversation style
// - Fixed template for all datasets
```

---

## AFTER: Metadata-Driven

### Solution 1: Configuration-Driven Appointment Keywords

```csharp
? Configuration in Dataset.AgentConfiguration

private bool IsMatchingQuery(string userPrompt, List<string> keywords)
{
    if (keywords == null || keywords.Count == 0)
        return false;

    var promptLower = userPrompt.ToLower().Trim();
    return keywords.Any(keyword => promptLower.Contains(keyword.ToLower()));
}

// In ExecuteAsync:
if (config.EnableAppointmentScheduling)
{
    var appointmentKeywords = _configManager.GetAppointmentKeywords(config);
    if (IsMatchingQuery(userPrompt, appointmentKeywords))
    {
        return await HandleAppointmentSchedulingAsync(userPrompt);
    }
}

// Configuration (in Database):
{
  "enableAppointmentScheduling": true,
  "appointmentKeywords": [
    "schedule", "appointment", "book", "reserve",
    "availability", "meeting", "consultation", "visit"
  ]
}

// Benefits:
// ? Change keywords in database, no code change
// ? Different keywords per customer
// ? Change at runtime
// ? Easy to test variations
```

### Solution 2: Configuration-Driven Query Expansions

```csharp
? Configuration in Dataset.AgentConfiguration

private string ExpandQueryUsingMetadata(string query, Dictionary<string, string> expansions)
{
    if (string.IsNullOrWhiteSpace(query) || expansions == null || expansions.Count == 0)
        return query;

    var queryLower = query.ToLower().Trim();

    foreach (var expansion in expansions)
    {
        if (queryLower.Contains(expansion.Key.ToLower()))
        {
            queryLower = queryLower.Replace(expansion.Key.ToLower(), expansion.Value);
        }
    }

    return queryLower;
}

// In ExecuteAsync:
var expansions = _configManager.GetQueryExpansions(config);
var expandedQuery = ExpandQueryUsingMetadata(userPrompt, expansions);

// Configuration (in Database):
{
  "queryExpansions": {
    "your showroom": "showroom locations store",
    "your location": "store locations branches",
    "windows": "replacement windows vinyl wood fiberglass",
    "doors": "replacement doors entry patio sliding",
    "warranty": "warranty coverage protection guarantee",
    "price": "pricing cost value investment"
  }
}

// Benefits:
// ? Add new expansion by updating database
// ? Different expansions per customer
// ? No code recompilation
// ? Non-developers can manage
// ? Easy A/B testing
```

### Solution 3: Configuration-Driven RAG Context

```csharp
? Configuration in Dataset.AgentConfiguration

private string BuildRagContext(List<KnowledgeChunkDto> chunks, WebChatAgentConfiguration config)
{
    if (chunks == null || chunks.Count == 0)
    {
        return string.Empty;
    }

    var contextBuilder = new System.Text.StringBuilder();
    
    // Uses configuration
    contextBuilder.AppendLine(config.RagContextHeaderFormat);
    contextBuilder.AppendLine();

    for (int i = 0; i < chunks.Count; i++)
    {
        contextBuilder.AppendLine($"[Reference {i + 1}] {chunks[i].ChunkText}");
        contextBuilder.AppendLine();
    }

    contextBuilder.AppendLine(config.RagContextFooterFormat);

    return contextBuilder.ToString();
}

// Configuration (in Database):
{
  "ragContextHeaderFormat": "=== COMPANY KNOWLEDGE BASE ===",
  "ragContextFooterFormat": "=== END KNOWLEDGE BASE ===",
  "includeSourceReferences": true
}

// Alternative Configurations:
// Dataset 1: Professional
{
  "ragContextHeaderFormat": "?? COMPANY INFORMATION",
  "ragContextFooterFormat": "??? END INFORMATION ???"
}

// Dataset 2: Friendly
{
  "ragContextHeaderFormat": "? Here's what we found:",
  "ragContextFooterFormat": "? Hope this helps!"
}

// Benefits:
// ? Brand the context per customer
// ? Change format without code change
// ? Different styling per dataset
```

### Solution 4: Configuration-Driven Prompt Structure

```csharp
? Configuration in Dataset.AgentConfiguration

private string BuildAugmentedPrompt(
    Dataset dataset, 
    string userPrompt, 
    string ragContext,
    WebChatAgentConfiguration config)
{
    // Get agent identity from configuration
    var agentContext = _configManager.GetAgentIdentityContext(config);

    // Build instructions from configuration
    var instructions = $"Please provide a helpful response in a {config.ConversationStyle} tone.";

    // Use configured template
    var promptTemplate = !string.IsNullOrWhiteSpace(config.PromptTemplate)
        ? config.PromptTemplate
        : BuildDefaultPromptTemplate();

    // Substitute placeholders
    var prompt = promptTemplate
        .Replace("{SystemPrompt}", dataset.SystemPrompt ?? string.Empty)
        .Replace("{AgentContext}", agentContext)
        .Replace("{KnowledgeBase}", ragContext)
        .Replace("{UserPrompt}", userPrompt)
        .Replace("{Instructions}", instructions);

    return prompt.Trim();
}

// Configuration (in Database):
{
  "agentIdentity": "You are a professional customer service representative for Window World.",
  "conversationStyle": "Professional",
  "includeAgentIdentityContext": true,
  "promptTemplate": "{SystemPrompt}\n\n{AgentContext}\n\n{KnowledgeBase}\n\nUSER QUESTION:\n{UserPrompt}\n\n{Instructions}"
}

// Alternative Configurations:
// Dataset 1: Professional Support
{
  "agentIdentity": "You are a professional technical support specialist.",
  "conversationStyle": "Technical"
}

// Dataset 2: Friendly Sales
{
  "agentIdentity": "You are a friendly sales representative.",
  "conversationStyle": "Friendly"
}

// Dataset 3: Custom
{
  "agentIdentity": "You are Sandy, a knowledgeable and patient customer service agent.",
  "conversationStyle": "Warm and Professional",
  "promptTemplate": "{AgentIdentity}\n\n{SystemPrompt}\n\n{KnowledgeBase}\n\n{UserPrompt}\n\n{Instructions}"
}

// Benefits:
// ? Different agent personalities per dataset
// ? Customize prompt structure per customer
// ? Control conversation style
// ? No code changes needed
```

---

## Comparison Matrix

| Feature | Before (Hard-Coded) | After (Metadata-Driven) |
|---------|-------------------|------------------------|
| **Appointment Keywords** | Hard-coded in code | In Database Config |
| **Query Expansions** | 30+ switch cases in code | Dynamic dictionary in config |
| **RAG Format** | Fixed strings in code | Configured headers/footers |
| **Prompt Template** | Fixed structure in code | Configured template string |
| **Agent Identity** | Not included | Configured and injected |
| **Conversation Style** | Not used | Configured and applied |
| **Change Method** | Edit code, recompile, redeploy | Update database |
| **Per-Dataset Config** | Not possible | Full support |
| **Multi-Tenancy** | Not possible | Full support |
| **Non-Dev Maintenance** | Not possible | Full support |
| **Runtime Changes** | Not possible | Full support |
| **A/B Testing** | Difficult | Easy |
| **Lines of Code** | ~250 lines of switches | ~50 lines of generic logic |

---

## Migration from Hard-Coded to Metadata-Driven

### Step 1: Create Configuration for Existing Behavior

Take the hard-coded values and move them to `Dataset.AgentConfiguration`:

```json
{
  "appointmentKeywords": [
    "schedule", "appointment", "booking", "book", "reserve",
    "availability", "available time", "when can", "can i see you",
    "meeting", "consult", "consultation", "visit", "see you",
    "walk-in", "walkthrough", "home visit", "site visit"
  ],
  "queryExpansions": {
    "windows": "replacement windows vinyl wood fiberglass options materials",
    "window types": "vinyl windows wood windows fiberglass windows replacement",
    // ... move all switch cases here
  },
  "ragContextHeaderFormat": "=== RELEVANT KNOWLEDGE BASE CONTEXT ===",
  "ragContextFooterFormat": "=== END CONTEXT ===",
  "includeAgentIdentityContext": true,
  "agentIdentity": "You are a helpful customer service representative."
}
```

### Step 2: Deploy New Code

Deploy the refactored executor with configuration manager.

### Step 3: Test

Verify behavior is identical with configuration-based approach.

### Step 4: Enjoy Benefits

Now you can customize per dataset without code changes!

---

## You've Achieved ??

- ? **Zero Hard-Coding**: All logic in database metadata
- ? **Infinite Customization**: Different rules per dataset
- ? **Easy Maintenance**: Non-developers can manage
- ? **True Multi-Tenancy**: Each tenant, different behavior
- ? **Runtime Flexibility**: Change without redeployment
- ? **Clean Code**: Executor is simple and generic

**From 250+ lines of hard-coded switches to 50 lines of generic, configurable logic!**
