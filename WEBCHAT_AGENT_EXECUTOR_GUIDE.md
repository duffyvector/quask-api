# WebChat Agent Executor - Integration Guide

## ? Fixed: "No executor found for agent type: WebChat"

The `WebChatAgentExecutor` has been created and registered as a transient dependency. The system now supports the `WebChat` agent type.

---

## ?? What Was Created

### WebChatAgentExecutor.cs
- **Location:** `src\vectorapp.Application\Configuration\Agents\WebChatAgentExecutor.cs`
- **Type:** IAgentExecutor implementation
- **Status:** Registered & Ready

### Key Features:
1. ? Vector search integration (semantic knowledge base search)
2. ? RAG (Retrieval-Augmented Generation) context building
3. ? Claude AI integration for intelligent responses
4. ? Fallback graceful degradation (works without knowledge base too)
5. ? Comprehensive error handling and logging

---

## ?? How It Works

### Flow Diagram
```
User Message
    ?
WebChatAgentExecutor.ExecuteAsync()
    ?
1. Vector Search (FindSimilarChunksAsync)
   - Finds 5 most relevant chunks from knowledge base
   - Uses cosine similarity (threshold 0.6)
    ?
2. Build RAG Context
   - Formats chunks into readable context
   - Includes chunk ranking
    ?
3. Build Augmented Prompt
   - System prompt (from Dataset)
   - Knowledge context
   - User message
    ?
4. Call Claude API
   - Sends augmented prompt
   - Gets intelligent response
    ?
5. Return WebChatAgentResponseDto
   - Success flag
   - Message text
   - Suggested follow-ups
   - Data indicators
```

---

## ?? How to Use

### From Your Application

```csharp
// In ChatMessagesAppService or your controller

public async Task<AgentResponseDto> HandleUserMessage(string message, Guid datasetId)
{
    // Call the agent orchestrator (which routes to WebChatAgentExecutor)
    var response = await _agentOrchestrator.ExecuteAgentAsync(datasetId, message);
    
    // response is WebChatAgentResponseDto (derived from AgentResponseDto)
    if (response.Success)
    {
        var assistantMessage = response.MessageText;
        var suggestedFollowUps = response.SuggestedFollowUps;
        // Display to user
    }
    else
    {
        // Show error message
    }
}
```

### Complete Chat Integration

```csharp
[AbpAuthorize(AppPermissions.Pages_ChatMessages_Create)]
public async Task<IActionResult> OnPostSendAsync(
    string userMessage,
    Guid sessionId,
    Guid datasetId)
{
    try
    {
        // Step 1: Get the AI response using WebChat agent
        var agentResponse = await _agentOrchestrator.ExecuteAgentAsync(
            datasetId,
            userMessage
        );

        if (!agentResponse.Success)
        {
            return BadRequest(agentResponse.ErrorMessage);
        }

        // Step 2: Save user message
        await _chatMessagesAppService.CreateOrEdit(
            new CreateOrEditChatMessageDto
            {
                Content = userMessage,
                MessageRole = "user",
                ChatSessionId = sessionId,
                DatasetId = datasetId,
                StateAtSend = ChatConversationState.Active
            }
        );

        // Step 3: Save AI response
        var webChatResponse = (WebChatAgentResponseDto)agentResponse;
        await _chatMessagesAppService.CreateOrEdit(
            new CreateOrEditChatMessageDto
            {
                Content = webChatResponse.MessageText,
                MessageRole = "assistant",
                ChatSessionId = sessionId,
                DatasetId = datasetId,
                StateAtSend = ChatConversationState.Active
            }
        );

        // Step 4: Get conversation history
        var history = await _chatMessagesAppService.GetAll(
            new GetAllChatMessagesInput
            {
                ChatSessionIdFilter = sessionId,
                MaxResultCount = 100,
                Sorting = "creationTime asc"
            }
        );

        return new JsonResult(new
        {
            success = true,
            messages = history.Items,
            suggestedFollowUps = webChatResponse.SuggestedFollowUps
        });
    }
    catch (Exception ex)
    {
        Logger.Error($"Error in chat: {ex.Message}", ex);
        return BadRequest(ex.Message);
    }
}
```

---

## ?? Configuration Required

### appsettings.json

```json
{
  "AI": {
    "Anthropic": {
      "ApiKey": "sk-ant-..."
    }
  }
}
```

### Dataset Setup

```sql
UPDATE Datasets
SET 
    AgentType = 'WebChat',
    SystemPrompt = 'You are a helpful assistant. Answer questions based on the knowledge base provided.'
WHERE Id = 'your-dataset-id'
```

---

## ?? Response Structure

### WebChatAgentResponseDto

```json
{
  "success": true,
  "userPrompt": "How do I reset my password?",
  "generatedAt": "2024-05-15T10:31:00Z",
  "agentType": "WebChat",
  "errorMessage": null,
  
  // WebChat-specific properties:
  "messageText": "To reset your password, click the 'Forgot Password' link...",
  "embeddedData": null,
  "hasData": true,
  "suggestedFollowUps": [
    "Tell me more about this",
    "How does this apply to my data?",
    "What are the next steps?"
  ],
  "conversationId": "null"
}
```

---

## ??? Integration Points

### 1. Chat Page (Razor Pages)

```html
<!-- Pages/Chat/Chat.cshtml -->
@page "/chat/{sessionId}"
@model ChatModel

<div class="chat-container">
    <div class="messages" id="chatMessages">
        @foreach (var msg in Model.ConversationHistory)
        {
            <div class="message @msg.ChatMessage.MessageRole">
                @msg.ChatMessage.Content
            </div>
        }
    </div>

    <form method="post" asp-page-handler="Send">
        <textarea name="userMessage" placeholder="Ask a question..."></textarea>
        <button type="submit">Send</button>
    </form>
</div>

<script>
    // Auto-scroll to latest message
    const messages = document.getElementById('chatMessages');
    messages.scrollTop = messages.scrollHeight;
</script>
```

### 2. Backend Handler

```csharp
public async Task OnPostSendAsync(string userMessage, Guid sessionId)
{
    var result = await HandleUserMessage(userMessage, sessionId);
    // Update UI with result
}
```

---

## ?? Vector Search Integration

The WebChat agent automatically:

1. **Searches the knowledge base** for similar chunks
   - Uses the `FindSimilarChunksAsync` method
   - Limits to top 5 most relevant chunks
   - Similarity threshold: 0.6

2. **Builds RAG context** from results
   - Formats chunks readably
   - Includes source indicators

3. **Sends augmented prompt** to Claude
   - System prompt from Dataset
   - Knowledge context
   - User message

4. **Returns intelligent response** with context awareness
   - Response is based on your knowledge base
   - Gracefully falls back if no knowledge found

---

## ? How It Handles Different Scenarios

### Scenario 1: Knowledge Base Hit
- Finds 3-5 relevant chunks
- Uses them in context
- Response is grounded in your data
- `hasData: true`

### Scenario 2: No Knowledge Match
- Falls back to general AI knowledge
- Still provides helpful response
- Logs warning (no chunks found)
- `hasData: false`

### Scenario 3: API Error
- Catches Claude API errors
- Returns user-friendly error message
- Suggests retry
- Logs full error for debugging

---

## ?? Security & Authorization

All WebChat agent calls require:
```csharp
[AbpAuthorize(AppPermissions.Pages_ChatMessages_Create)]
```

Ensuring only authorized users can:
- Access the agent
- Create chat messages
- View knowledge base results

---

## ?? Example Requests/Responses

### Request
```json
{
  "datasetId": "12345678-1234-1234-1234-123456789012",
  "userPrompt": "How do I troubleshoot connection errors?"
}
```

### Response (Success)
```json
{
  "success": true,
  "messageText": "Connection errors can be caused by several factors:\n\n1. Check your internet connection...\n\nBased on the knowledge base, here are the most common solutions...",
  "hasData": true,
  "suggestedFollowUps": [
    "Tell me more about this",
    "How does this apply to my data?",
    "What are the next steps?"
  ],
  "agentType": "WebChat"
}
```

### Response (Error)
```json
{
  "success": false,
  "errorMessage": "Anthropic API key not configured. Please set 'AI:Anthropic:ApiKey' in configuration.",
  "agentType": "WebChat"
}
```

---

## ?? Troubleshooting

### "No executor found for agent type: WebChat"
**Solution:** The WebChatAgentExecutor is now created. Rebuild your project.

### "Anthropic API key not configured"
**Solution:** Set in appsettings.json:
```json
{
  "AI": {
    "Anthropic": {
      "ApiKey": "your-api-key"
    }
  }
}
```

### Vector search returning no results
**Solution:** Check that:
1. Knowledge chunks exist in database
2. Chunks have embeddings calculated
3. Use `/api/knowledgeChunks/CalculateEmbeddingsForDataset` to generate them

### Response is generic (not using knowledge base)
**Solution:** 
1. Verify chunks exist in dataset
2. Check similarity scores
3. Lower the `SimilarityThreshold` if too strict

---

## ?? Performance Tips

1. **Pre-calculate embeddings** for all knowledge chunks
2. **Use consistent similarity threshold** (0.6 is default)
3. **Limit TopK** to 5 (reduces API tokens)
4. **Cache knowledge chunks** if frequently accessed
5. **Monitor Claude API** usage and costs

---

## ?? Next Steps

### Immediate:
1. ? Deploy WebChatAgentExecutor (already done)
2. Set up Anthropic API key in config
3. Create knowledge base with embeddings
4. Test with sample dataset

### Short-term:
1. Build chat UI (Razor Pages)
2. Integrate into chat sessions
3. Test end-to-end flow
4. Gather user feedback

### Long-term:
1. Add conversation memory
2. Implement follow-up suggestions
3. Track chat analytics
4. Optimize vector search

---

## ?? Related Documentation

See these guides for complete integration:
- `CHAT_API_AND_SESSION_GUIDE.md` - Chat session management
- `CHAT_API_QUICK_REFERENCE.md` - Quick API reference
- `VECTOR_SEARCH_USAGE_EXAMPLES.md` - Vector search examples
- `COMPLETE_RAG_CHAT_INTEGRATION.md` - Full RAG integration

---

## ?? Key Features

? **RAG-Powered** - Uses your knowledge base for context
? **Intelligent** - Claude AI with semantic understanding
? **Reliable** - Graceful error handling & fallbacks
? **Integrated** - Works seamlessly with chat sessions
? **Scalable** - Efficient vector search
? **Secure** - Role-based authorization
? **Observable** - Comprehensive logging

---

## ? Summary

The WebChat agent is now ready to use! It:
1. ? Searches your knowledge base semantically
2. ? Builds intelligent RAG context
3. ? Returns context-aware responses
4. ? Integrates with your chat system
5. ? Handles errors gracefully

**Start building intelligent chat now!** ??
