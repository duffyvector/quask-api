# Chat API & Session Management Guide

## ?? Chat Session Architecture

Your system has two main layers for chat:

### Layer 1: REST API (ChatSessionsAppService & ChatMessagesAppService)
- Create and manage chat sessions
- Store and retrieve chat messages
- Fully persisted in database

### Layer 2: Real-time SignalR (ChatHub)
- Real-time bidirectional communication
- Live updates to connected clients
- Built on top of persistent storage

---

## ?? API Endpoints Overview

### Session Management
| Endpoint | Method | Purpose | Authorization |
|----------|--------|---------|-----------------|
| `/api/services/app/chatSessions` | POST | Create new chat session | Pages_ChatSessions_Create |
| `/api/services/app/chatSessions/{id}` | GET | Get session details | Pages_ChatSessions |
| `/api/services/app/chatSessions` | GET | List all sessions | Pages_ChatSessions |
| `/api/services/app/chatSessions/{id}` | PUT | Update session | Pages_ChatSessions_Edit |

### Message Management
| Endpoint | Method | Purpose | Authorization |
|----------|--------|---------|-----------------|
| `/api/services/app/chatMessages` | POST | Send/save message | Pages_ChatMessages_Create |
| `/api/services/app/chatMessages` | GET | Get conversation history | Pages_ChatMessages |
| `/api/services/app/chatMessages/{id}` | GET | Get specific message | Pages_ChatMessages |

### Knowledge Search
| Endpoint | Method | Purpose | Authorization |
|----------|--------|---------|-----------------|
| `/api/knowledgeChunks/FindSimilarChunks` | POST | Vector search | Pages_KnowledgeChunks |

---

## ?? Step-by-Step: Starting a Chat Session

### Step 1: Create a Chat Session

**Request:**
```http
POST /api/services/app/chatSessions
Content-Type: application/json
Authorization: Bearer {token}

{
  "name": "Support Chat - Product X",
  "datasetId": "12345678-1234-1234-1234-123456789012",
  "chatIntentType": "Support",
  "pageURL": "https://yourapp.com/products/x",
  "email": "user@example.com",
  "phone": "+1-555-0123",
  "postalCode": "12345",
  "county": "Example County",
  "state": "CA",
  "tcpa": true,
  "conversationState": 0,  // 0 = Active/Open
  "userAgent": "Mozilla/5.0..."
}
```

**Response:**
```json
{
  "chatSession": {
    "id": "87654321-4321-4321-4321-876543210987",
    "name": "Support Chat - Product X",
    "datasetId": "12345678-1234-1234-1234-123456789012",
    "chatIntentType": "Support",
    "conversationState": 0,
    "lastActivityAt": "2024-05-15T10:30:00Z",
    "creationTime": "2024-05-15T10:30:00Z"
  },
  "datasetName": "Support Knowledge Base"
}
```

**Key Fields:**
- `id` - Use this to send messages in this session
- `datasetId` - Links to the knowledge base (for vector search)
- `conversationState` - 0=Active, 1=Closed, 2=Resolved

---

### Step 2: Send a Message & Get AI Response

**Request:**
```http
POST /api/services/app/chatMessages
Content-Type: application/json
Authorization: Bearer {token}

{
  "content": "How do I reset my password?",
  "messageRole": "user",
  "chatSessionId": "87654321-4321-4321-4321-876543210987",
  "datasetId": "12345678-1234-1234-1234-123456789012",
  "stateAtSend": 0
}
```

**Response:**
```json
{
  "id": "message-guid-123",
  "content": "How do I reset my password?",
  "messageRole": "user",
  "chatSessionId": "87654321-4321-4321-4321-876543210987",
  "datasetId": "12345678-1234-1234-1234-123456789012",
  "stateAtSend": 0,
  "creationTime": "2024-05-15T10:31:00Z"
}
```

---

### Step 3: Retrieve Session History

**Request:**
```http
GET /api/services/app/chatMessages?ChatSessionIdFilter=87654321-4321-4321-4321-876543210987&maxResultCount=50
Authorization: Bearer {token}
```

**Response:**
```json
{
  "totalCount": 12,
  "items": [
    {
      "chatMessage": {
        "id": "msg-1",
        "content": "How do I reset my password?",
        "messageRole": "user",
        "chatSessionId": "87654321-4321-4321-4321-876543210987",
        "stateAtSend": 0
      },
      "chatSessionName": "Support Chat - Product X",
      "datasetName": "Support Knowledge Base"
    },
    {
      "chatMessage": {
        "id": "msg-2",
        "content": "To reset your password: 1) Click 'Forgot Password'...",
        "messageRole": "assistant",
        "chatSessionId": "87654321-4321-4321-4321-876543210987",
        "stateAtSend": 0
      },
      "chatSessionName": "Support Chat - Product X",
      "datasetName": "Support Knowledge Base"
    }
    // ... more messages
  ]
}
```

---

## ?? Complete Chat Flow with RAG (Recommended Architecture)

```
???????????????????????????????????????????????????????????????????
?                     FRONTEND/AGENT                              ?
???????????????????????????????????????????????????????????????????
?  User sends message: "How do I reset my password?"             ?
???????????????????????????????????????????????????????????????????
                      ?
                      ?
        ???????????????????????????????
        ? 1. Create/Get Chat Session  ?
        ? POST /api/services/app/     ?
        ?       chatSessions          ?
        ???????????????????????????????
                          ?
                          ? (SessionId)
        ???????????????????????????????
        ? 2. Vector Search            ?
        ? POST /api/knowledgeChunks/  ?
        ?       FindSimilarChunks     ?
        ?                             ?
        ? searchText: User's message  ?
        ? datasetId: Session.DatasetId?
        ???????????????????????????????
                          ?
                          ? (Relevant chunks)
        ???????????????????????????????
        ? 3. Build RAG Context        ?
        ? Combine user message +      ?
        ? similar chunks from KB      ?
        ???????????????????????????????
                          ?
                          ? (Augmented prompt)
        ???????????????????????????????
        ? 4. Call AI Agent            ?
        ? POST /api/datasets/         ?
        ?       execute-agent         ?
        ?                             ?
        ? OR Claude API directly      ?
        ? with RAG context            ?
        ???????????????????????????????
                          ?
                          ? (AI response)
        ???????????????????????????????
        ? 5. Save Messages            ?
        ? POST /api/services/app/     ?
        ?       chatMessages          ?
        ?                             ?
        ? Save both user message      ?
        ? and AI response             ?
        ???????????????????????????????
                          ?
                          ?
        ???????????????????????????????
        ? 6. Return to Frontend       ?
        ? Display message in chat UI  ?
        ???????????????????????????????
```

---

## ?? Session History: YES, It's Remembered!

### ? Automatic Session History

All messages are persisted in the `ChatMessages` table:

```csharp
[Table("ChatMessages")]
public class ChatMessage : CreationAuditedEntity<Guid>, IMayHaveTenant
{
    public virtual ChatConversationState StateAtSend { get; set; }
    public virtual string Content { get; set; }
    public virtual string MessageRole { get; set; }  // "user", "assistant"
    public virtual Guid? ChatSessionId { get; set; } // Links to session
    public virtual Guid? DatasetId { get; set; }
    public CreationTime { get; set; }  // Auto-tracked
}
```

### How to Retrieve Full Conversation History

```csharp
// Get all messages in a session
GET /api/services/app/chatMessages?ChatSessionIdFilter={sessionId}
```

**Query Parameters for Filtering:**
```json
{
  "skipCount": 0,
  "maxResultCount": 50,
  "chatSessionIdFilter": "87654321-4321-4321-4321-876543210987",
  "sorting": "creationTime asc"
}
```

---

## ?? Frontend Implementation Example

### Using Razor Pages

```csharp
// Pages/Chat/Index.cshtml.cs
public class ChatModel : PageModel
{
    private readonly IChatSessionsAppService _chatSessionsAppService;
    private readonly IChatMessagesAppService _chatMessagesAppService;
    private readonly IKnowledgeChunksAppService _knowledgeChunksAppService;
    private readonly IDatasetsAppService _datasetsAppService;

    public Guid ChatSessionId { get; set; }
    public List<ChatMessageDto> Messages { get; set; } = new();

    public async Task OnGetAsync(Guid? sessionId)
    {
        if (sessionId.HasValue)
        {
            // Load existing session
            ChatSessionId = sessionId.Value;
            await LoadConversationHistory();
        }
    }

    public async Task<IActionResult> OnPostStartSessionAsync(CreateOrEditChatSessionDto input)
    {
        // Step 1: Create new chat session
        var result = await _chatSessionsAppService.CreateOrEdit(input);
        
        // Step 2: Get the session ID from result
        // Redirect to chat page with session ID
        return RedirectToPage("/Chat/Index", new { sessionId = result.ChatSession.Id });
    }

    public async Task<IActionResult> OnPostSendMessageAsync(
        string message, 
        Guid sessionId, 
        Guid datasetId)
    {
        try
        {
            // Step 1: Vector search for relevant chunks
            var similarChunks = await _knowledgeChunksAppService.FindSimilarChunksAsync(
                new FindSimilarChunksInput
                {
                    SearchText = message,
                    DatasetId = datasetId,
                    TopK = 5,
                    SimilarityThreshold = 0.6f
                }
            );

            // Step 2: Build context from chunks
            var context = string.Join("\n\n", 
                similarChunks.Select(c => c.ChunkText)
            );

            // Step 3: Call AI with context (implement your RAG agent here)
            var aiResponse = await GetAIResponseWithContext(message, context, datasetId);

            // Step 4: Save user message
            await _chatMessagesAppService.CreateOrEdit(
                new CreateOrEditChatMessageDto
                {
                    Content = message,
                    MessageRole = "user",
                    ChatSessionId = sessionId,
                    DatasetId = datasetId,
                    StateAtSend = ChatConversationState.Active
                }
            );

            // Step 5: Save AI response
            await _chatMessagesAppService.CreateOrEdit(
                new CreateOrEditChatMessageDto
                {
                    Content = aiResponse,
                    MessageRole = "assistant",
                    ChatSessionId = sessionId,
                    DatasetId = datasetId,
                    StateAtSend = ChatConversationState.Active
                }
            );

            // Step 6: Reload conversation history
            await LoadConversationHistory();

            return Page();
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }
    }

    private async Task LoadConversationHistory()
    {
        var input = new GetAllChatMessagesInput
        {
            ChatSessionIdFilter = ChatSessionId,
            SkipCount = 0,
            MaxResultCount = 100,
            Sorting = "creationTime asc"
        };

        var result = await _chatMessagesAppService.GetAll(input);
        Messages = result.Items
            .Select(m => m.ChatMessage)
            .ToList();
    }

    private async Task<string> GetAIResponseWithContext(
        string userMessage, 
        string context, 
        Guid datasetId)
    {
        // Get dataset for system prompt
        var dataset = await _datasetsAppService.GetDatasetForView(
            new EntityDto<Guid> { Id = datasetId }
        );

        // Build augmented prompt
        var augmentedPrompt = $@"{dataset.Dataset.SystemPrompt}

RELEVANT CONTEXT FROM KNOWLEDGE BASE:
{context}

USER QUESTION:
{userMessage}

Please provide a helpful answer based on the context above.";

        // Call your AI agent (Claude, etc.)
        var response = await _datasetsAppService.ExecuteAgentAsync(
            datasetId, 
            augmentedPrompt
        );

        return response.MessageText;
    }
}
```

### Razor Page UI

```html
<!-- Pages/Chat/Index.cshtml -->
@page "/chat/{sessionId?}"
@model ChatModel

<div class="chat-container">
    <div class="chat-history">
        @foreach (var message in Model.Messages)
        {
            <div class="message @(message.MessageRole == "user" ? "user-message" : "assistant-message")">
                <div class="message-role">
                    @(message.MessageRole == "user" ? "You" : "Assistant")
                </div>
                <div class="message-content">
                    @message.Content
                </div>
                <div class="message-time">
                    @message.CreationTime?.ToString("g")
                </div>
            </div>
        }
    </div>

    <div class="chat-input-area">
        <form method="post" asp-page-handler="SendMessage">
            <textarea 
                name="message" 
                placeholder="Type your question..." 
                required></textarea>
            <input type="hidden" name="sessionId" value="@Model.ChatSessionId" />
            <button type="submit">Send</button>
        </form>
    </div>
</div>
```

---

## ?? Real-time Chat with SignalR (Advanced)

For real-time chat without page refreshes:

```csharp
// Client-side (JavaScript)
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/signalr-chathub")
    .withAutomaticReconnect()
    .build();

connection.on("SendMessage", (userIdentifier, message) => {
    // Handle incoming message in real-time
    displayMessage(message);
});

async function sendMessage(message) {
    try {
        await connection.invoke("SendMessage", {
            tenantId: tenantId,
            userId: userId,
            message: message
        });
    } catch (err) {
        console.error(err);
    }
}

connection.start().catch(err => console.error(err));
```

---

## ?? Data Model Relationships

```
ChatSession (1) ???????? (Many) ChatMessage
     ?
     ?? Name
     ?? DatasetId ???????????? Dataset
     ?? ConversationState
     ?? LastActivityAt
     ?? EndedAt

ChatMessage
     ?? Content
     ?? MessageRole ("user" or "assistant")
     ?? ChatSessionId (FK to ChatSession)
     ?? DatasetId (FK to Dataset)
     ?? StateAtSend
```

---

## ? Session History: Confirmation

### YES - Full History is Kept

1. **Every message saved** - Both user and AI responses
2. **Queryable by session** - Filter by `ChatSessionIdFilter`
3. **Timestamped** - `CreationTime` auto-set
4. **Persisted indefinitely** - Until explicitly deleted
5. **Multi-tenant aware** - Segregated by TenantId

### Query Session History

```csharp
// Get last 50 messages from a session
GET /api/services/app/chatMessages?ChatSessionIdFilter={sessionId}&maxResultCount=50&sorting=creationTime+asc
```

---

## ?? Recommended Frontend Architecture

```
????????????????????????????????????
?    Razor Pages UI                ?
?  - Chat display                  ?
?  - Message input                 ?
?  - Session list                  ?
????????????????????????????????????
           ?
           ?
????????????????????????????????????
?  Application Services            ?
?  - ChatSessionsAppService        ?
?  - ChatMessagesAppService        ?
?  - KnowledgeChunksAppService     ?
?  - DatasetsAppService (RAG)      ?
????????????????????????????????????
           ?
           ?
????????????????????????????????????
?  Database                        ?
?  - ChatSessions                  ?
?  - ChatMessages (History)        ?
?  - KnowledgeChunks (RAG Context) ?
?  - Datasets                      ?
????????????????????????????????????
```

---

## ?? Summary

### To Start a Chat Session:

1. **Create Session:**
   ```
   POST /api/services/app/chatSessions
   ```

2. **Send Message:**
   ```
   POST /api/services/app/chatMessages
   ```

3. **Get History:**
   ```
   GET /api/services/app/chatMessages?ChatSessionIdFilter={sessionId}
   ```

### Session History:
? **YES** - All messages are automatically saved and retrievable by session ID

### Recommended Flow:
1. Create session with dataset context
2. User sends message
3. Vector search for relevant knowledge
4. Pass to RAG agent with context
5. Save both user and AI messages
6. Display in UI
7. Retrieve full history anytime

All history persists in the database and is fully queryable! ??
