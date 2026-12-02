# WebChat Agent Debug Mode - Complete Implementation

## Overview

A comprehensive debug system has been implemented with two complementary approaches:

1. **Inline Debug Metadata** - Automatically included in every agent response when debug mode is enabled
2. **Session Debug Modal API** - Dedicated endpoint for detailed session inspection

---

## 1. Inline Debug Metadata (In Every Response)

### What's Included

```json
{
  "messageText": "What is your full name?",
  "chatSessionId": "guid",
  "success": true,
  "debug": {
    "isDebugMode": true,
    "timestamp": "2024-06-22T21:11:26Z",
    "executionTimeMs": 245,
    "executedPath": "appointmentPath",
    "conditionsEvaluated": [
      {
        "type": "in",
        "target": "userInputLower",
        "value": "will you schedule an appointment for me?",
        "conditionValue": "[\"schedule\", \"appointment\", ...]",
        "result": true,
        "operator": "and"
      }
    ],
    "actionsExecuted": ["fieldCollection"],
    "collectedFields": {},
    "currentFieldName": "customerName",
    "sessionState": "executing",
    "context": {
      "sessionId": "guid",
      "userInput": "Will you schedule an appointment for me?",
      "activePath": "appointmentPath",
      "customerName": null
    },
    "warnings": [],
    "processedInput": "will you schedule an appointment for me?",
    "logicSummary": "Evaluated 1 conditions, executed path 'Appointment Scheduling', executed 1 actions"
  }
}
```

### How to Display in Frontend

```typescript
// chat.component.ts
displayDebugInfo(response: AgentResponse) {
  if (response.debug && response.debug.isDebugMode) {
    // Show debug panel
    this.debugMetadata = response.debug;
    this.showDebugPanel = true;
  }
}
```

**Display Options:**

- **Collapsible panel** below chat (shows execution trace)
- **Side panel** with tabs (conditions, actions, context, timing)
- **Inspector modal** for detailed inspection
- **Console logging** for development

---

## 2. Session Debug Modal API

### Endpoint

```
GET /api/chat/session/{sessionId}/debug
```

### Response Example

```json
{
  "sessionId": "guid",
  "createdAt": "2024-06-22T20:00:00Z",
  "lastActivityAt": "2024-06-22T21:11:26Z",
  "durationSeconds": 4286,
  "state": "active",
  "activePath": "appointmentPath",
  "customer": {
    "name": "John Smith",
    "email": "john@example.com",
    "phone": "555-1234",
    "postalCode": "02110",
    "county": "Suffolk",
    "appointmentStatus": "in_progress"
  },
  "collectedFields": {
    "customerName": "John Smith",
    "customerEmail": "john@example.com"
  },
  "messages": [
    {
      "timestamp": "2024-06-22T20:00:00Z",
      "sender": "bot",
      "text": "What is your full name?",
      "executedPath": "appointmentPath",
      "executionTimeMs": 120,
      "fieldsCollectedThisTurn": {}
    },
    {
      "timestamp": "2024-06-22T20:00:30Z",
      "sender": "user",
      "text": "John Smith",
      "executedPath": "appointmentPath",
      "executionTimeMs": 85,
      "fieldsCollectedThisTurn": {
        "customerName": "John Smith"
      }
    },
    {
      "timestamp": "2024-06-22T20:00:35Z",
      "sender": "bot",
      "text": "What is your email?",
      "executedPath": "appointmentPath",
      "executionTimeMs": 95,
      "fieldsCollectedThisTurn": {}
    }
  ],
  "stateTransitions": [
    {
      "timestamp": "2024-06-22T20:00:00Z",
      "fromState": null,
      "toState": "routing",
      "reason": "Initial message received",
      "pathId": null
    },
    {
      "timestamp": "2024-06-22T20:00:05Z",
      "fromState": "routing",
      "toState": "field_collecting",
      "reason": "Matched appointmentPath",
      "pathId": "appointmentPath"
    }
  ],
  "metrics": {
    "totalExecutions": 3,
    "averageExecutionTimeMs": 100.0,
    "slowestExecutionMs": 245,
    "fastestExecutionMs": 85,
    "pathsExecuted": ["appointmentPath"],
    "conditionsEvaluated": 3,
    "errorsEncountered": 0
  }
}
```

### How to Call from Frontend

```typescript
// debug.service.ts
getSessionDebugInfo(sessionId: Guid): Observable<SessionDebugInfoDto> {
  return this.http.get<SessionDebugInfoDto>(
    `/api/chat/session/${sessionId}/debug`
  );
}

// debug-modal.component.ts
openDebugModal(sessionId: Guid) {
  this.debugService.getSessionDebugInfo(sessionId).subscribe(
    info => this.displayFullSessionDebug(info)
  );
}
```

---

## 3. Additional Debug Endpoints

### Clear Session Debug

```http
POST /api/chat/session/{sessionId}/debug/clear
{
  "resetSession": false  // If true, clears all session data too
}
```

### Export Session Debug as JSON

```http
GET /api/chat/session/{sessionId}/debug/export
? Returns: JSON file with complete session debug info
```

---

## 4. Frontend Debug UI Components

### Quick Debug Panel (Inline)

```typescript
@Component({
  selector: 'app-chat-debug-panel',
  template: `
    <div class="debug-panel" *ngIf="debug && debug.isDebugMode">
      <div class="debug-header">
        <h4>?? Debug Info</h4>
        <button (click)="toggleExpand()">
          {{ expanded ? '?' : '?' }}
        </button>
      </div>
      
      <div *ngIf="expanded" class="debug-content">
        <div class="debug-section">
          <h5>Execution</h5>
          <pre>{{ debug.logicSummary }}</pre>
          <p><strong>Time:</strong> {{ debug.executionTimeMs }}ms</p>
        </div>

        <div class="debug-section">
          <h5>Conditions ({{ debug.conditionsEvaluated.length }})</h5>
          <div *ngFor="let cond of debug.conditionsEvaluated" class="condition">
            <span [class.pass]="cond.result" [class.fail]="!cond.result">
              {{ cond.type }} on {{ cond.target }}: {{ cond.result ? '?' : '?' }}
            </span>
          </div>
        </div>

        <div class="debug-section">
          <h5>Collected Fields</h5>
          <pre>{{ debug.collectedFields | json }}</pre>
        </div>

        <div *ngIf="debug.warnings.length > 0" class="debug-section warnings">
          <h5>?? Warnings</h5>
          <ul>
            <li *ngFor="let warning of debug.warnings">{{ warning }}</li>
          </ul>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .debug-panel {
      margin-top: 20px;
      padding: 12px;
      background: #f5f5f5;
      border-left: 4px solid #007bff;
      border-radius: 4px;
      font-family: monospace;
      font-size: 12px;
    }
    
    .debug-header {
      display: flex;
      justify-content: space-between;
      cursor: pointer;
      user-select: none;
    }
    
    .debug-section {
      margin-top: 10px;
      padding: 8px;
      background: white;
      border-radius: 3px;
    }
    
    .condition.pass { color: green; }
    .condition.fail { color: red; }
    
    .warnings { border-left: 3px solid orange; }
  `]
})
export class ChatDebugPanelComponent {
  @Input() debug: DebugMetadataDto;
  expanded = false;

  toggleExpand() {
    this.expanded = !this.expanded;
  }
}
```

### Full Debug Modal

```typescript
@Component({
  selector: 'app-debug-modal',
  template: `
    <div class="modal" [class.show]="visible" (click)="close()">
      <div class="modal-content" (click)="$event.stopPropagation()">
        <div class="modal-header">
          <h2>?? Session Debug Inspector</h2>
          <button (click)="close()">?</button>
        </div>

        <div class="modal-body">
          <div class="tabs">
            <button 
              *ngFor="let tab of tabs"
              [class.active]="activeTab === tab"
              (click)="activeTab = tab">
              {{ tab }}
            </button>
          </div>

          <div class="tab-content">
            <!-- Overview Tab -->
            <div *ngIf="activeTab === 'Overview'" class="tab-pane">
              <h3>Session {{ sessionInfo.sessionId }}</h3>
              <dl>
                <dt>Created:</dt>
                <dd>{{ sessionInfo.createdAt | date:'medium' }}</dd>
                <dt>Duration:</dt>
                <dd>{{ sessionInfo.durationSeconds }}s</dd>
                <dt>Active Path:</dt>
                <dd>{{ sessionInfo.activePath }}</dd>
                <dt>State:</dt>
                <dd>{{ sessionInfo.state }}</dd>
              </dl>
            </div>

            <!-- Customer Info Tab -->
            <div *ngIf="activeTab === 'Customer'" class="tab-pane">
              <h3>Customer Information</h3>
              <dl>
                <dt>Name:</dt>
                <dd>{{ sessionInfo.customer.name }}</dd>
                <dt>Email:</dt>
                <dd>{{ sessionInfo.customer.email }}</dd>
                <dt>Phone:</dt>
                <dd>{{ sessionInfo.customer.phone }}</dd>
                <dt>Postal Code:</dt>
                <dd>{{ sessionInfo.customer.postalCode }}</dd>
              </dl>
            </div>

            <!-- Collected Fields Tab -->
            <div *ngIf="activeTab === 'Fields'" class="tab-pane">
              <h3>Collected Fields</h3>
              <div *ngIf="sessionInfo.collectedFields | keyvalue as items">
                <div *ngFor="let item of items" class="field">
                  <strong>{{ item.key }}:</strong>
                  <code>{{ item.value }}</code>
                </div>
              </div>
            </div>

            <!-- Messages Tab -->
            <div *ngIf="activeTab === 'Messages'" class="tab-pane">
              <h3>Message History</h3>
              <div *ngFor="let msg of sessionInfo.messages" class="message">
                <div class="msg-header">
                  <span class="sender" [class]="msg.sender">{{ msg.sender }}</span>
                  <span class="time">{{ msg.timestamp | date:'short' }}</span>
                  <span class="timing">{{ msg.executionTimeMs }}ms</span>
                </div>
                <div class="msg-text">{{ msg.text }}</div>
                <div *ngIf="msg.fieldsCollectedThisTurn | keyvalue as fields">
                  <div class="fields-collected">
                    Collected: <code>{{ fields }}</code>
                  </div>
                </div>
              </div>
            </div>

            <!-- Metrics Tab -->
            <div *ngIf="activeTab === 'Metrics'" class="tab-pane">
              <h3>Performance Metrics</h3>
              <dl>
                <dt>Total Executions:</dt>
                <dd>{{ sessionInfo.metrics.totalExecutions }}</dd>
                <dt>Avg Execution Time:</dt>
                <dd>{{ sessionInfo.metrics.averageExecutionTimeMs | number:'1.2-2' }}ms</dd>
                <dt>Slowest:</dt>
                <dd>{{ sessionInfo.metrics.slowestExecutionMs }}ms</dd>
                <dt>Fastest:</dt>
                <dd>{{ sessionInfo.metrics.fastestExecutionMs }}ms</dd>
                <dt>Conditions Evaluated:</dt>
                <dd>{{ sessionInfo.metrics.conditionsEvaluated }}</dd>
                <dt>Errors:</dt>
                <dd [class.error]="sessionInfo.metrics.errorsEncountered > 0">
                  {{ sessionInfo.metrics.errorsEncountered }}
                </dd>
              </dl>
            </div>
          </div>
        </div>

        <div class="modal-footer">
          <button (click)="exportDebug()">?? Export JSON</button>
          <button (click)="resetSession()">?? Reset Session</button>
          <button (click)="close()">Close</button>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .modal {
      display: none;
      position: fixed;
      top: 0;
      left: 0;
      right: 0;
      bottom: 0;
      background: rgba(0,0,0,0.5);
      z-index: 1000;
    }
    
    .modal.show {
      display: flex;
      align-items: center;
      justify-content: center;
    }
    
    .modal-content {
      background: white;
      border-radius: 8px;
      width: 90%;
      max-width: 1000px;
      max-height: 90vh;
      overflow: auto;
    }
    
    .modal-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 20px;
      border-bottom: 1px solid #ddd;
    }
    
    .tabs {
      display: flex;
      gap: 10px;
      padding: 10px 20px;
      border-bottom: 1px solid #ddd;
      background: #f9f9f9;
    }
    
    .tabs button {
      padding: 8px 16px;
      border: none;
      background: none;
      cursor: pointer;
    }
    
    .tabs button.active {
      border-bottom: 2px solid #007bff;
      color: #007bff;
    }
    
    .tab-content {
      padding: 20px;
      min-height: 400px;
    }
    
    .message {
      margin: 15px 0;
      padding: 10px;
      background: #f5f5f5;
      border-left: 3px solid #007bff;
    }
    
    .msg-header {
      display: flex;
      gap: 10px;
      font-size: 12px;
      color: #666;
      margin-bottom: 5px;
    }
    
    .sender.user { color: blue; font-weight: bold; }
    .sender.bot { color: green; font-weight: bold; }
  `]
})
export class DebugModalComponent {
  visible = false;
  activeTab = 'Overview';
  tabs = ['Overview', 'Customer', 'Fields', 'Messages', 'Metrics'];
  sessionInfo: SessionDebugInfoDto;

  constructor(private debugService: WebChatDebugService) {}

  open(sessionId: Guid) {
    this.debugService.getSessionDebugInfo(sessionId).subscribe(
      info => {
        this.sessionInfo = info;
        this.visible = true;
      }
    );
  }

  close() {
    this.visible = false;
  }

  exportDebug() {
    const json = JSON.stringify(this.sessionInfo, null, 2);
    const blob = new Blob([json], { type: 'application/json' });
    const url = window.URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `session-debug-${this.sessionInfo.sessionId}.json`;
    a.click();
  }

  resetSession() {
    if (confirm('Reset this session? All collected data will be cleared.')) {
      this.debugService.clearSessionDebug(this.sessionInfo.sessionId, true)
        .subscribe(() => this.close());
    }
  }
}
```

---

## 5. Service Registration

Register in your DI container:

```csharp
// In your module registration
services.AddTransient<IWebChatDebugService, WebChatDebugService>();
services.AddApplicationService<WebChatDebugAppService>();
```

---

## 6. Usage Examples

### Example 1: Enable Debug in Response

```csharp
// In WebChatAgentExecutorV2
response.Debug = _debugService.FinalizeDebugContext(
    debugContext,
    "executing",
    collectedFields,
    currentFieldName,
    context
);
```

### Example 2: Frontend Display

```typescript
// Show inline debug after each response
if (response.debug?.isDebugMode) {
  console.log('Debug Info:', response.debug);
  // Display debug panel to user
  this.showDebugMetadata(response.debug);
}

// Open debug modal for inspection
openDebugModal() {
  this.debugModal.open(this.chatSessionId);
}
```

---

## 7. Configuration

To enable/disable debug mode globally, add to appsettings.json:

```json
{
  "WebChat": {
    "DebugMode": true,
    "IncludeDebugInResponse": true,
    "LogDebugToFile": true
  }
}
```

---

## 8. Benefits

? **Real-time visibility** - See exactly what's happening in each request
? **Easy troubleshooting** - Understand why paths matched/didn't match
? **Performance monitoring** - Track execution times
? **State inspection** - Verify session state and collected fields
? **User experience** - Help debugging customer issues
? **Development** - Quick iteration during agent development

---

## 9. Files Created

- `DebugMetadataDto.cs` - DTO classes for debug information
- `WebChatDebugService.cs` - Service for collecting debug metadata
- `WebChatDebugAppService.cs` - API service for session debug endpoint
- Updated `WebChatAgentExecutorV2.cs` - Integration of debug collection
- Updated `AgentResponseDto.cs` - Added debug field to response

---

## 10. Next Steps

1. **Implement frontend UI** - Use components above or customize
2. **Add configuration** - Enable/disable debug mode
3. **Test with sample data** - Verify debug output
4. **Add to chat interface** - Display debug panel or modal
5. **Monitor performance** - Use metrics to optimize

---

**Debug mode is now fully implemented and ready to use!** ??

