# Frontend-Backend Communication: WebChat Agent Integration

## ?? Overview

The frontend needs to understand:
1. **What to persist** - ChatSession state
2. **How to pass it back** - HTTP headers or request body
3. **How to track field prompts** - Message sequencing and field tracking
4. **How to know what field to fill** - Response mapping to current prompt

---

## 1?? ChatSession: Where Is It Stored?

### Backend Storage
```
Database: ChatSession table
??? Id (Guid)
??? DatasetId (Guid)
??? Name (Customer Name)
??? Email (Customer Email)
??? Phone (Customer Phone)
??? AppointmentStatus (Current path: "appointmentPath")
??? AppointmentNotes (JSON: collected fields)
??? CreationTime (Session start)
??? EndedAt (Session end, if ended)
??? LastActivityAt (Last message time)
```

### HTTP Header vs Body?

**Neither!** The ChatSession is loaded via:
- **SessionId in URL/Request Body**
- **Current pattern**: Session ID passed in API call
- **Typical endpoint**: `POST /api/chat/execute-agent`

```json
{
  "datasetId": "guid",
  "userPrompt": "I want to schedule an appointment",
  "chatSessionId": "guid"  // ? Backend loads ChatSession from DB
}
```

### Frontend Responsibility

The frontend **must**:
1. ? **Create ChatSession** on first message
2. ? **Store SessionId locally** (in-memory, localStorage, or session storage)
3. ? **Pass SessionId with every request**
4. ? **Update local state** with backend response

```typescript
// Angular Example - Frontend
chatSessionId: string; // Store this!

onFirstMessage(userPrompt: string) {
  // First message: create session
  this.chat.executeAgent({
    datasetId: this.datasetId,
    userPrompt: userPrompt,
    chatSessionId: null  // Null triggers backend to create session
  }).subscribe(response => {
    this.chatSessionId = response.chatSessionId; // ? Store this!
    this.messages.push(response);
  });
}

onSubsequentMessage(userPrompt: string) {
  // Reuse the session
  this.chat.executeAgent({
    datasetId: this.datasetId,
    userPrompt: userPrompt,
    chatSessionId: this.chatSessionId  // ? Reuse it!
  }).subscribe(response => {
    this.messages.push(response);
  });
}
```

---

## 2?? Field Collection: How Does It Know What Field to Fill?

### The Problem
When backend asks: "What is your full name?"
User responds: "John Smith"

**How does the backend know this is answering the name question?**

### The Solution: Message Sequencing

The backend tracks field collection in **sequence order**:

```
Turn 1: User: "I want to schedule"
        Backend: Loads fields ? [customerName, customerEmail, customerPhone, ...]
                 Collected: {}
                 Asks: "What is your full name?"
                 Stores in ChatSession.AppointmentNotes: {}
                 
Turn 2: User: "John Smith"
        Backend: Loads ChatSession
                 Collected: {}  (nothing yet)
                 Gets first uncollected field: customerName
                 Validates "John Smith" against customerName validation
                 Stores: {"customerName": "John Smith"}
                 Gets next uncollected field: customerEmail
                 Asks: "What is your email?"
                 
Turn 3: User: "john@example.com"
        Backend: Loads ChatSession
                 Collected: {"customerName": "John Smith"}
                 Gets first uncollected field: customerEmail
                 Validates email
                 Stores: {"customerName": "John Smith", "customerEmail": "john@example.com"}
                 Gets next uncollected field: customerPhone
                 Asks: "What is your phone?"
```

**Key insight**: Backend doesn't ask "which field?" - it **infers it from order**!

### Backend Code (Already Implemented)

```csharp
// In ProcessFieldCollectionAsync:

// Load collected fields from ChatSession
Dictionary<string, string> collectedData = new();
if (chatSession != null && !string.IsNullOrEmpty(chatSession.AppointmentNotes))
{
    collectedData = JsonSerializer.Deserialize<Dictionary<string, string>>(
        chatSession.AppointmentNotes) ?? new();
}

// Get fields to collect
List<FieldDefinitionDto> fields = fieldCollectionService.DeserializeFields(config.Fields);

// Check if all collected
if (fieldCollectionService.AreAllFieldsCollected(fields, collectedData))
{
    // All done - show completion
}
else
{
    // Get NEXT uncollected field
    // This is the key! It asks for the next one automatically
    string nextFieldPrompt = fieldCollectionService.GetNextFieldPrompt(fields, collectedData);
    
    // User's response will be matched to this field on next turn
}
```

---

## 3?? Frontend Flow: Step by Step

### Step 1: Initialize Chat Session

```typescript
// chat.component.ts
export class ChatComponent {
  chatSessionId: string;
  messages: Message[] = [];
  fields: FieldDefinition[] = [];
  currentFieldIndex: number = 0;

  constructor(private chatService: ChatService) {}

  ngOnInit() {
    // Chat starts with no session
    // It will be created on first message
  }

  sendMessage(userPrompt: string) {
    // Call backend
    this.chatService.executeAgent({
      datasetId: this.datasetId,
      userPrompt: userPrompt,
      chatSessionId: this.chatSessionId
    }).subscribe(
      response => this.handleResponse(response),
      error => console.error(error)
    );
  }

  handleResponse(response: AgentResponse) {
    // Response includes:
    // - messageText: "What is your full name?"
    // - chatSessionId: "guid" (set on first response)
    // - success: true
    // - embeddedData: any field metadata

    if (!this.chatSessionId) {
      this.chatSessionId = response.chatSessionId;
      localStorage.setItem('chatSessionId', this.chatSessionId);
    }

    // Add to chat display
    this.messages.push({
      text: response.messageText,
      sender: 'bot',
      timestamp: new Date()
    });

    // Update field tracking if provided
    if (response.embeddedData?.currentField) {
      this.currentFieldIndex = response.embeddedData.currentField;
    }
  }
}
```

### Step 2: Store ChatSessionId

**Option A: In-Memory** (lost on page refresh)
```typescript
class ChatState {
  chatSessionId: string;
}
```

**Option B: LocalStorage** (persistent across page reloads)
```typescript
localStorage.setItem('chatSessionId', response.chatSessionId);
const sessionId = localStorage.getItem('chatSessionId');
```

**Option C: Session Storage** (cleared on browser close)
```typescript
sessionStorage.setItem('chatSessionId', response.chatSessionId);
```

**Recommendation: LocalStorage** - Customer might refresh page, should resume session

### Step 3: Pass SessionId on Every Request

```typescript
sendMessage(userPrompt: string) {
  const request = {
    datasetId: this.datasetId,
    userPrompt: userPrompt,
    chatSessionId: this.chatSessionId || null  // null on first, guid on subsequent
  };

  this.chatService.executeAgent(request).subscribe(
    response => {
      // Store session ID if not already stored
      if (!this.chatSessionId && response.chatSessionId) {
        this.chatSessionId = response.chatSessionId;
        localStorage.setItem('chatSessionId', this.chatSessionId);
      }

      // Render message
      this.addMessageToUI(response.messageText, 'bot');
    }
  );
}
```

---

## 4?? Message Flow Diagram

```
???????????????????????????????????????????????????????????????????
?                        TURN 1: Initial Message                   ?
???????????????????????????????????????????????????????????????????
?                                                                   ?
?  Frontend                              Backend                   ?
?  ????????                              ???????                   ?
?                                                                   ?
?  User types: "I want to                                         ?
?  schedule an appointment"                                        ?
?         ?                                                        ?
?         ?? POST /api/chat/execute-agent                         ?
?         ?  {                                                     ?
?         ?    datasetId: "guid",                                 ?
?         ?    userPrompt: "I want to...",                        ?
?         ?    chatSessionId: null  ? First message!              ?
?         ?  }                                                     ?
?         ?                                                        ?
?         ?                    ?? Load Dataset                    ?
?         ?                    ?  Load AgentLogic JSON            ?
?         ?                    ?? Evaluate conditions             ?
?         ?                    ?  (matches "appointmentScheduling")
?         ?                    ?? Execute fieldCollection action  ?
?         ?                    ?? Load fields from config         ?
?         ?                    ?? Create ChatSession              ?
?         ?                    ?? Get first field: customerName   ?
?         ?                    ?? Generate prompt: "What is your  ?
?         ?                    ?  full name?"                      ?
?         ?                    ?? Save ChatSession:               ?
?         ?                    ?  - sessionId: "guid1"            ?
?         ?                    ?  - AppointmentStatus: "appointmentPath"
?         ?                    ?  - AppointmentNotes: "{}"        ?
?         ?                    ?? Return response                 ?
?         ?                                                        ?
?         ?? Response:                                             ?
?         ?  {                                                     ?
?         ?    messageText: "What is your full name?",            ?
?         ?    chatSessionId: "guid1",  ? Store this!            ?
?         ?    success: true,                                     ?
?         ?    embeddedData: {                                    ?
?         ?      currentField: 0,  ? Optional metadata            ?
?         ?      totalFields: 3                                   ?
?         ?    }                                                  ?
?         ?  }                                                     ?
?         ?                                                        ?
?  Store chatSessionId = "guid1"                                  ?
?  in localStorage                                                ?
?                                                                   ?
?  Display to user: "What is your full name?"                     ?
?                                                                   ?
???????????????????????????????????????????????????????????????????

???????????????????????????????????????????????????????????????????
?                        TURN 2: First Field Response              ?
???????????????????????????????????????????????????????????????????
?                                                                   ?
?  User types: "John Smith"                                        ?
?         ?                                                        ?
?         ?? POST /api/chat/execute-agent                         ?
?         ?  {                                                     ?
?         ?    datasetId: "guid",                                 ?
?         ?    userPrompt: "John Smith",  ? The answer            ?
?         ?    chatSessionId: "guid1"     ? Reuse session         ?
?         ?  }                                                     ?
?         ?                                                        ?
?         ?                    ?? Load ChatSession (guid1)        ?
?         ?                    ?? Context from ChatSession:       ?
?         ?                    ?  - activePath: "appointmentPath" ?
?         ?                    ?  - collectedFields: {}           ?
?         ?                    ?? Route again (path not changed)  ?
?         ?                    ?? Execute fieldCollection again   ?
?         ?                    ?? Load collected: {}              ?
?         ?                    ?? Get first uncollected: customerName
?         ?                    ?? Validate "John Smith"           ?
?         ?                    ?  (matches customerName pattern)   ?
?         ?                    ?? Store field:                    ?
?         ?                    ?  {"customerName": "John Smith"}  ?
?         ?                    ?? Save ChatSession:               ?
?         ?                    ?  - AppointmentNotes: "{\"customerName\": \"John Smith\"}"
?         ?                    ?? Get next uncollected: customerEmail
?         ?                    ?? Generate prompt: "What is your  ?
?         ?                    ?  email?"                         ?
?         ?                    ?? Return response                 ?
?         ?                                                        ?
?         ?? Response:                                             ?
?         ?  {                                                     ?
?         ?    messageText: "What is your email?",                ?
?         ?    chatSessionId: "guid1",                            ?
?         ?    success: true,                                     ?
?         ?    embeddedData: {                                    ?
?         ?      currentField: 1,  ? Now asking field 1           ?
?         ?      totalFields: 3,                                  ?
?         ?      collectedSoFar: { customerName: "John Smith" }   ?
?         ?    }                                                  ?
?         ?  }                                                     ?
?         ?                                                        ?
?  Display to user: "What is your email?"                         ?
?                                                                   ?
???????????????????????????????????????????????????????????????????

???????????????????????????????????????????????????????????????????
?                        TURN 3: Second Field Response             ?
???????????????????????????????????????????????????????????????????
?                                                                   ?
?  User types: "john@example.com"                                 ?
?         ?                                                        ?
?         ?? POST /api/chat/execute-agent                         ?
?         ?  {                                                     ?
?         ?    chatSessionId: "guid1"                             ?
?         ?    userPrompt: "john@example.com"                     ?
?         ?  }                                                     ?
?         ?                                                        ?
?         ?                    ?? Load ChatSession                ?
?         ?                    ?? Collected: {customerName: "..."}
?         ?                    ?? Get first uncollected: customerEmail
?         ?                    ?? Validate email                  ?
?         ?                    ?? Store field                     ?
?         ?                    ?? Save ChatSession                ?
?         ?                    ?? Get next uncollected: customerPhone
?         ?                    ?? Generate prompt: "What is your  ?
?         ?                    ?  phone?"                         ?
?         ?                    ?? Return response                 ?
?         ?                                                        ?
?  Display to user: "What is your phone?"                         ?
?                                                                   ?
???????????????????????????????????????????????????????????????????

[Continue for each field...]

???????????????????????????????????????????????????????????????????
?                     FINAL TURN: All Fields Collected             ?
???????????????????????????????????????????????????????????????????
?                                                                   ?
?  User types: "(last field)"                                      ?
?         ?                                                        ?
?         ?                    ?? Load ChatSession                ?
?         ?                    ?? Validate all fields present     ?
?         ?                    ?? All collected! ?                ?
?         ?                    ?? Generate completion message:    ?
?         ?                    ?  "Thank you John Smith, your     ?
?         ?                    ?   appointment is confirmed..."   ?
?         ?                    ?? Save ChatSession:               ?
?         ?                    ?  - Name: "John Smith"            ?
?         ?                    ?  - Email: "john@example.com"     ?
?         ?                    ?  - All fields persisted          ?
?         ?                    ?? Return response                 ?
?         ?                                                        ?
?  Display to user: Completion message                            ?
?                                                                   ?
???????????????????????????????????????????????????????????????????
```

---

## 5?? How Backend Knows Response Matches Field

### The Algorithm (Already Implemented)

```csharp
// Pseudocode: How backend matches response to field

// Load current state
var fields = LoadFieldsFromConfig();
var collectedData = LoadFromChatSession();

// Get next uncollected field
FieldDefinitionDto nextField = GetFirstUncollectedField(fields, collectedData);

if (nextField == null)
{
    // All done
    ShowCompletionMessage();
}
else
{
    // User's prompt IS the response to nextField
    // No need to ask which field - we know!
    
    // Validate response against field rules
    bool isValid = ValidateField(userPrompt, nextField);
    
    if (isValid)
    {
        // Store: {"fieldName": "userPrompt"}
        collectedData[nextField.FieldName] = userPrompt;
        SaveToChatSession(collectedData);
        
        // Move to next field
    }
    else
    {
        // Show error, ask same field again
        ShowError("Invalid email format");
        ShowFieldPrompt(nextField);
    }
}
```

### Why This Works

**Example flow:**

```
State: {}
Next field: customerName
Prompt: "What is your full name?"
User responds: "John Smith"
? Stored as: {"customerName": "John Smith"}

State: {"customerName": "John Smith"}
Next field: customerEmail
Prompt: "What is your email?"
User responds: "john@example.com"
? Stored as: {"customerName": "John Smith", "customerEmail": "john@example.com"}

State: {"customerName": "John Smith", "customerEmail": "john@example.com"}
Next field: customerPhone
Prompt: "What is your phone number?"
User responds: "555-1234"
? Stored as: {"customerName": "...", "customerEmail": "...", "customerPhone": "555-1234"}
```

**Backend never needs to ask "which field?" - it infers from state!**

---

## 6?? Frontend Must Persist

### Minimal Requirements

? **Must Store:**
- `chatSessionId` - Required for session tracking
- `currentFieldIndex` - Optional but helpful for UI
- `messages[]` - For chat display

```typescript
interface ChatState {
  chatSessionId: string;           // ? REQUIRED
  messages: Message[];             // ? For display
  currentFieldIndex: number;       // ? Optional
  totalFields: number;             // ? Optional
  collectedFields: {[key: string]: string}; // ? Optional
}
```

### Recommended Storage Strategy

```typescript
// 1. Keep in-memory for session
class ChatComponent {
  chatSessionId: string;
  messages: Message[] = [];
}

// 2. Persist to localStorage for recovery
saveSessionToLocalStorage() {
  localStorage.setItem('chatSessionId', this.chatSessionId);
  localStorage.setItem('chatMessages', JSON.stringify(this.messages));
}

// 3. Load on init
loadSessionFromLocalStorage() {
  this.chatSessionId = localStorage.getItem('chatSessionId');
  const messages = localStorage.getItem('chatMessages');
  if (messages) {
    this.messages = JSON.parse(messages);
  }
}
```

---

## 7?? Backend Must Provide

### Response Structure

```typescript
interface AgentResponse {
  messageText: string;              // ? What to display to user
  chatSessionId: string;            // ? Set on first response
  success: boolean;
  errorMessage?: string;
  
  // Metadata for field collection (optional)
  embeddedData?: {
    currentField?: number;          // ? Which field is being asked
    totalFields?: number;           // ? Total fields to collect
    collectedSoFar?: {[key: string]: string};  // ? What's been collected
    fieldName?: string;             // ? Current field name
    fieldPrompt?: string;           // ? Current field prompt
  }
}
```

### API Endpoint

```csharp
[HttpPost("execute-agent")]
public async Task<AgentResponse> ExecuteAgent([FromBody] ExecuteAgentRequest request)
{
    // request.chatSessionId - can be null (first call) or guid (subsequent)
    // request.userPrompt - the user's message/answer
    // request.datasetId - which dataset to use
    
    // Backend handles:
    // 1. Load or create ChatSession
    // 2. Evaluate routing logic
    // 3. Track field collection state
    // 4. Map user response to current field
    // 5. Save updated ChatSession
    // 6. Return response with metadata
}
```

---

## 8?? Complete Frontend Example

```typescript
// chat.service.ts
@Injectable()
export class ChatService {
  constructor(private http: HttpClient) {}

  executeAgent(request: ExecuteAgentRequest): Observable<AgentResponse> {
    return this.http.post<AgentResponse>(
      '/api/chat/execute-agent',
      request
    );
  }
}

// chat.component.ts
@Component({
  selector: 'app-chat',
  templateUrl: './chat.component.html'
})
export class ChatComponent implements OnInit {
  chatSessionId: string;
  messages: Message[] = [];
  userInput: string = '';
  isLoading: boolean = false;

  constructor(
    private chatService: ChatService,
    private datasetService: DatasetService
  ) {}

  ngOnInit() {
    // Try to restore session
    const savedSessionId = localStorage.getItem('chatSessionId');
    if (savedSessionId) {
      this.chatSessionId = savedSessionId;
      const savedMessages = localStorage.getItem('chatMessages');
      if (savedMessages) {
        this.messages = JSON.parse(savedMessages);
      }
    }
  }

  sendMessage(userInput: string) {
    if (!userInput.trim()) return;

    // Add user message to display
    this.messages.push({
      text: userInput,
      sender: 'user',
      timestamp: new Date()
    });

    this.userInput = '';
    this.isLoading = true;

    // Call backend
    this.chatService.executeAgent({
      datasetId: this.datasetService.currentDatasetId,
      userPrompt: userInput,
      chatSessionId: this.chatSessionId
    }).subscribe(
      (response: AgentResponse) => {
        // First response: store session ID
        if (!this.chatSessionId && response.chatSessionId) {
          this.chatSessionId = response.chatSessionId;
          localStorage.setItem('chatSessionId', this.chatSessionId);
        }

        // Add bot response
        this.messages.push({
          text: response.messageText,
          sender: 'bot',
          timestamp: new Date()
        });

        // Persist state
        localStorage.setItem('chatMessages', JSON.stringify(this.messages));

        this.isLoading = false;
      },
      (error) => {
        this.messages.push({
          text: `Error: ${error.message}`,
          sender: 'bot',
          timestamp: new Date()
        });
        this.isLoading = false;
      }
    );
  }

  clearSession() {
    this.chatSessionId = null;
    this.messages = [];
    localStorage.removeItem('chatSessionId');
    localStorage.removeItem('chatMessages');
  }
}
```

---

## 9?? HTTP Request/Response Examples

### Request 1: First Message
```http
POST /api/chat/execute-agent
Content-Type: application/json

{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "userPrompt": "I want to schedule an appointment",
  "chatSessionId": null
}
```

### Response 1
```json
{
  "messageText": "?? I'd be happy to help you schedule an appointment! Let me collect some information from you.\n\nWhat is your full name?",
  "chatSessionId": "660e8400-e29b-41d4-a716-446655440000",
  "success": true,
  "errorMessage": null,
  "embeddedData": {
    "currentField": 0,
    "totalFields": 3,
    "collectedSoFar": {},
    "fieldName": "customerName",
    "fieldPrompt": "What is your full name?"
  }
}
```

### Request 2: Field Response
```http
POST /api/chat/execute-agent
Content-Type: application/json

{
  "datasetId": "550e8400-e29b-41d4-a716-446655440000",
  "userPrompt": "John Smith",
  "chatSessionId": "660e8400-e29b-41d4-a716-446655440000"
}
```

### Response 2
```json
{
  "messageText": "Great, John! What is your email address?",
  "chatSessionId": "660e8400-e29b-41d4-a716-446655440000",
  "success": true,
  "embeddedData": {
    "currentField": 1,
    "totalFields": 3,
    "collectedSoFar": {
      "customerName": "John Smith"
    },
    "fieldName": "customerEmail",
    "fieldPrompt": "What is your email address?"
  }
}
```

---

## ?? Summary Table

| Aspect | Frontend | Backend | Storage |
|--------|----------|---------|---------|
| **ChatSessionId** | Store & pass | Create/load | Database |
| **User messages** | Collect & display | Process | In-memory |
| **Field state** | Display only | Track & update | ChatSession |
| **Collected fields** | Optional display | Store in JSON | ChatSession.AppointmentNotes |
| **Current field** | Optional UI indicator | Determine automatically | Inferred from state |
| **Session persistence** | localStorage | Database | Both |

---

## ? Checklist: What Frontend Must Do

- [ ] Create request object with `datasetId`, `userPrompt`, `chatSessionId`
- [ ] Store `chatSessionId` from first response
- [ ] Pass `chatSessionId` on all subsequent requests
- [ ] Persist `chatSessionId` to localStorage
- [ ] Display `messageText` to user
- [ ] Add user input to message history
- [ ] Add bot response to message history
- [ ] Handle errors gracefully
- [ ] Optionally display `embeddedData` metadata
- [ ] Optionally restore session on page load

---

## ? Checklist: What Backend Does (Already Implemented)

- [x] Load or create ChatSession
- [x] Build context from ChatSession
- [x] Evaluate routing logic
- [x] Track active path
- [x] Load field definitions
- [x] Get current uncollected field
- [x] Validate user input
- [x] Store collected field in JSON
- [x] Save updated ChatSession to database
- [x] Return response with metadata

---

## ?? Key Takeaways

1. **ChatSession is NOT in HTTP headers** - it's passed in request body and stored in database
2. **Frontend stores the SessionId** - backend looks it up from database
3. **Backend knows the field automatically** - from previous collected state, no need to tell it
4. **User response is matched by position** - first response ? first field, second ? second field, etc.
5. **Everything persists** - ChatSession saved after each turn, frontend stores SessionId for resume

**The system is stateful and backend-driven!** Frontend just needs to pass SessionId and messages will automatically route correctly.

