# Chat API Quick Reference Card

## ?? The Three APIs You Need

### 1?? Create/Start Chat Session
```
POST /api/services/app/chatSessions
Content-Type: application/json
Authorization: Bearer {YOUR_TOKEN}

{
  "name": "Chat about Product X",
  "datasetId": "YOUR_DATASET_ID",
  "chatIntentType": "Support",
  "pageURL": "https://yourapp.com/...",
  "email": "user@example.com",
  "phone": "+1-555-0000",
  "conversationState": 0
}

Returns: { "chatSession": { "id": "SESSION_ID", ... } }
```

### 2?? Send Message & Search Knowledge
```
POST /api/knowledgeChunks/FindSimilarChunks
Content-Type: application/json
Authorization: Bearer {YOUR_TOKEN}

{
  "searchText": "How do I reset password?",
  "datasetId": "YOUR_DATASET_ID",
  "topK": 5,
  "similarityThreshold": 0.6
}

Returns: [{ "id": 1, "chunkText": "To reset password...", ... }]
```

### 3?? Save Message & Get History
```
// Save message
POST /api/services/app/chatMessages
Content-Type: application/json
Authorization: Bearer {YOUR_TOKEN}

{
  "content": "How do I reset password?",
  "messageRole": "user",
  "chatSessionId": "SESSION_ID",
  "datasetId": "YOUR_DATASET_ID",
  "stateAtSend": 0
}

// Get history
GET /api/services/app/chatMessages?ChatSessionIdFilter=SESSION_ID&maxResultCount=50
Authorization: Bearer {YOUR_TOKEN}

Returns: { "totalCount": 10, "items": [...] }
```

---

## ?? Frontend Code Example

### JavaScript/TypeScript

```typescript
// 1. Start chat session
async function startChatSession(datasetId: string) {
    const response = await fetch('/api/services/app/chatSessions', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'Authorization': `Bearer ${authToken}`
        },
        body: JSON.stringify({
            name: 'Chat Session',
            datasetId: datasetId,
            conversationState: 0
        })
    });
    
    const data = await response.json();
    return data.chatSession.id;  // ? Save this!
}

// 2. Search for relevant chunks
async function searchKnowledge(userMessage: string, datasetId: string) {
    const response = await fetch('/api/knowledgeChunks/FindSimilarChunks', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'Authorization': `Bearer ${authToken}`
        },
        body: JSON.stringify({
            searchText: userMessage,
            datasetId: datasetId,
            topK: 5,
            similarityThreshold: 0.6
        })
    });
    
    return await response.json();  // List of similar chunks
}

// 3. Send message
async function sendMessage(
    message: string, 
    sessionId: string, 
    datasetId: string
) {
    const response = await fetch('/api/services/app/chatMessages', {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'Authorization': `Bearer ${authToken}`
        },
        body: JSON.stringify({
            content: message,
            messageRole: 'user',
            chatSessionId: sessionId,
            datasetId: datasetId,
            stateAtSend: 0
        })
    });
    
    return await response.json();
}

// 4. Get chat history
async function getChatHistory(sessionId: string) {
    const response = await fetch(
        `/api/services/app/chatMessages?ChatSessionIdFilter=${sessionId}&maxResultCount=50`,
        {
            headers: {
                'Authorization': `Bearer ${authToken}`
            }
        }
    );
    
    const data = await response.json();
    return data.items;  // Array of messages
}

// 5. Full chat workflow
async function handleUserMessage(userMessage: string, datasetId: string, sessionId?: string) {
    // Step 1: Create session if needed
    if (!sessionId) {
        sessionId = await startChatSession(datasetId);
    }
    
    // Step 2: Search knowledge base
    const relevantChunks = await searchKnowledge(userMessage, datasetId);
    
    // Step 3: Build context from chunks
    const context = relevantChunks
        .map(chunk => chunk.chunkText)
        .join('\n\n');
    
    // Step 4: Save user message
    await sendMessage(userMessage, sessionId, datasetId);
    
    // Step 5: Call your AI/RAG agent with context
    const aiResponse = await getAIResponse(userMessage, context, datasetId);
    
    // Step 6: Save AI response
    await sendMessage(aiResponse, sessionId, datasetId);
    
    // Step 7: Get full history
    const history = await getChatHistory(sessionId);
    
    return { sessionId, history, aiResponse };
}
```

### React Component Example

```jsx
import React, { useState, useEffect } from 'react';

function ChatComponent({ datasetId }) {
    const [sessionId, setSessionId] = useState(null);
    const [messages, setMessages] = useState([]);
    const [input, setInput] = useState('');
    const [loading, setLoading] = useState(false);

    // Start session on component mount
    useEffect(() => {
        startSession();
    }, [datasetId]);

    const startSession = async () => {
        const response = await fetch('/api/services/app/chatSessions', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'Authorization': `Bearer ${authToken}`
            },
            body: JSON.stringify({
                name: 'Chat Session',
                datasetId: datasetId,
                conversationState: 0
            })
        });
        
        const data = await response.json();
        setSessionId(data.chatSession.id);
    };

    const handleSendMessage = async (e) => {
        e.preventDefault();
        if (!input.trim() || !sessionId) return;

        setLoading(true);
        
        try {
            // Search knowledge base
            const chunks = await fetch('/api/knowledgeChunks/FindSimilarChunks', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'Authorization': `Bearer ${authToken}`
                },
                body: JSON.stringify({
                    searchText: input,
                    datasetId: datasetId,
                    topK: 5,
                    similarityThreshold: 0.6
                })
            }).then(r => r.json());

            // Save user message
            await fetch('/api/services/app/chatMessages', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'Authorization': `Bearer ${authToken}`
                },
                body: JSON.stringify({
                    content: input,
                    messageRole: 'user',
                    chatSessionId: sessionId,
                    datasetId: datasetId,
                    stateAtSend: 0
                })
            });

            // Get AI response (implement your RAG here)
            const aiResponse = await getAIResponse(input, chunks);

            // Save AI response
            await fetch('/api/services/app/chatMessages', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                    'Authorization': `Bearer ${authToken}`
                },
                body: JSON.stringify({
                    content: aiResponse,
                    messageRole: 'assistant',
                    chatSessionId: sessionId,
                    datasetId: datasetId,
                    stateAtSend: 0
                })
            });

            // Load messages
            const history = await fetch(
                `/api/services/app/chatMessages?ChatSessionIdFilter=${sessionId}&maxResultCount=50`,
                {
                    headers: { 'Authorization': `Bearer ${authToken}` }
                }
            ).then(r => r.json());

            setMessages(history.items);
            setInput('');
        } catch (error) {
            console.error('Error:', error);
        } finally {
            setLoading(false);
        }
    };

    return (
        <div className="chat-container">
            <div className="messages">
                {messages.map((msg) => (
                    <div key={msg.chatMessage.id} className={`message ${msg.chatMessage.messageRole}`}>
                        <strong>{msg.chatMessage.messageRole}:</strong> {msg.chatMessage.content}
                    </div>
                ))}
            </div>
            
            <form onSubmit={handleSendMessage}>
                <input
                    type="text"
                    value={input}
                    onChange={(e) => setInput(e.target.value)}
                    placeholder="Type your question..."
                    disabled={loading || !sessionId}
                />
                <button type="submit" disabled={loading || !sessionId}>
                    {loading ? 'Sending...' : 'Send'}
                </button>
            </form>
        </div>
    );
}

export default ChatComponent;
```

---

## ?? Key Points

### Session ID
- Get it from `POST /api/services/app/chatSessions`
- Use it in: `chatSessionId` parameter
- Store it in state/localStorage for page reload

### Message Role
- `"user"` - Messages from user
- `"assistant"` - Messages from AI

### StateAtSend
- `0` = Active
- `1` = Closed
- `2` = Resolved

### ConversationState
- `0` = Active
- `1` = Closed
- `2` = Resolved

---

## ? FAQ

**Q: Do I get the chat history automatically?**
A: YES! Use `GET /api/services/app/chatMessages?ChatSessionIdFilter={sessionId}`

**Q: How do I make the chat intelligent?**
A: Use vector search + RAG:
1. Search chunks: `POST /api/knowledgeChunks/FindSimilarChunks`
2. Build context from results
3. Pass to your AI model with context
4. Save response as message

**Q: Can I retrieve old sessions?**
A: YES! Use `GET /api/services/app/chatSessions?filter=...`

**Q: Is there a session ID limit?**
A: No, store as many sessions as needed

**Q: Real-time updates?**
A: Use SignalR ChatHub for real-time (see main guide)

---

## ?? Complete Flow

```
1. User starts chat
   ?
2. Call: POST /api/services/app/chatSessions
   Get: sessionId
   ?
3. User sends message
   ?
4. Call: POST /api/knowledgeChunks/FindSimilarChunks
   Get: relevant chunks
   ?
5. Build context from chunks
   ?
6. Call your AI/RAG with context
   ?
7. Save both messages:
   POST /api/services/app/chatMessages (user)
   POST /api/services/app/chatMessages (assistant)
   ?
8. Get history:
   GET /api/services/app/chatMessages?ChatSessionIdFilter={sessionId}
   ?
9. Display to user
   ?
10. Repeat from step 3
```

Done! ?? Start building your chat agent now!
