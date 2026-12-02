# Metadata-Driven WebChat - Quick Start

## What You've Done

? Refactored `WebChatAgentExecutor` to be **100% metadata-driven**
? Extended `WebChatAgentConfiguration` with all the logic/rules properties
? Created `WebChatConfigurationManager` to parse and manage configurations
? **ZERO hard-coded logic** in the executor itself

---

## How to Use

### Step 1: Register the Configuration Manager (if not already done)

The manager should already be registered in your DI container. If not, add to your module:

```csharp
public override void PreInitialize()
{
    IocManager.Register<IWebChatConfigurationManager, WebChatConfigurationManager>(DependencyLifeStyle.Transient);
}
```

### Step 2: Create a Dataset with Configuration

Via the admin UI or database, create a Dataset with this in `AgentConfiguration`:

```json
{
  "agentType": "WebChat",
  "maxTokens": 2048,
  "temperature": 0.8,
  "agentIdentity": "You are a helpful customer service representative.",
  "conversationStyle": "Professional",
  "topK": 5,
  "similarityThreshold": 0.5,
  "queryExpansions": {
    "your showroom": "showroom locations store",
    "windows": "replacement windows vinyl wood fiberglass"
  },
  "enableAppointmentScheduling": true,
  "appointmentKeywords": ["schedule", "appointment", "book"],
  "ragContextHeaderFormat": "=== COMPANY KNOWLEDGE BASE ===",
  "ragContextFooterFormat": "=== END KNOWLEDGE BASE ===",
  "includeSourceReferences": true,
  "includeAgentIdentityContext": true,
  "suggestedFollowUpQuestions": [
    "Tell me more about this",
    "What are the next steps?"
  ]
}
```

Also set `SystemPrompt` to define the agent's global behavior:

```
You are a professional and helpful customer service representative for our company.
You help customers with product information, scheduling, and support requests.
```

### Step 3: That's It!

The executor will automatically:
1. Parse your configuration
2. Use your keywords for appointment detection
3. Apply your query expansions
4. Format RAG context with your headers/footers
5. Build prompts with your agent identity
6. Use your conversation style
7. Provide your suggested follow-ups

**No code changes needed!**

---

## Common Customizations

### Change Appointment Keywords
In `Dataset.AgentConfiguration`, modify `appointmentKeywords`:

```json
"appointmentKeywords": [
  "schedule", "appointment", "book", "reserve",
  "consultation", "meeting", "visit", "demo"
]
```

### Add Query Expansions
In `Dataset.AgentConfiguration`, add to `queryExpansions`:

```json
"queryExpansions": {
  "your showroom": "showroom locations store",
  "where are you": "location address contact",
  "what do you sell": "products inventory offerings",
  "pricing": "price cost investment value"
}
```

### Change RAG Context Format
```json
"ragContextHeaderFormat": "?? COMPANY INFORMATION",
"ragContextFooterFormat": "??? END INFORMATION ???"
```

### Change Agent Identity
```json
"agentIdentity": "You are Sandy, a friendly customer service agent for ABC Company. You're knowledgeable, patient, and always ready to help."
```

### Disable Feature
```json
"enableAppointmentScheduling": false,
"includeSourceReferences": false,
"includeAgentIdentityContext": false
```

---

## For Each New Dataset

Simply create a new Dataset with different configuration:

**Dataset 1: Technical Support**
```json
{
  "agentIdentity": "You are a technical support expert...",
  "conversationStyle": "Technical",
  "appointmentKeywords": ["support ticket", "issue", "bug"]
}
```

**Dataset 2: Sales**
```json
{
  "agentIdentity": "You are a friendly sales representative...",
  "conversationStyle": "Friendly",
  "appointmentKeywords": ["demo", "trial", "quote"]
}
```

Each has **completely different behavior** based on configuration!

---

## Architecture

```
Dataset
??? SystemPrompt (Global system instructions)
??? AgentConfiguration (JSON)
    ??? agentIdentity
    ??? appointmentKeywords
    ??? queryExpansions
    ??? ragContextHeaderFormat
    ??? conversationStyle
    ??? ... (all other metadata)
        ?
WebChatConfigurationManager
(Parses JSON ? WebChatAgentConfiguration object)
        ?
WebChatAgentExecutor
(Uses config for ALL behavior)
```

---

## Validation Checklist

Before deploying a new WebChat dataset:

- [ ] `SystemPrompt` is clear and specific about agent role
- [ ] `agentIdentity` reflects the company/brand voice
- [ ] `appointmentKeywords` match your business flow
- [ ] `queryExpansions` cover common user questions
- [ ] `conversationStyle` matches brand tone
- [ ] `topK` and `similarityThreshold` tuned for your knowledge base
- [ ] `ragContextHeaderFormat` and `ragContextFooterFormat` are clear
- [ ] `suggestedFollowUpQuestions` are relevant

---

## No Hard-Coded Logic

These are **gone** from `WebChatAgentExecutor`:
- ? Hard-coded appointment keywords
- ? Hard-coded query expansion mappings
- ? Hard-coded RAG context formatting
- ? Hard-coded conversation rules
- ? Hard-coded personality traits

Everything is in `Dataset.AgentConfiguration` now!

---

## Questions?

**Q: Can I change configuration without redeploying?**
A: Yes! Just update `Dataset.AgentConfiguration` in the database.

**Q: Can different datasets have different behavior?**
A: Yes! Each dataset has its own configuration.

**Q: What if configuration is invalid?**
A: The manager returns sensible defaults gracefully.

**Q: Can I still customize the executor?**
A: Yes, but now you're customizing configuration in the database, not C# code.

**Q: Is it backward compatible?**
A: Yes! Empty/missing configurations use defaults.

---

## That's All!

Your WebChat agent is now **fully metadata-driven**. ??

All configuration lives in the `Dataset` entity, making it:
- ? Non-developers can manage
- ? Easy to customize per customer
- ? No code recompilation needed
- ? Fully multi-tenant capable
