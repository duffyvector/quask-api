# Multi-Path Agent Configuration Guide

## Overview

This guide explains how to implement a multi-path agent configuration system that routes user queries to different conversation flows based on intent detection. The system supports dynamic data collection, persistent storage in chat sessions, and intelligent routing between product inquiries, appointment scheduling, and service information paths.

---

## Architecture Overview

```
User Query
    ?
Intent Detection (Keyword Matching)
    ?
Route Selection (Priority-based)
    ??? Product Inquiry Path
    ??? Appointment Scheduling Path
    ??? Service Information Path
    ??? Default Path
    ?
Knowledge Base Retrieval (if enabled)
    ?
Data Collection Strategy (if required)
    ??? Collect Field 1
    ??? Validate & Store in Session
    ??? Collect Field 2
    ??? Continue until all required fields collected
    ?
AI Response Generation (with augmented prompt)
    ?
Response Storage (in Chat Session as Message)
    ?
Action Execution (email, calendar sync, CRM)
    ?
Follow-up Questions
```

---

## Core Components

### 1. Routing Rules

Routing rules determine which path a conversation should follow based on keyword matching.

**How it works:**

```json
"routingRules": {
  "productInquiry": {
    "enabled": true,
    "priority": 2,
    "keywords": ["product", "window", "door", "price", ...],
    "minKeywordMatches": 1
  }
}
```

**Priority System:**
- Lower numbers = higher priority
- System evaluates keywords in priority order
- First matching path with `minKeywordMatches` satisfied wins
- `priority: 999` = fallback/default path

**Example Flow:**

```
User: "I want to schedule a service appointment for my broken window"

Keywords Found:
- "schedule" ? (appointmentScheduling)
- "appointment" ? (appointmentScheduling)
- "window" ? (productInquiry)
- "broken" ? (serviceInformation)

Priority Matching:
1. ServiceInformation (priority: 1) - Found "broken" ? WIN
2. ProductInquiry (priority: 2)
3. AppointmentScheduling (priority: 3)

? Routes to ServiceInformation path
```

---

## Data Collection Strategy

### Progressive Data Collection

The system collects required fields one at a time in a conversational manner, storing each validated response in the chat session.

**Required Collection Fields Example:**

```json
"requiredCollectionFields": [
  {
    "fieldName": "customerName",
    "displayName": "Full Name",
    "prompt": "What is your full name?",
    "dataType": "string",
    "validation": {
      "required": true,
      "minLength": 2,
      "maxLength": 100,
      "pattern": "^[a-zA-Z\\s'-]+$"
    }
  },
  {
    "fieldName": "customerEmail",
    "displayName": "Email Address",
    "prompt": "What is your email address?",
    "dataType": "email",
    "validation": {
      "required": true,
      "pattern": "^[^@]+@[^@]+\\.[^@]+$"
    }
  }
]
```

### Collection Flow

```
Agent: "To schedule your appointment, I'll need a few details."

User: "Ok, my name is John Smith"
? Validates: matches pattern, length OK
? Stores in ChatSessionAttributes: { customerName: "John Smith" }
? Success! Move to next field

Agent: "Thank you, John! What's your email address?"

User: "my email is john.smith@example.com"
? Validates: valid email format
? Stores in ChatSessionAttributes: { customerEmail: "john.smith@example.com" }
? Success! Move to next field

Agent: "What's your phone number?"

User: "123" 
? Validates: FAILS (minLength: 10)
? Shows error: "Please provide a valid phone number."
? Retry (up to maxRetries: 3)

User: "123-456-7890"
? Validates: matches pattern, length OK
? Stores in ChatSessionAttributes: { customerPhone: "123-456-7890" }
? Success! All required fields collected
```

### ChatSessionAttributes Storage

Collected data is stored in the `ChatSession` entity as dynamic attributes:

```csharp
// ChatSession model has a DynamicProperties dictionary
public class ChatSession : Entity<Guid>
{
    public Guid DatasetId { get; set; }
    
    // Stored as JSON
    public Dictionary<string, object> DynamicAttributes { get; set; }
}

// Data structure after collection:
{
  "DynamicAttributes": {
    "UserProfile": {
      "customerName": "John Smith",
      "customerEmail": "john.smith@example.com",
      "customerPhone": "123-456-7890"
    },
    "ScheduledAppointment": {
      "preferredDate": "2025-02-15",
      "preferredTime": "Morning",
      "appointmentType": "Consultation"
    },
    "ServiceRequest": {
      "issueDescription": "My window won't close properly",
      "productType": "Window"
    },
    "RoutingPath": "appointmentScheduling",
    "LastUpdateTime": "2025-02-01T10:30:00Z"
  }
}
```

---

## Implementation Guide

### Step 1: Load Configuration

```csharp
// In your dataset or agent service
var agentConfig = JsonConvert.DeserializeObject<AgentConfiguration>(
    dataset.AgentConfiguration
);

// Access routing rules
var routingRules = agentConfig.RoutingRules;
var productInquiryRule = routingRules["productInquiry"];
```

### Step 2: Intent Detection & Routing

```csharp
public class IntentDetectionService
{
    public string DetectRoute(string userMessage, AgentConfiguration config)
    {
        var lowerMessage = userMessage.ToLower();
        var matchedRules = new List<(string Route, int Priority, int Matches)>();

        foreach (var rule in config.RoutingRules)
        {
            if (!rule.Value.Enabled) continue;

            var keywordMatches = rule.Value.Keywords
                .Count(keyword => lowerMessage.Contains(keyword.ToLower()));

            if (keywordMatches >= rule.Value.MinKeywordMatches)
            {
                matchedRules.Add((rule.Key, rule.Value.Priority, keywordMatches));
            }
        }

        // Return highest priority match
        if (matchedRules.Count == 0)
            return "defaultPath";

        return matchedRules.OrderBy(x => x.Priority).First().Route;
    }
}
```

### Step 3: Data Collection Logic

```csharp
public class DataCollectionService
{
    public async Task<CollectionResult> CollectRequiredDataAsync(
        ChatSession chatSession,
        RoutingRule route,
        string userInput)
    {
        // Get already collected fields
        var collectedFields = ExtractCollectedFields(chatSession);
        
        // Find next uncollected field
        var nextField = route.RequiredCollectionFields
            .FirstOrDefault(f => !collectedFields.ContainsKey(f.FieldName));

        if (nextField == null)
        {
            // All fields collected
            return new CollectionResult 
            { 
                IsComplete = true, 
                CollectedData = collectedFields 
            };
        }

        // Validate user input
        var validationResult = ValidateField(userInput, nextField);
        
        if (!validationResult.IsValid)
        {
            return new CollectionResult
            {
                IsComplete = false,
                IsValid = false,
                ErrorMessage = validationResult.ErrorMessage,
                NextPrompt = nextField.Prompt // Ask again
            };
        }

        // Store in session
        collectedFields[nextField.FieldName] = userInput;
        await UpdateChatSessionAttributesAsync(chatSession, collectedFields);

        // Check if more fields needed
        var allFieldsCollected = route.RequiredCollectionFields
            .All(f => collectedFields.ContainsKey(f.FieldName));

        return new CollectionResult
        {
            IsComplete = allFieldsCollected,
            IsValid = true,
            CollectedData = collectedFields,
            NextField = allFieldsCollected ? null : GetNextField(route, collectedFields),
            NextPrompt = allFieldsCollected ? null : GetNextField(route, collectedFields)?.Prompt
        };
    }

    private bool ValidateField(string value, CollectionField field)
    {
        // Validate based on dataType and rules
        // (email format, phone format, length, pattern, etc.)
    }

    private async Task UpdateChatSessionAttributesAsync(
        ChatSession session,
        Dictionary<string, object> collectedFields)
    {
        session.DynamicAttributes["UserProfile"] = collectedFields;
        // or specific attribute names based on contextManagement.attributeMapping
        await _chatSessionRepository.UpdateAsync(session);
    }
}
```

### Step 4: Prompt Augmentation

```csharp
public class PromptAugmentationService
{
    public string BuildAugmentedPrompt(
        string originalUserMessage,
        ChatSession chatSession,
        RoutingRule selectedRoute,
        List<KnowledgeChunkDto> retrievedChunks,
        AgentConfiguration config)
    {
        var contextParts = new List<string>();

        // 1. Agent Identity
        if (config.PromptAugmentation.IncludeAgentIdentity)
        {
            contextParts.Add($"Identity: {config.AgentIdentity}");
            contextParts.Add($"System Prompt: {selectedRoute.SystemPrompt}");
        }

        // 2. Conversation Context
        if (config.PromptAugmentation.IncludeConversationContext)
        {
            var recentMessages = chatSession.Messages
                .OrderByDescending(m => m.CreationTime)
                .Take(config.ContextManagement.ConversationMemoryLimit)
                .Reverse();

            contextParts.Add("Recent Conversation:");
            foreach (var msg in recentMessages)
            {
                contextParts.Add($"- {msg.SenderUserName}: {msg.Message}");
            }
        }

        // 3. Collected Data
        if (config.PromptAugmentation.IncludeCollectedData)
        {
            var collectedData = ExtractCollectedFields(chatSession);
            if (collectedData.Any())
            {
                contextParts.Add("Collected Information:");
                foreach (var kvp in collectedData)
                {
                    contextParts.Add($"- {kvp.Key}: {kvp.Value}");
                }
            }
        }

        // 4. Knowledge Base Context
        if (config.PromptAugmentation.IncludeKnowledgebaseContext && retrievedChunks.Any())
        {
            contextParts.Add("Relevant Knowledge Base Information:");
            foreach (var chunk in retrievedChunks)
            {
                contextParts.Add($"- {chunk.ChunkText}");
            }
        }

        // Build final augmented prompt
        var contextString = string.Join("\n\n", contextParts);
        
        return $@"{contextString}

User Message: {originalUserMessage}

Instructions:
{selectedRoute.SystemPrompt}

If data collection is needed, ask for missing fields one at a time.
Be conversational and helpful.";
    }
}
```

### Step 5: Response Handling & Actions

```csharp
public class ResponseHandlingService
{
    public async Task<ResponseHandlingResult> HandleAiResponseAsync(
        string aiResponse,
        ChatSession chatSession,
        RoutingRule selectedRoute,
        ChatMessage message)
    {
        var result = new ResponseHandlingResult
        {
            Response = aiResponse,
            StoredMessageId = message.Id
        };

        // Execute response template actions
        var template = config.ResponseTemplates[selectedRoute.ResponseTemplate];
        
        if (template.SuccessActions != null)
        {
            foreach (var action in template.SuccessActions)
            {
                switch (action.ActionType)
                {
                    case "storeToSession":
                        await StoreToSessionAsync(chatSession, action);
                        break;

                    case "createAppointment":
                        await CreateCalendarAppointmentAsync(chatSession, action);
                        result.AppointmentCreated = true;
                        break;

                    case "sendEmail":
                        await SendConfirmationEmailAsync(chatSession, action);
                        result.EmailSent = true;
                        break;

                    case "createLeadInCRM":
                        await CreateCrmLeadAsync(chatSession, action);
                        result.CrmLeadCreated = true;
                        break;
                }
            }
        }

        // Add follow-up questions
        if (template.IncludeFollowUpQuestions)
        {
            result.FollowUpQuestions = selectedRoute.FollowUpQuestions;
        }

        return result;
    }

    private async Task CreateCalendarAppointmentAsync(
        ChatSession session,
        ResponseAction action)
    {
        var collectedData = ExtractCollectedFields(session);
        
        var appointment = new AppointmentDto
        {
            Title = $"Consultation - {collectedData["customerName"]}",
            Description = collectedData["issueDescription"]?.ToString() ?? "Customer consultation",
            StartTime = ParseDate(collectedData["preferredDate"]),
            AttendeeEmail = collectedData["customerEmail"]?.ToString(),
            // ... map other fields
        };

        await _calendarService.CreateAppointmentAsync(appointment);
        
        // Send confirmation email
        await _emailService.SendAppointmentConfirmationAsync(
            collectedData["customerEmail"]?.ToString(),
            appointment
        );
    }
}
```

---

## Data Flow Diagram

```
???????????????????????????????????????????????????????????????
?                    User Sends Message                        ?
???????????????????????????????????????????????????????????????
                       ?
???????????????????????????????????????????????????????????????
?              Intent Detection Service                        ?
?  - Analyze keywords in message                              ?
?  - Match against routing rules                              ?
?  - Determine primary intent path                            ?
???????????????????????????????????????????????????????????????
                       ?
???????????????????????????????????????????????????????????????
?           Data Collection Service (if needed)               ?
?  - Check required fields for selected path                  ?
?  - If fields missing:                                       ?
?    • Ask for next field                                     ?
?    • Validate user input                                    ?
?    • Store in ChatSessionAttributes                         ?
?    • Continue until complete                                ?
???????????????????????????????????????????????????????????????
                       ? (if all data collected or not needed)
???????????????????????????????????????????????????????????????
?         Knowledge Base Retrieval Service                    ?
?  - Query knowledge base with user message                   ?
?  - Filter by dataset and tags in routing rule               ?
?  - Retrieve top K similar chunks                            ?
???????????????????????????????????????????????????????????????
                       ?
???????????????????????????????????????????????????????????????
?      Prompt Augmentation Service                            ?
?  - Combine agent identity                                   ?
?  - Add conversation history                                 ?
?  - Include collected data                                   ?
?  - Add knowledge base context                               ?
?  - Build complete augmented prompt                          ?
???????????????????????????????????????????????????????????????
                       ?
???????????????????????????????????????????????????????????????
?              AI Service (Claude/GPT)                        ?
?  - Generate response using augmented prompt                 ?
?  - Return natural language response                         ?
???????????????????????????????????????????????????????????????
                       ?
???????????????????????????????????????????????????????????????
?        Response Handling Service                            ?
?  - Store message in chat session                            ?
?  - Execute template actions:                                ?
?    • Calendar sync (if appointment)                         ?
?    • Email notifications                                    ?
?    • CRM integration                                        ?
?  - Add follow-up questions                                  ?
???????????????????????????????????????????????????????????????
                       ?
???????????????????????????????????????????????????????????????
?            Return Response to User                          ?
?  - Display AI response                                      ?
?  - Show follow-up question options                          ?
?  - Store in session for context                             ?
???????????????????????????????????????????????????????????????
```

---

## Four-Path Routing Examples

### Path 1: Product Inquiry

**User:** "What types of windows do you offer?"

```
1. Intent Detection: Matches "product" keyword ? productInquiry path
2. Data Collection: No required fields for product inquiry
3. Knowledge Base: Retrieves chunks tagged with "products"
4. Prompt Augmentation:
   System: "You are a product specialist..."
   Context: Recent conversation history
   KB Info: Product specifications from knowledge base
5. AI Response: Detailed product information
6. Actions: Store message in session
7. Follow-up: "Would you like a quote?"
```

### Path 2: Appointment Scheduling

**User:** "I want to book an appointment for next week."

```
1. Intent Detection: Matches "appointment", "book" ? appointmentScheduling
2. Data Collection: Required fields missing
   a. Agent: "What is your full name?"
      User: "John Smith"
      ? Validate & store in ChatSessionAttributes
   
   b. Agent: "What's your email?"
      User: "john@example.com"
      ? Validate & store
   
   c. Agent: "Phone number?"
      User: "555-1234"
      ? Validation fails (too short)
      ? Show error & retry
   
   d. User: "555-123-4567"
      ? Validate & store
   
   e. Agent: "What date works?"
      User: "Next Tuesday"
      ? Parse date & store
   
   f. Agent: "Morning, afternoon, or evening?"
      User: "Morning"
      ? Store
   
   g. All data collected ? Proceed

3. Prompt Augmentation:
   System: "You are an appointment specialist..."
   Collected Data: name, email, phone, date, time
   
4. AI Response: "Perfect! I've scheduled your appointment..."

5. Actions:
   - Store collected data in ChatSessionAttributes
   - Create calendar appointment
   - Send confirmation email
   - Sync to CRM
   
6. Follow-up: "Is there anything specific you'd like to discuss?"
```

### Path 3: Service Information

**User:** "My window is broken and needs repair."

```
1. Intent Detection: Matches "broken", "repair", "help" ? serviceInformation
2. Data Collection:
   a. Agent: "Can you describe the issue?"
      User: "The glass pane is cracked"
      ? Store issue description
   
   b. Agent: "Is this for a window or door?"
      User: "Window"
      ? Store product type

3. Knowledge Base: Retrieves troubleshooting guides for window issues

4. Prompt Augmentation:
   System: "You are a service specialist. Help with repairs..."
   Collected: Issue description, product type
   KB: Window repair guides
   
5. AI Response: Step-by-step repair guide or escalation notice

6. Actions:
   - If simple: Provide solution
   - If complex: Escalate to ServiceTeam
   - Store service request in session
   
7. Follow-up: "Would you like to schedule a technician visit?"
```

### Path 4: Default Path

**User:** "What's the weather like today?"

```
1. Intent Detection: No matching keywords ? default path

2. AI Response: "I'm here to help with products, services, and appointments.
                 Can I help you with any of those?"

3. Follow-up: "Would you like to know about our products or services?"
```

---

## Code Integration Points

### WebChatAgentExecutorV2.cs

```csharp
public class WebChatAgentExecutorV2
{
    private readonly IntentDetectionService _intentDetectionService;
    private readonly DataCollectionService _dataCollectionService;
    private readonly PromptAugmentationService _promptAugmentationService;
    private readonly ResponseHandlingService _responseHandlingService;

    public async Task<AgentResponseDto> ExecuteAsync(
        Dataset dataset,
        ChatSession chatSession,
        string userMessage)
    {
        var config = JsonConvert.DeserializeObject<AgentConfiguration>(
            dataset.AgentConfiguration
        );

        // Step 1: Detect intent and select route
        var selectedRouteName = _intentDetectionService.DetectRoute(userMessage, config);
        var selectedRoute = config.RoutingRules[selectedRouteName];

        // Step 2: Collect required data
        var collectionResult = await _dataCollectionService.CollectRequiredDataAsync(
            chatSession,
            selectedRoute,
            userMessage
        );

        if (!collectionResult.IsComplete)
        {
            // Still collecting data
            return new WebChatAgentResponseDto
            {
                Success = true,
                MessageText = collectionResult.NextPrompt,
                CollectionInProgress = true,
                RequiredField = collectionResult.NextField?.FieldName
            };
        }

        // Step 3: Retrieve knowledge base context
        var knowledgeChunks = new List<KnowledgeChunkDto>();
        if (selectedRoute.KnowledgebaseFilters?.DatasetName != null)
        {
            knowledgeChunks = await _knowledgeChunkService.FindRelevantChunksAsync(
                userMessage,
                selectedRoute.KnowledgebaseFilters
            );
        }

        // Step 4: Build augmented prompt
        var augmentedPrompt = _promptAugmentationService.BuildAugmentedPrompt(
            userMessage,
            chatSession,
            selectedRoute,
            knowledgeChunks,
            config
        );

        // Step 5: Call AI service
        var aiResponse = await CallClaudeAsync(augmentedPrompt, config);

        // Step 6: Handle response and execute actions
        var handlingResult = await _responseHandlingService.HandleAiResponseAsync(
            aiResponse,
            chatSession,
            selectedRoute,
            message: null // ChatMessage
        );

        return new WebChatAgentResponseDto
        {
            Success = true,
            MessageText = aiResponse,
            FollowUpQuestions = handlingResult.FollowUpQuestions,
            AppointmentCreated = handlingResult.AppointmentCreated,
            EmailSent = handlingResult.EmailSent
        };
    }
}
```

---

## Database Schema Changes

### ChatSession Extended

```csharp
public class ChatSession : Entity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }
    public Guid DatasetId { get; set; }
    public long UserId { get; set; }
    
    // NEW: Store dynamic collected data
    public Dictionary<string, object> DynamicAttributes { get; set; }
    
    // Existing fields...
    public ICollection<ChatMessage> Messages { get; set; }
}

// Example stored data:
DynamicAttributes = new Dictionary<string, object>
{
    ["UserProfile"] = new
    {
        customerName = "John Smith",
        customerEmail = "john@example.com",
        customerPhone = "555-123-4567"
    },
    ["ScheduledAppointment"] = new
    {
        preferredDate = "2025-02-15",
        preferredTime = "Morning",
        appointmentType = "Consultation"
    },
    ["ServiceRequest"] = new
    {
        issueDescription = "Glass pane is cracked",
        productType = "Window"
    },
    ["RoutingPath"] = "appointmentScheduling",
    ["LastUpdateTime"] = DateTime.UtcNow
};
```

---

## Testing the Configuration

### Test Scenario 1: Product Inquiry

```csharp
[TestMethod]
public async Task ProductInquiry_ShouldRouteCorrectly()
{
    var userMessage = "How much do your windows cost?";
    var config = LoadConfigFromFile("agent-configuration-multi-path.json");
    
    var route = _intentDetectionService.DetectRoute(userMessage, config);
    
    Assert.AreEqual("productInquiry", route);
}
```

### Test Scenario 2: Appointment Scheduling

```csharp
[TestMethod]
public async Task AppointmentScheduling_ShouldCollectAllFields()
{
    var chatSession = new ChatSession();
    var route = config.RoutingRules["appointmentScheduling"];
    
    // Simulate collecting each field
    var result1 = await _dataCollectionService.CollectRequiredDataAsync(
        chatSession, route, "John Smith"
    );
    Assert.IsFalse(result1.IsComplete);
    
    var result2 = await _dataCollectionService.CollectRequiredDataAsync(
        chatSession, route, "john@example.com"
    );
    Assert.IsFalse(result2.IsComplete);
    
    // Continue until all collected...
    Assert.IsTrue(finalResult.IsComplete);
}
```

---

## Summary

This multi-path agent configuration system provides:

1. **Intent Detection**: Automatically routes queries based on keywords
2. **Progressive Data Collection**: Asks for required information conversationally
3. **Session Storage**: Persists collected data in ChatSessionAttributes
4. **Context Augmentation**: Enriches AI prompts with relevant context
5. **Action Execution**: Handles calendar, email, and CRM integrations
6. **Follow-up Guidance**: Suggests next steps based on path

The configuration is entirely JSON-driven, making it easy to modify routing rules, add new paths, or adjust data collection fields without code changes.
