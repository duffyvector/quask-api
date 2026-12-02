# Complete RAG Chat Integration Guide

## ?? Architecture: Vector Search + Chat + RAG

Your system has everything needed for intelligent chat with RAG:

```
???????????????????????????????????????????????????????????????????
?                      FRONTEND (Razor Pages)                     ?
?                      - Chat UI                                  ?
?                      - Session list                             ?
?                      - Message display                          ?
???????????????????????????????????????????????????????????????????
                       ?
          ???????????????????????????
          ?            ?            ?
          ?            ?            ?
    ??????????????? ???????????????? ???????????????????
    ?   Sessions  ? ?   Messages   ? ? Vector Search   ?
    ?   API       ? ?   API        ? ? API             ?
    ??????????????? ???????????????? ???????????????????
           ?               ?                  ?
           ????????????????????????????????????
                           ?
                    ???????????????????
                    ? RAG Agent       ?
                    ? - Build context ?
                    ? - Call Claude   ?
                    ? - Save response ?
                    ???????????????????
```

---

## ?? The Complete Flow

### 1?? User Starts Chat

**Frontend:**
```javascript
// Create new chat session
const session = await api.post('/api/services/app/chatSessions', {
    name: 'Support Chat',
    datasetId: 'kb-dataset-id',
    email: 'user@example.com'
});

const sessionId = session.chatSession.id;
```

**Backend:** `ChatSessionsAppService.CreateOrEdit()`
- Creates ChatSession entity
- Links to Dataset (knowledge base)
- Stores user info (email, phone, etc.)

---

### 2?? User Sends Message

**Frontend:**
```javascript
const userMessage = "How do I reset my password?";

// Vector search for relevant knowledge
const relevantChunks = await api.post('/api/knowledgeChunks/FindSimilarChunks', {
    searchText: userMessage,
    datasetId: sessionDatasetId,
    topK: 5,
    similarityThreshold: 0.6
});
```

**Backend:** `KnowledgeChunksAppService.FindSimilarChunksAsync()`
- Generates embedding from user message (OpenAI)
- Finds similar chunks using cosine similarity
- Returns ranked results

**What You Get:**
```json
[
  {
    "id": 1,
    "chunkText": "To reset your password: 1) Click 'Forgot Password' button...",
    "tokenCount": 150,
    "sourceType": 1
  },
  {
    "id": 3,
    "chunkText": "Password reset takes 24 hours to process...",
    "tokenCount": 45,
    "sourceType": 1
  }
]
```

---

### 3?? Build RAG Context

**Frontend:**
```javascript
// Combine user question + knowledge chunks
const context = relevantChunks
    .map((chunk, idx) => `[${idx+1}] ${chunk.chunkText}`)
    .join('\n\n');

const ragPrompt = `Knowledge Base Context:
${context}

User Question: ${userMessage}

Please answer based on the context above.`;
```

---

### 4?? Get AI Response

**Two Options:**

**Option A: Direct Claude API**
```javascript
// Call Claude directly with context
const aiResponse = await callClaude({
    systemPrompt: dataset.systemPrompt,
    userPrompt: ragPrompt  // Includes context
});
```

**Option B: Using Dataset Agent**
```javascript
// Use your configured AI agent
const response = await api.post('/api/datasets/execute-agent', {
    datasetId: sessionDatasetId,
    prompt: ragPrompt
});

const aiResponse = response.messageText;
```

---

### 5?? Save Both Messages

**Frontend:**
```javascript
// Save user message
await api.post('/api/services/app/chatMessages', {
    content: userMessage,
    messageRole: 'user',
    chatSessionId: sessionId,
    datasetId: sessionDatasetId,
    stateAtSend: 0
});

// Save AI response
await api.post('/api/services/app/chatMessages', {
    content: aiResponse,
    messageRole: 'assistant',
    chatSessionId: sessionId,
    datasetId: sessionDatasetId,
    stateAtSend: 0
});
```

**Backend:** `ChatMessagesAppService.CreateOrEdit()`
- Stores message in ChatMessages table
- Links to ChatSession (for history)
- Auto-timestamps with CreationTime

---

### 6?? Load Full History

**Frontend:**
```javascript
// Get all messages in session
const history = await api.get(
    `/api/services/app/chatMessages?ChatSessionIdFilter=${sessionId}&maxResultCount=100`
);

// Display in order
history.items.forEach(item => {
    displayMessage(
        item.chatMessage.messageRole,
        item.chatMessage.content,
        item.chatMessage.creationTime
    );
});
```

**Response:**
```json
{
  "totalCount": 8,
  "items": [
    {
      "chatMessage": {
        "id": "msg-1",
        "content": "How do I reset my password?",
        "messageRole": "user",
        "creationTime": "2024-05-15T10:31:00Z"
      }
    },
    {
      "chatMessage": {
        "id": "msg-2", 
        "content": "To reset your password: [1] Click 'Forgot Password'...",
        "messageRole": "assistant",
        "creationTime": "2024-05-15T10:31:15Z"
      }
    },
    // ... more messages
  ]
}
```

---

## ?? Implementation: Complete Example

### Razor Pages Backend

```csharp
// Pages/Chat/Chat.cshtml.cs
[AbpAuthorize(AppPermissions.Pages_ChatSessions)]
public class ChatModel : PageModel
{
    private readonly IChatSessionsAppService _chatSessions;
    private readonly IChatMessagesAppService _chatMessages;
    private readonly IKnowledgeChunksAppService _knowledgeChunks;
    private readonly IDatasetsAppService _datasets;
    private readonly IEmbeddingService _embeddings;

    public Guid SessionId { get; set; }
    public List<ChatMessageDto> ConversationHistory { get; set; }

    public async Task OnGetAsync(Guid? sessionId)
    {
        if (sessionId.HasValue)
        {
            SessionId = sessionId.Value;
            await LoadConversationHistory();
        }
    }

    public async Task<IActionResult> OnPostStartAsync(Guid datasetId)
    {
        try
        {
            // Create new session
            var session = new CreateOrEditChatSessionDto
            {
                DatasetId = datasetId,
                Name = "Support Chat",
                ChatIntentType = "Support",
                ConversationState = ChatConversationState.Active
            };

            await _chatSessions.CreateOrEdit(session);
            
            // Get the created session
            var sessions = await _chatSessions.GetAll(
                new GetAllChatSessionsInput { MaxResultCount = 1, Sorting = "id desc" }
            );

            SessionId = sessions.Items.First().ChatSession.Id;
            
            return RedirectToPage(new { sessionId = SessionId });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", ex.Message);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostSendAsync(
        string userMessage,
        Guid datasetId)
    {
        try
        {
            // Step 1: Vector search
            var similarChunks = await _knowledgeChunks.FindSimilarChunksAsync(
                new FindSimilarChunksInput
                {
                    SearchText = userMessage,
                    DatasetId = datasetId,
                    TopK = 5,
                    SimilarityThreshold = 0.6f
                }
            );

            // Step 2: Build context
            var context = string.Join("\n\n",
                similarChunks.Select((c, i) => $"[{i+1}] {c.ChunkText}")
            );

            // Step 3: Get dataset for system prompt
            var dataset = await _datasets.GetDatasetForView(
                new EntityDto<Guid> { Id = datasetId }
            );

            // Step 4: Build RAG prompt
            var ragPrompt = $@"{dataset.Dataset.SystemPrompt}

RELEVANT KNOWLEDGE BASE CONTEXT:
{context}

USER QUESTION:
{userMessage}

Please provide a helpful answer based on the context above.";

            // Step 5: Get AI response
            var agentResponse = await _datasets.ExecuteAgentAsync(
                datasetId,
                ragPrompt
            );

            var aiResponse = agentResponse.MessageText;

            // Step 6: Save user message
            await _chatMessages.CreateOrEdit(
                new CreateOrEditChatMessageDto
                {
                    Content = userMessage,
                    MessageRole = "user",
                    ChatSessionId = SessionId,
                    DatasetId = datasetId,
                    StateAtSend = ChatConversationState.Active
                }
            );

            // Step 7: Save AI response
            await _chatMessages.CreateOrEdit(
                new CreateOrEditChatMessageDto
                {
                    Content = aiResponse,
                    MessageRole = "assistant",
                    ChatSessionId = SessionId,
                    DatasetId = datasetId,
                    StateAtSend = ChatConversationState.Active
                }
            );

            // Step 8: Reload history
            await LoadConversationHistory();

            return Page();
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", ex.Message);
            return Page();
        }
    }

    private async Task LoadConversationHistory()
    {
        var result = await _chatMessages.GetAll(
            new GetAllChatMessagesInput
            {
                ChatSessionIdFilter = SessionId,
                SkipCount = 0,
                MaxResultCount = 100,
                Sorting = "creationTime asc"
            }
        );

        ConversationHistory = result.Items
            .Select(i => i.ChatMessage)
            .ToList();
    }
}
```

### Razor Page UI

```html
<!-- Pages/Chat/Chat.cshtml -->
@page "/chat/{sessionId?}"
@model ChatModel
@{
    ViewData["Title"] = "Chat with AI";
}

<div class="chat-container">
    <div class="chat-header">
        <h1>Support Chat</h1>
        <p>Ask questions about our products and services</p>
    </div>

    @if (!Model.SessionId.Equals(default(Guid)))
    {
        <div class="chat-messages">
            @foreach (var message in Model.ConversationHistory)
            {
                <div class="message-group @(message.MessageRole)">
                    <div class="message-avatar">
                        @if (message.MessageRole == "user")
                        {
                            <span class="badge badge-primary">You</span>
                        }
                        else
                        {
                            <span class="badge badge-info">AI</span>
                        }
                    </div>
                    <div class="message-content">
                        <div class="message-text">
                            @Html.Raw(message.Content)
                        </div>
                        <div class="message-time">
                            @message.CreationTime?.ToString("g")
                        </div>
                    </div>
                </div>
            }
        </div>

        <form method="post" asp-page-handler="Send" class="chat-input-form">
            <div class="input-group">
                <textarea 
                    name="userMessage" 
                    class="form-control" 
                    placeholder="Type your question..."
                    required></textarea>
                <button type="submit" class="btn btn-primary">
                    <i class="fas fa-paper-plane"></i> Send
                </button>
            </div>
        </form>
    }
    else
    {
        <div class="text-center">
            <p>No session active</p>
            <form method="post" asp-page-handler="Start">
                <input type="hidden" name="datasetId" value="@ViewBag.DatasetId" />
                <button type="submit" class="btn btn-primary">
                    Start New Chat
                </button>
            </form>
        </div>
    }
</div>

<style>
    .chat-container {
        max-width: 800px;
        margin: 0 auto;
        display: flex;
        flex-direction: column;
        height: 100vh;
    }

    .chat-messages {
        flex: 1;
        overflow-y: auto;
        padding: 20px;
        background: #f5f5f5;
    }

    .message-group {
        margin-bottom: 15px;
        display: flex;
        gap: 10px;
    }

    .message-group.user {
        justify-content: flex-end;
    }

    .message-content {
        max-width: 70%;
        padding: 10px 15px;
        border-radius: 8px;
        background: white;
    }

    .message-group.user .message-content {
        background: #007bff;
        color: white;
    }

    .message-text {
        line-height: 1.5;
    }

    .message-time {
        font-size: 0.8em;
        opacity: 0.7;
        margin-top: 5px;
    }

    .chat-input-form {
        padding: 20px;
        background: white;
        border-top: 1px solid #ddd;
    }

    .input-group {
        display: flex;
        gap: 10px;
    }

    textarea {
        flex: 1;
        min-height: 60px;
        resize: vertical;
    }
</style>
```

---

## ?? Database Schema (For Reference)

```sql
-- Chat Sessions
CREATE TABLE ChatSessions (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    Name NVARCHAR(MAX),
    DatasetId UNIQUEIDENTIFIER,  -- Links to knowledge base
    ConversationState INT,        -- 0=Active, 1=Closed
    Email NVARCHAR(256),
    Phone NVARCHAR(20),
    LastActivityAt DATETIME2,
    CreationTime DATETIME2
);

-- Chat Messages
CREATE TABLE ChatMessages (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    Content NVARCHAR(MAX),
    MessageRole NVARCHAR(50),     -- "user" or "assistant"
    ChatSessionId UNIQUEIDENTIFIER, -- FK to ChatSessions
    DatasetId UNIQUEIDENTIFIER,
    StateAtSend INT,
    CreationTime DATETIME2
);

-- Knowledge Chunks
CREATE TABLE KnowledgeChunks (
    Id INT PRIMARY KEY,
    ChunkText NVARCHAR(MAX),
    EmbeddingVector VECTOR(1536),  -- AI embeddings
    DatasetId UNIQUEIDENTIFIER,
    LastIndexedAt DATETIME2
);
```

---

## ? Verification Checklist

- [ ] Vector search working (`POST /api/knowledgeChunks/FindSimilarChunks`)
- [ ] Chat sessions created (`POST /api/services/app/chatSessions`)
- [ ] Messages saved (`POST /api/services/app/chatMessages`)
- [ ] History retrieved (`GET /api/services/app/chatMessages?ChatSessionIdFilter=...`)
- [ ] AI response integrated (using DatasetsAppService.ExecuteAgentAsync)
- [ ] Full RAG flow tested end-to-end

---

## ?? Next Steps

1. **Implement AI Response Handler**
   - Call Claude API directly, OR
   - Use DatasetsAppService.ExecuteAgentAsync()

2. **Build Frontend**
   - Use the Razor Pages example above
   - Add real-time updates with SignalR if needed

3. **Test End-to-End**
   - Start session
   - Send message
   - Verify vector search results
   - Check AI response
   - Confirm message saved
   - Retrieve history

4. **Deploy**
   - Test in production
   - Monitor performance
   - Collect user feedback

---

## ?? Pro Tips

? **Store SessionId in localStorage** - Survive page reloads
? **Lazy load history** - Don't load all 1000 messages at once
? **Show loading indicator** - Vector search + AI takes time
? **Error handling** - Network issues will happen
? **Rate limiting** - Implement if needed for production
? **Audit trail** - All chat is logged in database forever

---

## ?? You're Ready!

You have:
- ? Vector search (semantic)
- ? Chat sessions (persistent)
- ? Message history (retrievable)
- ? RAG integration (context-aware AI)
- ? Complete API documentation

Build your chat agent now! ??
