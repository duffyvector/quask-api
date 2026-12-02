# Angular Data Collection Implementation Guide

## Overview

This guide shows how to implement the **data collection system** in your Angular frontend. The backend DTOs are auto-generated via **NSwag**, so you only need to:

1. Create Angular components for data collection
2. Add validation logic
3. Handle the collection mode detection
4. Send collected data back to backend

## How It Works

### Backend Response Structure (Auto-generated via NSwag)

When backend returns data collection response:

```typescript
interface WebChatAgentResponseDto {
  success: boolean;
  userPrompt: string;
  messageText: string;
  suggestedFollowUps: string[];
  embeddedData: any[]; // Contains collection metadata
}

// When embeddedData contains:
{
  collectionMode: "active",
  currentField: "customerName",
  allFields: CollectionFieldDto[],
  executedPath: string
}
```

### Collection Field DTO (Auto-generated)

```typescript
interface CollectionFieldDto {
  fieldName: string;
  displayName: string;
  prompt: string;
  dataType: string; // "string", "email", "phone", "date"
  validation: FieldValidationDto;
}

interface FieldValidationDto {
  required?: boolean;
  minLength?: number;
  maxLength?: number;
  pattern?: string;
  allowedValues?: string[];
  minDate?: string;
  maxDate?: string;
}
```

## Step 1: Create Data Collection Service

Create a new Angular service to manage collection state:

```typescript
// src/app/services/data-collection.service.ts

import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class DataCollectionService {
  private collectionState$ = new BehaviorSubject<DataCollectionState | null>(null);
  
  currentState$ = this.collectionState$.asObservable();
  
  constructor() {}
  
  /**
   * Detects if response indicates data collection mode
   */
  isCollectionResponse(response: WebChatAgentResponseDto): boolean {
    return response?.embeddedData?.length > 0 &&
           response.embeddedData[0]?.['collectionMode'] === 'active';
  }
  
  /**
   * Extracts collection state from response
   */
  extractCollectionState(response: WebChatAgentResponseDto): DataCollectionState {
    const embeddedData = response.embeddedData[0];
    
    return {
      currentFieldIndex: 0,
      allFields: embeddedData['allFields'] || [],
      collectedValues: {},
      executedPath: embeddedData['executedPath'],
      isComplete: false
    };
  }
  
  /**
   * Initializes collection state
   */
  initializeCollection(state: DataCollectionState): void {
    this.collectionState$.next(state);
  }
  
  /**
   * Gets current field being collected
   */
  getCurrentField(): CollectionFieldDto | null {
    const state = this.collectionState$.value;
    if (!state || state.currentFieldIndex >= state.allFields.length) {
      return null;
    }
    return state.allFields[state.currentFieldIndex];
  }
  
  /**
   * Gets progress message
   */
  getProgressMessage(): string {
    const state = this.collectionState$.value;
    if (!state) return '';
    return `Question ${state.currentFieldIndex + 1} of ${state.allFields.length}`;
  }
  
  /**
   * Validates field value
   */
  validateFieldValue(value: string, field: CollectionFieldDto): { valid: boolean; error?: string } {
    const v = field.validation;
    
    if (v?.required && !value?.trim()) {
      return { valid: false, error: `${field.displayName} is required` };
    }
    
    if (v?.minLength && value.length < v.minLength) {
      return { valid: false, error: `Minimum ${v.minLength} characters required` };
    }
    
    if (v?.maxLength && value.length > v.maxLength) {
      return { valid: false, error: `Maximum ${v.maxLength} characters allowed` };
    }
    
    if (v?.pattern) {
      const regex = new RegExp(v.pattern);
      if (!regex.test(value)) {
        return { valid: false, error: `Invalid ${field.displayName.toLowerCase()} format` };
      }
    }
    
    if (v?.allowedValues?.length > 0 && !v.allowedValues.includes(value)) {
      return { valid: false, error: `Please select: ${v.allowedValues.join(', ')}` };
    }
    
    return { valid: true };
  }
  
  /**
   * Stores field value and advances to next field
   */
  submitFieldValue(value: string): boolean {
    const state = this.collectionState$.value;
    if (!state) return false;
    
    const field = state.allFields[state.currentFieldIndex];
    state.collectedValues[field.fieldName] = value;
    state.currentFieldIndex++;
    
    if (state.currentFieldIndex >= state.allFields.length) {
      state.isComplete = true;
    }
    
    this.collectionState$.next(state);
    return !state.isComplete; // Return true if more fields remain
  }
  
  /**
   * Gets all collected values formatted for backend
   */
  getCollectedData(): { [key: string]: string } {
    return this.collectionState$.value?.collectedValues || {};
  }
  
  /**
   * Formats collected data as message for backend
   */
  formatCollectedDataMessage(): string {
    const data = this.getCollectedData();
    const entries = Object.entries(data)
      .map(([key, value]) => `${key}: ${value}`)
      .join(', ');
    return `[COLLECTED_DATA] ${entries}`;
  }
  
  /**
   * Resets collection state
   */
  reset(): void {
    this.collectionState$.next(null);
  }
}

interface DataCollectionState {
  currentFieldIndex: number;
  allFields: CollectionFieldDto[];
  collectedValues: { [key: string]: string };
  executedPath?: string;
  isComplete: boolean;
}
```

## Step 2: Create Data Collection Component

Create a component to render the collection form:

```typescript
// src/app/components/data-collection-form/data-collection-form.component.ts

import { Component, OnInit, EventEmitter, Output, OnDestroy } from '@angular/core';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { DataCollectionService } from '../../services/data-collection.service';

@Component({
  selector: 'app-data-collection-form',
  templateUrl: './data-collection-form.component.html',
  styleUrls: ['./data-collection-form.component.scss']
})
export class DataCollectionFormComponent implements OnInit, OnDestroy {
  @Output() fieldSubmitted = new EventEmitter<string>();
  @Output() collectionComplete = new EventEmitter<{ [key: string]: string }>();
  
  currentField: CollectionFieldDto | null = null;
  progressMessage: string = '';
  fieldValue: string = '';
  validationError: string | null = null;
  isSubmitting: boolean = false;
  
  private destroy$ = new Subject<void>();
  
  constructor(private dataCollectionService: DataCollectionService) {}
  
  ngOnInit(): void {
    this.dataCollectionService.currentState$
      .pipe(takeUntil(this.destroy$))
      .subscribe(state => {
        if (state) {
          this.currentField = this.dataCollectionService.getCurrentField();
          this.progressMessage = this.dataCollectionService.getProgressMessage();
        }
      });
  }
  
  /**
   * Handles field value submission
   */
  submitField(): void {
    if (!this.currentField || this.isSubmitting) return;
    
    // Validate
    const validation = this.dataCollectionService.validateFieldValue(
      this.fieldValue,
      this.currentField
    );
    
    if (!validation.valid) {
      this.validationError = validation.error || 'Invalid input';
      return;
    }
    
    this.validationError = null;
    this.isSubmitting = true;
    
    // Submit field value
    this.fieldSubmitted.emit(this.fieldValue);
    
    // Check if more fields remain
    const moreFieldsRemain = this.dataCollectionService.submitFieldValue(this.fieldValue);
    
    if (!moreFieldsRemain) {
      // All fields collected
      const collectedData = this.dataCollectionService.getCollectedData();
      this.collectionComplete.emit(collectedData);
    }
    
    this.fieldValue = ''; // Reset input
    this.isSubmitting = false;
  }
  
  /**
   * Gets button label based on field position
   */
  getButtonLabel(): string {
    const state = this.dataCollectionService['collectionState$'].value;
    if (!state) return 'Next';
    
    const isLastField = state.currentFieldIndex >= state.allFields.length - 1;
    return isLastField ? 'Complete' : 'Next';
  }
  
  /**
   * Handles Enter key to submit
   */
  onKeyDown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !this.isSubmitting) {
      this.submitField();
    }
  }
  
  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
```

### Template

```html
<!-- src/app/components/data-collection-form/data-collection-form.component.html -->

<div *ngIf="currentField" class="data-collection-form">
  <!-- Progress Indicator -->
  <div class="progress-info">
    {{ progressMessage }}
  </div>
  
  <!-- Field Prompt -->
  <div class="field-prompt">
    <p>{{ currentField.prompt }}</p>
  </div>
  
  <!-- Input Field -->
  <div class="field-input" [ngSwitch]="currentField.dataType">
    <!-- String Input -->
    <input
      *ngSwitchCase="'string'"
      type="text"
      [(ngModel)]="fieldValue"
      (keydown)="onKeyDown($event)"
      [maxlength]="currentField.validation?.maxLength"
      placeholder="Enter your response"
      class="form-control"
      [disabled]="isSubmitting"
    />
    
    <!-- Email Input -->
    <input
      *ngSwitchCase="'email'"
      type="email"
      [(ngModel)]="fieldValue"
      (keydown)="onKeyDown($event)"
      placeholder="your@email.com"
      class="form-control"
      [disabled]="isSubmitting"
    />
    
    <!-- Phone Input -->
    <input
      *ngSwitchCase="'phone'"
      type="tel"
      [(ngModel)]="fieldValue"
      (keydown)="onKeyDown($event)"
      placeholder="(123) 456-7890"
      class="form-control"
      [disabled]="isSubmitting"
    />
    
    <!-- Date Input -->
    <input
      *ngSwitchCase="'date'"
      type="date"
      [(ngModel)]="fieldValue"
      (keydown)="onKeyDown($event)"
      [min]="currentField.validation?.minDate === 'today' ? getTodayDate() : ''"
      class="form-control"
      [disabled]="isSubmitting"
    />
    
    <!-- Dropdown Input -->
    <select
      *ngSwitchDefault
      [(ngModel)]="fieldValue"
      (keydown)="onKeyDown($event)"
      class="form-control"
      [disabled]="isSubmitting"
      *ngIf="currentField.validation?.allowedValues?.length > 0"
    >
      <option value="">-- Select {{ currentField.displayName }} --</option>
      <option *ngFor="let option of currentField.validation.allowedValues" [value]="option">
        {{ option }}
      </option>
    </select>
  </div>
  
  <!-- Validation Error -->
  <div *ngIf="validationError" class="text-danger validation-error">
    {{ validationError }}
  </div>
  
  <!-- Submit Button -->
  <button
    (click)="submitField()"
    [disabled]="isSubmitting || !fieldValue"
    class="btn btn-primary mt-3"
  >
    <span *ngIf="!isSubmitting">{{ getButtonLabel() }}</span>
    <span *ngIf="isSubmitting">
      <i class="fas fa-spinner fa-spin"></i> Processing...
    </span>
  </button>
</div>
```

### Styles

```scss
// src/app/components/data-collection-form/data-collection-form.component.scss

.data-collection-form {
  padding: 20px;
  background: #f8f9fa;
  border-radius: 8px;
  margin: 15px 0;
  
  .progress-info {
    font-size: 12px;
    color: #6c757d;
    margin-bottom: 15px;
    font-weight: 500;
  }
  
  .field-prompt {
    margin-bottom: 15px;
    
    p {
      font-size: 16px;
      font-weight: 500;
      color: #212529;
      margin: 0;
    }
  }
  
  .field-input {
    margin-bottom: 15px;
    
    input,
    select {
      width: 100%;
      padding: 10px 12px;
      border: 1px solid #dee2e6;
      border-radius: 4px;
      font-size: 14px;
      transition: border-color 0.15s ease-in-out;
      
      &:focus {
        border-color: #007bff;
        box-shadow: 0 0 0 0.2rem rgba(0, 123, 255, 0.25);
        outline: none;
      }
      
      &:disabled {
        background-color: #e9ecef;
        cursor: not-allowed;
      }
    }
  }
  
  .validation-error {
    font-size: 13px;
    margin-top: 8px;
    padding: 10px;
    background-color: #f8d7da;
    border: 1px solid #f5c6cb;
    border-radius: 4px;
    color: #721c24;
  }
  
  .btn {
    width: 100%;
    padding: 10px 20px;
    font-size: 14px;
    font-weight: 500;
    
    &:disabled {
      opacity: 0.65;
      cursor: not-allowed;
    }
  }
}

@media (max-width: 768px) {
  .data-collection-form {
    padding: 15px;
    
    .field-prompt p {
      font-size: 14px;
    }
  }
}
```

## Step 3: Update Chat Component

Integrate data collection into your existing chat component:

```typescript
// In your chat.component.ts

import { Component, OnInit, OnDestroy } from '@angular/core';
import { Subject } from 'rxjs';
import { takeUntil } from 'rxjs/operators';
import { ChatService } from '../../services/chat.service';
import { DataCollectionService } from '../../services/data-collection.service';

@Component({
  selector: 'app-chat',
  templateUrl: './chat.component.html',
  styleUrls: ['./chat.component.scss']
})
export class ChatComponent implements OnInit, OnDestroy {
  messages: ChatMessage[] = [];
  isCollecting: boolean = false;
  userInput: string = '';
  isLoading: boolean = false;
  
  private destroy$ = new Subject<void>();
  
  constructor(
    private chatService: ChatService,
    private dataCollectionService: DataCollectionService
  ) {}
  
  ngOnInit(): void {
    // Subscribe to collection state changes
    this.dataCollectionService.currentState$
      .pipe(takeUntil(this.destroy$))
      .subscribe(state => {
        this.isCollecting = state !== null;
      });
  }
  
  /**
   * Sends user message to backend
   */
  sendMessage(): void {
    if (!this.userInput.trim() || this.isLoading) return;
    
    this.isLoading = true;
    const prompt = this.userInput;
    this.userInput = '';
    
    // Add user message to chat
    this.messages.push({
      text: prompt,
      isUser: true,
      timestamp: new Date()
    });
    
    // Send to backend
    this.chatService.sendMessage(prompt)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (response: WebChatAgentResponseDto) => {
          // Check if response requires data collection
          if (this.dataCollectionService.isCollectionResponse(response)) {
            // Initialize collection mode
            const state = this.dataCollectionService.extractCollectionState(response);
            this.dataCollectionService.initializeCollection(state);
            
            // Show first field prompt as agent message
            this.messages.push({
              text: response.messageText,
              isUser: false,
              timestamp: new Date()
            });
          } else {
            // Normal response
            this.isCollecting = false;
            this.dataCollectionService.reset();
            
            this.messages.push({
              text: response.messageText,
              isUser: false,
              suggestedFollowUps: response.suggestedFollowUps,
              timestamp: new Date()
            });
          }
          
          this.isLoading = false;
          this.scrollToBottom();
        },
        error: (error) => {
          console.error('Error sending message:', error);
          this.messages.push({
            text: 'Error: Could not process your request. Please try again.',
            isUser: false,
            timestamp: new Date()
          });
          this.isLoading = false;
        }
      });
  }
  
  /**
   * Handles field submission from data collection component
   */
  onFieldSubmitted(value: string): void {
    // Add user's field response to chat
    this.messages.push({
      text: value,
      isUser: true,
      timestamp: new Date()
    });
  }
  
  /**
   * Handles collection completion
   */
  onCollectionComplete(collectedData: { [key: string]: string }): void {
    // Format and send collected data to backend
    const message = this.dataCollectionService.formatCollectedDataMessage();
    
    this.isLoading = true;
    
    this.chatService.sendMessage(message)
      .pipe(takeUntil(this.destroy$))
      .subscribe({
        next: (response: WebChatAgentResponseDto) => {
          // Exit collection mode
          this.isCollecting = false;
          this.dataCollectionService.reset();
          
          // Show appointment confirmation or result
          this.messages.push({
            text: response.messageText,
            isUser: false,
            suggestedFollowUps: response.suggestedFollowUps,
            timestamp: new Date()
          });
          
          this.isLoading = false;
          this.scrollToBottom();
        },
        error: (error) => {
          console.error('Error completing collection:', error);
          this.messages.push({
            text: 'Error: Could not process your appointment. Please try again.',
            isUser: false,
            timestamp: new Date()
          });
          this.isCollecting = false;
          this.dataCollectionService.reset();
          this.isLoading = false;
        }
      });
  }
  
  /**
   * Scrolls chat to bottom
   */
  private scrollToBottom(): void {
    setTimeout(() => {
      const chatContainer = document.querySelector('.chat-messages');
      if (chatContainer) {
        chatContainer.scrollTop = chatContainer.scrollHeight;
      }
    }, 100);
  }
  
  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}

interface ChatMessage {
  text: string;
  isUser: boolean;
  timestamp: Date;
  suggestedFollowUps?: string[];
}
```

### Chat Template

```html
<!-- In your chat.component.html -->

<div class="chat-container">
  <!-- Chat Messages -->
  <div class="chat-messages">
    <div *ngFor="let message of messages" [ngClass]="message.isUser ? 'user-message' : 'agent-message'">
      <div class="message-content">
        {{ message.text }}
      </div>
      <div class="message-time">
        {{ message.timestamp | date:'short' }}
      </div>
    </div>
    
    <!-- Loading Indicator -->
    <div *ngIf="isLoading" class="agent-message loading">
      <div class="message-content">
        <span class="spinner"></span> Thinking...
      </div>
    </div>
  </div>
  
  <!-- Data Collection Form -->
  <app-data-collection-form
    *ngIf="isCollecting"
    (fieldSubmitted)="onFieldSubmitted($event)"
    (collectionComplete)="onCollectionComplete($event)"
  ></app-data-collection-form>
  
  <!-- Chat Input (shown when not collecting) -->
  <div *ngIf="!isCollecting" class="chat-input-area">
    <div class="input-group">
      <input
        type="text"
        [(ngModel)]="userInput"
        (keydown.enter)="sendMessage()"
        placeholder="Ask about scheduling an appointment..."
        class="form-control"
        [disabled]="isLoading"
      />
      <button
        (click)="sendMessage()"
        [disabled]="isLoading || !userInput.trim()"
        class="btn btn-primary"
      >
        <span *ngIf="!isLoading">Send</span>
        <span *ngIf="isLoading"><i class="fas fa-spinner fa-spin"></i></span>
      </button>
    </div>
  </div>
</div>
```

## Step 4: Module Imports

Add to your module:

```typescript
// In your app.module.ts or chat.module.ts

import { DataCollectionFormComponent } from './components/data-collection-form/data-collection-form.component';
import { DataCollectionService } from './services/data-collection.service';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';

@NgModule({
  declarations: [
    DataCollectionFormComponent,
    ChatComponent
  ],
  imports: [
    CommonModule,
    FormsModule
  ],
  providers: [
    DataCollectionService
  ]
})
export class ChatModule { }
```

## Step 5: Run NSwag

After backend changes, regenerate DTOs:

```bash
# In your Angular project directory
nswag run nswag.json
```

This will update:
- `CollectionFieldDto`
- `FieldValidationDto`
- `WebChatAgentResponseDto`
- And all related services

## Testing

Test the complete flow:

1. **In chat**: Type "Can you help me schedule an appointment?"
2. **Verify**: System shows "Question 1 of 6: What is your full name?"
3. **Enter**: "John Smith"
4. **Verify**: Auto-advances to next field
5. **Repeat**: For all 6 fields
6. **Verify**: Shows appointment confirmation

## CSS Styling

Add to your global styles or component styles:

```scss
.chat-container {
  display: flex;
  flex-direction: column;
  height: 100%;
  max-width: 800px;
  margin: 0 auto;
}

.chat-messages {
  flex: 1;
  overflow-y: auto;
  padding: 20px;
  background: #f5f5f5;
  display: flex;
  flex-direction: column;
  gap: 10px;
}

.user-message {
  align-self: flex-end;
  max-width: 70%;
  
  .message-content {
    background: #007bff;
    color: white;
    padding: 12px 16px;
    border-radius: 8px;
    border-bottom-right-radius: 2px;
  }
}

.agent-message {
  align-self: flex-start;
  max-width: 70%;
  
  .message-content {
    background: white;
    color: #212529;
    padding: 12px 16px;
    border-radius: 8px;
    border: 1px solid #dee2e6;
    border-bottom-left-radius: 2px;
  }
}

.chat-input-area {
  padding: 20px;
  background: white;
  border-top: 1px solid #dee2e6;
  
  .input-group {
    display: flex;
    gap: 10px;
    
    input {
      flex: 1;
    }
  }
}

@media (max-width: 768px) {
  .user-message,
  .agent-message {
    max-width: 85%;
  }
}
```

## Common Issues & Solutions

### Issue: NSwag DTOs not updated
**Solution**: 
```bash
nswag run nswag.json
# Restart Angular dev server
```

### Issue: Collection mode not triggering
**Solution**: Check backend returns `embeddedData[0].collectionMode === "active"`

### Issue: Fields not validating
**Solution**: Verify field has `validation` property with rules defined

### Issue: Data not sent to backend correctly
**Solution**: Ensure message format is `[COLLECTED_DATA] key1: value1, key2: value2`

## Next Steps

1. Copy the service code above
2. Create the component
3. Update your chat component
4. Run NSwag to update DTOs
5. Test the complete flow
6. Deploy!

