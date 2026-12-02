# Frontend Data Collection Flow Guide

## Overview

This guide explains how to implement the **progressive data collection** feature in your Razor Pages frontend. When a user triggers a path that requires data collection (like appointment scheduling), the system will ask for information one field at a time.

## How It Works

### Flow Diagram

```
User asks: "Can you help me schedule an appointment?"
        ?
Backend evaluates logic paths
        ?
Finds "appointmentScheduling" path with required fields
        ?
Returns response with collectionMode = "active"
        ?
Frontend shows first field prompt: "What is your full name?"
        ?
User enters: "John Smith"
        ?
Frontend validates against field rules
        ?
Frontend sends collected value back to agent
        ?
Backend marks field as collected
        ?
Frontend shows next field prompt: "What is your email address?"
        ?
(Repeat until all fields collected)
        ?
Backend creates appointment/performs action
```

## Response Structure

### When Data Collection is Active

The backend returns a response with this structure:

```json
{
  "success": true,
  "userPrompt": "Can you help me schedule an appointment?",
  "messageText": "What is your full name?",
  "suggestedFollowUps": ["Tell me more", "Next steps?"],
  "embeddedData": [
    {
      "collectionMode": "active",
      "currentField": "customerName",
      "allFields": [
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
        },
        // ... more fields ...
      ],
      "executedPath": "You are an appointment scheduling specialist..."
    }
  ]
}
```

### When Data Collection is Complete

Once all fields are collected, the backend processes the action and returns:

```json
{
  "success": true,
  "userPrompt": "My details: John Smith, john@example.com, ...",
  "messageText": "Perfect! Your appointment has been scheduled for [date] at [time]. We'll send a confirmation email to john@example.com.",
  "suggestedFollowUps": [
    "Is there anything specific you'd like us to focus on?",
    "Do you have any accessibility requirements?"
  ],
  "embeddedData": null
}
```

## Frontend Implementation

### 1. Detect Collection Mode

In your chat component, check the response for collection mode:

```typescript
// In your chat service or component
function handleChatResponse(response: any) {
  // Check if data collection is active
  if (response.embeddedData && response.embeddedData.length > 0) {
    const collectionData = response.embeddedData[0];
    
    if (collectionData.collectionMode === "active") {
      // Show data collection UI
      showDataCollectionForm(collectionData);
      return;
    }
  }
  
  // Otherwise, show normal chat message
  displayChatMessage(response.messageText);
}
```

### 2. Display Collection Form

Create a reusable component for field collection:

```typescript
interface CollectionFieldConfig {
  fieldName: string;
  displayName: string;
  prompt: string;
  dataType: string; // "string", "email", "phone", "date"
  validation: {
    required?: boolean;
    minLength?: number;
    maxLength?: number;
    pattern?: string;
    allowedValues?: string[];
    minDate?: string; // "today", "-7days", "+90days"
    maxDate?: string;
  };
}

interface CollectionState {
  currentFieldIndex: number;
  allFields: CollectionFieldConfig[];
  collectedValues: { [fieldName: string]: string };
  currentField: CollectionFieldConfig;
}

class DataCollectionComponent {
  state: CollectionState;
  
  constructor(fields: CollectionFieldConfig[]) {
    this.state = {
      currentFieldIndex: 0,
      allFields: fields,
      collectedValues: {},
      currentField: fields[0]
    };
  }
  
  getCurrentFieldPrompt(): string {
    return this.state.currentField.prompt;
  }
  
  getProgressMessage(): string {
    const current = this.state.currentFieldIndex + 1;
    const total = this.state.allFields.length;
    return `Question ${current} of ${total}`;
  }
}
```

### 3. Validate Field Input

Implement validation based on field configuration:

```typescript
function validateFieldValue(
  value: string,
  field: CollectionFieldConfig
): { isValid: boolean; errorMessage?: string } {
  const validation = field.validation;
  
  // Check required
  if (validation.required && !value?.trim()) {
    return {
      isValid: false,
      errorMessage: `${field.displayName} is required`
    };
  }
  
  // Check min length
  if (validation.minLength && value.length < validation.minLength) {
    return {
      isValid: false,
      errorMessage: `Please provide at least ${validation.minLength} characters`
    };
  }
  
  // Check max length
  if (validation.maxLength && value.length > validation.maxLength) {
    return {
      isValid: false,
      errorMessage: `Please keep it under ${validation.maxLength} characters`
    };
  }
  
  // Check regex pattern
  if (validation.pattern) {
    const regex = new RegExp(validation.pattern);
    if (!regex.test(value)) {
      return {
        isValid: false,
        errorMessage: `Please provide a valid ${field.displayName.toLowerCase()}`
      };
    }
  }
  
  // Check allowed values
  if (validation.allowedValues && validation.allowedValues.length > 0) {
    if (!validation.allowedValues.includes(value)) {
      return {
        isValid: false,
        errorMessage: `Please choose from: ${validation.allowedValues.join(", ")}`
      };
    }
  }
  
  // Check date constraints
  if (field.dataType === "date") {
    const dateValue = new Date(value);
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    
    if (validation.minDate === "today" && dateValue < today) {
      return {
        isValid: false,
        errorMessage: "Please select today or a future date"
      };
    }
    
    if (validation.maxDate) {
      const maxDate = calculateDateOffset(today, validation.maxDate);
      if (dateValue > maxDate) {
        return {
          isValid: false,
          errorMessage: `Please select a date within the allowed range`
        };
      }
    }
  }
  
  return { isValid: true };
}

function calculateDateOffset(baseDate: Date, offset: string): Date {
  const result = new Date(baseDate);
  
  if (offset === "today") return result;
  
  const match = offset.match(/([+-])(\d+)days?/);
  if (match) {
    const sign = match[1] === "+" ? 1 : -1;
    const days = parseInt(match[2]);
    result.setDate(result.getDate() + sign * days);
  }
  
  return result;
}
```

### 4. Handle Field Submission

When user submits a field value:

```typescript
async function submitFieldValue(value: string): Promise<void> {
  const field = this.state.currentField;
  
  // Validate
  const validation = validateFieldValue(value, field);
  if (!validation.isValid) {
    showErrorMessage(validation.errorMessage);
    return;
  }
  
  // Store collected value
  this.state.collectedValues[field.fieldName] = value;
  
  // Move to next field or complete
  if (this.state.currentFieldIndex < this.state.allFields.length - 1) {
    // Show next field
    this.state.currentFieldIndex++;
    this.state.currentField = this.state.allFields[this.state.currentFieldIndex];
    
    // Display next prompt
    displayNextFieldPrompt(this.state.currentField.prompt);
  } else {
    // All fields collected, send back to agent
    await completeDataCollection();
  }
}

async function completeDataCollection(): Promise<void> {
  const collectedData = this.state.collectedValues;
  
  // Format as user message for the agent
  const userMessage = formatCollectedDataAsMessage(collectedData);
  
  // Send back to agent with indication that data is collected
  const response = await chatService.sendMessage(userMessage, {
    isDataCollection: true,
    collectedFields: collectedData
  });
  
  // Continue with normal chat flow
  handleChatResponse(response);
}

function formatCollectedDataAsMessage(data: { [key: string]: string }): string {
  const entries = Object.entries(data)
    .map(([key, value]) => `${key}: ${value}`)
    .join(", ");
  
  return `My details: ${entries}`;
}
```

### 5. Render Input Based on Data Type

Create appropriate input controls for different field types:

```typescript
function renderFieldInput(field: CollectionFieldConfig): HTMLElement {
  const container = document.createElement("div");
  container.className = "field-input-container";
  
  let input: HTMLInputElement | HTMLSelectElement;
  
  switch (field.dataType) {
    case "email":
      input = document.createElement("input");
      input.type = "email";
      input.placeholder = "your@email.com";
      break;
      
    case "phone":
      input = document.createElement("input");
      input.type = "tel";
      input.placeholder = "(123) 456-7890";
      break;
      
    case "date":
      input = document.createElement("input");
      input.type = "date";
      if (field.validation?.minDate === "today") {
        input.min = new Date().toISOString().split("T")[0];
      }
      break;
      
    case "string":
    default:
      // Check if there are allowed values (dropdown)
      if (field.validation?.allowedValues && field.validation.allowedValues.length > 0) {
        input = document.createElement("select");
        input.innerHTML = `
          <option value="">-- Select ${field.displayName} --</option>
          ${field.validation.allowedValues
            .map(v => `<option value="${v}">${v}</option>`)
            .join("")}
        `;
      } else {
        input = document.createElement("input");
        input.type = "text";
        if (field.validation?.maxLength) {
          input.maxLength = field.validation.maxLength;
        }
      }
  }
  
  input.name = field.fieldName;
  input.required = field.validation?.required ?? false;
  input.className = "form-control";
  
  container.appendChild(input);
  return container;
}
```

## Razor Pages Example

If you're using Razor Pages with server-side rendering:

### ViewModel

```csharp
public class ChatViewModel
{
    public string MessageText { get; set; }
    public bool IsCollecting { get; set; }
    public List<CollectionField> CurrentFields { get; set; }
    public int FieldIndex { get; set; }
    public Dictionary<string, string> CollectedValues { get; set; }
    public CollectionField CurrentField => 
        IsCollecting && CurrentFields?.Count > FieldIndex 
            ? CurrentFields[FieldIndex] 
            : null;
}

public class CollectionField
{
    public string FieldName { get; set; }
    public string DisplayName { get; set; }
    public string Prompt { get; set; }
    public string DataType { get; set; }
    public FieldValidation Validation { get; set; }
}

public class FieldValidation
{
    public bool Required { get; set; }
    public int? MinLength { get; set; }
    public int? MaxLength { get; set; }
    public string Pattern { get; set; }
    public List<string> AllowedValues { get; set; }
}
```

### Page Model (OnPost)

```csharp
[HttpPost]
public async Task<IActionResult> OnPostSendMessageAsync(
    string userInput, 
    bool isDataCollection = false, 
    string collectedFieldsJson = null)
{
    try
    {
        // If this is data collection submission, format the message
        string promptToSend = userInput;
        if (isDataCollection && !string.IsNullOrEmpty(collectedFieldsJson))
        {
            // Include indication that this is collected data
            promptToSend = $"[COLLECTED_DATA] {userInput}";
        }
        
        // Send to agent
        var response = await _agentService.ExecuteAsync(
            _currentDataset, 
            promptToSend);
        
        // Check if response requires data collection
        if (response is WebChatAgentResponseDto chatResponse && 
            chatResponse.EmbeddedData?.Count > 0)
        {
            var collectionData = JsonSerializer.Deserialize<CollectionData>(
                JsonSerializer.Serialize(chatResponse.EmbeddedData[0]));
            
            if (collectionData?.CollectionMode == "active")
            {
                // Build view model for data collection
                Model.IsCollecting = true;
                Model.CurrentFields = MapToCollectionFields(collectionData.AllFields);
                Model.FieldIndex = 0;
                Model.CollectedValues = new Dictionary<string, string>();
                Model.MessageText = chatResponse.MessageText;
                
                return Page();
            }
        }
        
        // Normal response, show in chat
        Model.IsCollecting = false;
        Model.MessageText = response.MessageText;
        
        return Page();
    }
    catch (Exception ex)
    {
        Logger.Error($"Error sending message: {ex.Message}", ex);
        throw;
    }
}

private List<CollectionField> MapToCollectionFields(List<object> fields)
{
    // Map from dynamic objects to strongly-typed CollectionField objects
    var result = new List<CollectionField>();
    foreach (var field in fields)
    {
        var fieldDict = (field as JsonElement?)?.Deserialize<Dictionary<string, object>>();
        if (fieldDict != null)
        {
            result.Add(new CollectionField
            {
                FieldName = fieldDict["fieldName"]?.ToString(),
                DisplayName = fieldDict["displayName"]?.ToString(),
                Prompt = fieldDict["prompt"]?.ToString(),
                DataType = fieldDict["dataType"]?.ToString(),
                Validation = MapValidation(fieldDict["validation"])
            });
        }
    }
    return result;
}

private FieldValidation MapValidation(object validationObj)
{
    var dict = (validationObj as JsonElement?)?.Deserialize<Dictionary<string, object>>();
    return new FieldValidation
    {
        Required = (dict?["required"] as bool?) ?? false,
        MinLength = (dict?["minLength"] as int?),
        MaxLength = (dict?["maxLength"] as int?),
        Pattern = dict?["pattern"]?.ToString(),
        AllowedValues = dict?["allowedValues"] as List<string>
    };
}
```

### Razor Page (.cshtml)

```html
@page
@model ChatViewModel

<!-- Chat Messages -->
<div id="chat-messages" class="chat-container">
    @foreach (var msg in Model.ChatHistory)
    {
        <div class="message @msg.IsUser ? "user-message" : "agent-message"">
            @msg.Text
        </div>
    }
</div>

<!-- Data Collection Form -->
@if (Model.IsCollecting && Model.CurrentField != null)
{
    <div id="data-collection-form" class="data-collection-container">
        <div class="progress-indicator">
            Question @(Model.FieldIndex + 1) of @Model.CurrentFields.Count
        </div>
        
        <div class="field-prompt">
            <p>@Model.CurrentField.Prompt</p>
        </div>
        
        <form method="post" asp-page-handler="SendMessage" id="field-form">
            <input type="hidden" name="isDataCollection" value="true" />
            <input type="hidden" name="collectedFieldsJson" id="collectedFieldsJson" />
            
            <!-- Render input based on data type -->
            @switch (Model.CurrentField.DataType)
            {
                case "email":
                    <input type="email" 
                           name="userInput" 
                           placeholder="your@email.com"
                           required
                           class="form-control" />
                    break;
                    
                case "phone":
                    <input type="tel" 
                           name="userInput" 
                           placeholder="(123) 456-7890"
                           required
                           class="form-control" />
                    break;
                    
                case "date":
                    <input type="date" 
                           name="userInput" 
                           required
                           class="form-control"
                           @if (Model.CurrentField.Validation?.Required ?? false)
                           {
                               <text> min="@DateTime.Today.ToString("yyyy-MM-dd")"</text>
                           } />
                    break;
                    
                default:
                    @if (Model.CurrentField.Validation?.AllowedValues?.Count > 0)
                    {
                        <select name="userInput" required class="form-control">
                            <option value="">-- Select @Model.CurrentField.DisplayName --</option>
                            @foreach (var option in Model.CurrentField.Validation.AllowedValues)
                            {
                                <option value="@option">@option</option>
                            }
                        </select>
                    }
                    else
                    {
                        <input type="text" 
                               name="userInput" 
                               required
                               class="form-control"
                               @if (Model.CurrentField.Validation?.MaxLength.HasValue ?? false)
                               {
                                   <text> maxlength="@Model.CurrentField.Validation.MaxLength"</text>
                               } />
                    }
                    break;
            }
            
            <button type="submit" class="btn btn-primary">
                @if (Model.FieldIndex < Model.CurrentFields.Count - 1)
                {
                    <text>Next</text>
                }
                else
                {
                    <text>Complete</text>
                }
            </button>
        </form>
        
        <!-- Validation Messages -->
        <div id="validation-message" class="text-danger"></div>
    </div>
}
else
{
    <!-- Normal Chat Input -->
    <div id="chat-input-form" class="chat-input-container">
        <form method="post" asp-page-handler="SendMessage">
            <div class="input-group">
                <input type="text" 
                       name="userInput" 
                       class="form-control" 
                       placeholder="Type your message..."
                       required />
                <button type="submit" class="btn btn-primary">Send</button>
            </div>
        </form>
    </div>
}
```

## Client-Side Validation

Add JavaScript validation before form submission:

```javascript
document.getElementById("field-form")?.addEventListener("submit", function(e) {
    e.preventDefault();
    
    const input = this.userInput.value;
    const validation = validateField(input, currentFieldConfig);
    
    if (!validation.isValid) {
        document.getElementById("validation-message").textContent = 
            validation.errorMessage;
        return;
    }
    
    // Store collected value
    collectedValues[currentFieldConfig.fieldName] = input;
    
    // Update hidden field for server
    document.getElementById("collectedFieldsJson").value = 
        JSON.stringify(collectedValues);
    
    this.submit();
});

function validateField(value, fieldConfig) {
    const validation = fieldConfig.validation;
    
    if (validation.required && !value.trim()) {
        return {
            isValid: false,
            errorMessage: `${fieldConfig.displayName} is required`
        };
    }
    
    if (validation.minLength && value.length < validation.minLength) {
        return {
            isValid: false,
            errorMessage: `Please provide at least ${validation.minLength} characters`
        };
    }
    
    if (validation.maxLength && value.length > validation.maxLength) {
        return {
            isValid: false,
            errorMessage: `Please keep it under ${validation.maxLength} characters`
        };
    }
    
    if (validation.pattern) {
        const regex = new RegExp(validation.pattern);
        if (!regex.test(value)) {
            return {
                isValid: false,
                errorMessage: `Please provide a valid ${fieldConfig.displayName.toLowerCase()}`
            };
        }
    }
    
    if (validation.allowedValues && validation.allowedValues.length > 0) {
        if (!validation.allowedValues.includes(value)) {
            return {
                isValid: false,
                errorMessage: `Please choose from: ${validation.allowedValues.join(", ")}`
            };
        }
    }
    
    return { isValid: true };
}
```

## Testing Checklist

- [ ] User types appointment scheduling query
- [ ] System shows first field prompt (customer name)
- [ ] Field validation works (name pattern, min/max length)
- [ ] Progress indicator shows "Question 1 of 6"
- [ ] After submitting name, next field appears (email)
- [ ] Email validation works (regex pattern)
- [ ] All fields progressively collect
- [ ] After final field, system shows success message
- [ ] Appointment confirmation includes all collected data
- [ ] User can see source references and suggested follow-ups

## Common Issues & Solutions

### Issue: Field value not being sent back to backend
**Solution**: Ensure `isDataCollection=true` and `collectedFieldsJson` are included in form submission

### Issue: Validation message not clearing between fields
**Solution**: Clear validation message when moving to next field: `document.getElementById("validation-message").textContent = "";`

### Issue: Date picker not respecting min date
**Solution**: Format date as "YYYY-MM-DD" using `new Date().toISOString().split("T")[0]`

### Issue: Dropdown showing all values but not selecting
**Solution**: Ensure `select` element value attribute is properly bound

## Integration with Cursor

To feed this into Cursor:

1. Copy the entire content of this file
2. Paste into Cursor's chat as context
3. Reference specific sections: "Implement the data collection form as described in the 'Render Input Based on Data Type' section"
4. Ask Cursor to generate specific components, e.g., "Generate the Razor Page markup for field input rendering"

