# Frontend Implementation Quick Start for Cursor

## Copy-Paste Ready Components

### 1. Validation Service (TypeScript/JavaScript)

```typescript
export class FieldValidator {
  static validate(value: string, field: any): ValidationResult {
    const validation = field.validation;
    
    // Required check
    if (validation.required && !value?.trim()) {
      return {
        isValid: false,
        errorMessage: `${field.displayName} is required`
      };
    }
    
    // Length checks
    if (validation.minLength && value.length < validation.minLength) {
      return {
        isValid: false,
        errorMessage: `Minimum ${validation.minLength} characters required`
      };
    }
    
    if (validation.maxLength && value.length > validation.maxLength) {
      return {
        isValid: false,
        errorMessage: `Maximum ${validation.maxLength} characters allowed`
      };
    }
    
    // Pattern/regex check
    if (validation.pattern) {
      const regex = new RegExp(validation.pattern);
      if (!regex.test(value)) {
        return {
          isValid: false,
          errorMessage: `Invalid ${field.displayName.toLowerCase()} format`
        };
      }
    }
    
    // Allowed values check
    if (validation.allowedValues?.length > 0) {
      if (!validation.allowedValues.includes(value)) {
        return {
          isValid: false,
          errorMessage: `Please select one of: ${validation.allowedValues.join(", ")}`
        };
      }
    }
    
    return { isValid: true };
  }
}

interface ValidationResult {
  isValid: boolean;
  errorMessage?: string;
}
```

### 2. Data Collection Service (C# - Razor Pages)

```csharp
public class DataCollectionService
{
    private readonly ILogger<DataCollectionService> _logger;
    
    public DataCollectionService(ILogger<DataCollectionService> logger)
    {
        _logger = logger;
    }
    
    public bool IsCollectionResponse(WebChatAgentResponseDto response)
    {
        return response?.EmbeddedData?.Count > 0 &&
               response.EmbeddedData[0].TryGetValue("collectionMode", out var mode) &&
               mode?.ToString() == "active";
    }
    
    public DataCollectionState ExtractCollectionState(WebChatAgentResponseDto response)
    {
        try
        {
            var embeddedData = response.EmbeddedData[0];
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            
            var state = new DataCollectionState
            {
                CurrentFieldIndex = 0,
                AllFields = JsonSerializer.Deserialize<List<CollectionFieldDto>>(
                    JsonSerializer.Serialize(embeddedData["allFields"]),
                    options),
                CollectedValues = new Dictionary<string, string>(),
                ExecutedPath = embeddedData["executedPath"]?.ToString()
            };
            
            return state;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error extracting collection state: {ex.Message}");
            throw;
        }
    }
    
    public string GetCurrentFieldPrompt(DataCollectionState state)
    {
        if (state.CurrentFieldIndex >= state.AllFields.Count)
            return "Data collection complete";
            
        return state.AllFields[state.CurrentFieldIndex].Prompt;
    }
    
    public string GetProgressMessage(DataCollectionState state)
    {
        return $"Question {state.CurrentFieldIndex + 1} of {state.AllFields.Count}";
    }
    
    public (bool isValid, string errorMessage) ValidateFieldValue(
        string value, 
        CollectionFieldDto field)
    {
        var validation = field.Validation;
        
        if (validation.Required && string.IsNullOrWhiteSpace(value))
            return (false, $"{field.DisplayName} is required");
        
        if (validation.MinLength.HasValue && value.Length < validation.MinLength)
            return (false, $"Minimum {validation.MinLength} characters required");
        
        if (validation.MaxLength.HasValue && value.Length > validation.MaxLength)
            return (false, $"Maximum {validation.MaxLength} characters allowed");
        
        if (!string.IsNullOrEmpty(validation.Pattern))
        {
            if (!Regex.IsMatch(value, validation.Pattern))
                return (false, $"Invalid {field.DisplayName.ToLower()} format");
        }
        
        if (validation.AllowedValues?.Count > 0)
        {
            if (!validation.AllowedValues.Contains(value))
                return (false, $"Please select one of: {string.Join(", ", validation.AllowedValues)}");
        }
        
        return (true, null);
    }
    
    public bool IsCollectionComplete(DataCollectionState state)
    {
        return state.CurrentFieldIndex >= state.AllFields.Count;
    }
}

public class DataCollectionState
{
    public int CurrentFieldIndex { get; set; }
    public List<CollectionFieldDto> AllFields { get; set; }
    public Dictionary<string, string> CollectedValues { get; set; }
    public string ExecutedPath { get; set; }
}

public class CollectionFieldDto
{
    public string FieldName { get; set; }
    public string DisplayName { get; set; }
    public string Prompt { get; set; }
    public string DataType { get; set; }
    public FieldValidationDto Validation { get; set; }
}

public class FieldValidationDto
{
    public bool Required { get; set; }
    public int? MinLength { get; set; }
    public int? MaxLength { get; set; }
    public string Pattern { get; set; }
    public List<string> AllowedValues { get; set; }
    public string MinDate { get; set; }
    public string MaxDate { get; set; }
}
```

### 3. Razor Page Handler

```csharp
public class ChatPageModel : PageModel
{
    private readonly IAgentExecutor _agentExecutor;
    private readonly DataCollectionService _collectionService;
    private readonly ILogger<ChatPageModel> _logger;
    
    [BindProperty]
    public string MessageInput { get; set; }
    
    [BindProperty]
    public bool IsDataCollection { get; set; }
    
    public string CurrentPrompt { get; set; }
    public string ProgressMessage { get; set; }
    public DataCollectionState CollectionState { get; set; }
    public List<ChatMessage> ChatHistory { get; set; } = new();
    
    public ChatPageModel(
        IAgentExecutor agentExecutor,
        DataCollectionService collectionService,
        ILogger<ChatPageModel> logger)
    {
        _agentExecutor = agentExecutor;
        _collectionService = collectionService;
        _logger = logger;
    }
    
    public async Task OnPostSendMessageAsync()
    {
        try
        {
            var response = await _agentExecutor.ExecuteAsync(
                _currentDataset,
                MessageInput);
            
            if (_collectionService.IsCollectionResponse(response as WebChatAgentResponseDto))
            {
                // Start data collection
                CollectionState = _collectionService.ExtractCollectionState(
                    response as WebChatAgentResponseDto);
                CurrentPrompt = _collectionService.GetCurrentFieldPrompt(CollectionState);
                ProgressMessage = _collectionService.GetProgressMessage(CollectionState);
                IsDataCollection = true;
            }
            else
            {
                // Normal response
                IsDataCollection = false;
                ChatHistory.Add(new ChatMessage 
                { 
                    Text = response.MessageText, 
                    IsUser = false 
                });
            }
            
            // Clear input
            MessageInput = string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing message");
            throw;
        }
    }
    
    public async Task OnPostSubmitFieldAsync()
    {
        try
        {
            var currentField = CollectionState.AllFields[CollectionState.CurrentFieldIndex];
            
            // Validate
            var (isValid, errorMessage) = _collectionService.ValidateFieldValue(
                MessageInput,
                currentField);
            
            if (!isValid)
            {
                // Show error, keep on same field
                TempData["ValidationError"] = errorMessage;
                return;
            }
            
            // Store value
            CollectionState.CollectedValues[currentField.FieldName] = MessageInput;
            
            // Move to next field
            CollectionState.CurrentFieldIndex++;
            
            if (_collectionService.IsCollectionComplete(CollectionState))
            {
                // All collected - format and send to agent
                var collectedMessage = FormatCollectedData(CollectionState.CollectedValues);
                var response = await _agentExecutor.ExecuteAsync(
                    _currentDataset,
                    collectedMessage);
                
                // Reset collection state
                IsDataCollection = false;
                CollectionState = null;
                ChatHistory.Add(new ChatMessage 
                { 
                    Text = response.MessageText, 
                    IsUser = false 
                });
            }
            else
            {
                // Show next field
                CurrentPrompt = _collectionService.GetCurrentFieldPrompt(CollectionState);
                ProgressMessage = _collectionService.GetProgressMessage(CollectionState);
            }
            
            MessageInput = string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting field");
            throw;
        }
    }
    
    private string FormatCollectedData(Dictionary<string, string> data)
    {
        var entries = string.Join(", ", 
            data.Select(kvp => $"{kvp.Key}: {kvp.Value}"));
        return $"[COLLECTED_DATA] {entries}";
    }
}

public class ChatMessage
{
    public string Text { get; set; }
    public bool IsUser { get; set; }
}
```

### 4. Razor Page HTML

```html
@page
@model ChatPageModel

<div class="chat-container">
    <!-- Chat History -->
    <div id="messages" class="messages-area">
        @foreach (var message in Model.ChatHistory)
        {
            <div class="message @(message.IsUser ? "user" : "agent")">
                @message.Text
            </div>
        }
    </div>
    
    <!-- Data Collection Form -->
    @if (Model.IsDataCollection && Model.CollectionState != null)
    {
        <div class="data-collection-form">
            <div class="progress-info">@Model.ProgressMessage</div>
            
            <div class="field-prompt">
                <p>@Model.CurrentPrompt</p>
            </div>
            
            <form method="post" asp-page-handler="SubmitField">
                @{
                    var field = Model.CollectionState.AllFields[Model.CollectionState.CurrentFieldIndex];
                }
                
                @switch (field.DataType)
                {
                    case "email":
                        <input type="email" 
                               asp-for="MessageInput" 
                               placeholder="your@email.com"
                               class="form-control"
                               required />
                        break;
                    case "phone":
                        <input type="tel" 
                               asp-for="MessageInput" 
                               placeholder="(123) 456-7890"
                               class="form-control"
                               required />
                        break;
                    case "date":
                        <input type="date" 
                               asp-for="MessageInput" 
                               class="form-control"
                               min="@DateTime.Today.ToString("yyyy-MM-dd")"
                               required />
                        break;
                    default:
                        @if (field.Validation?.AllowedValues?.Count > 0)
                        {
                            <select asp-for="MessageInput" class="form-control" required>
                                <option value="">Select @field.DisplayName</option>
                                @foreach (var option in field.Validation.AllowedValues)
                                {
                                    <option value="@option">@option</option>
                                }
                            </select>
                        }
                        else
                        {
                            <input type="text" 
                                   asp-for="MessageInput" 
                                   class="form-control"
                                   maxlength="@field.Validation?.MaxLength"
                                   required />
                        }
                        break;
                }
                
                @if (TempData["ValidationError"] != null)
                {
                    <div class="text-danger">@TempData["ValidationError"]</div>
                }
                
                <button type="submit" class="btn btn-primary mt-2">
                    @if (Model.CollectionState.CurrentFieldIndex < Model.CollectionState.AllFields.Count - 1)
                    {
                        <text>Next</text>
                    }
                    else
                    {
                        <text>Complete</text>
                    }
                </button>
            </form>
        </div>
    }
    else
    {
        <!-- Normal Chat Input -->
        <form method="post" asp-page-handler="SendMessage" class="chat-input">
            <div class="input-group">
                <input type="text" 
                       asp-for="MessageInput" 
                       placeholder="Ask about scheduling an appointment..."
                       class="form-control"
                       required />
                <button type="submit" class="btn btn-primary">Send</button>
            </div>
        </form>
    }
</div>

<style>
.chat-container {
    display: flex;
    flex-direction: column;
    height: 100%;
}

.messages-area {
    flex: 1;
    overflow-y: auto;
    padding: 20px;
    background: #f5f5f5;
}

.message {
    margin: 10px 0;
    padding: 10px 15px;
    border-radius: 8px;
}

.message.user {
    background: #007bff;
    color: white;
    margin-left: auto;
    max-width: 70%;
    text-align: right;
}

.message.agent {
    background: white;
    border: 1px solid #ddd;
    max-width: 70%;
}

.data-collection-form {
    padding: 20px;
    background: white;
    border-top: 1px solid #ddd;
}

.progress-info {
    font-size: 12px;
    color: #666;
    margin-bottom: 10px;
}

.field-prompt {
    font-weight: 500;
    margin-bottom: 15px;
}

.chat-input {
    padding: 15px;
    border-top: 1px solid #ddd;
    background: white;
}

.input-group {
    display: flex;
    gap: 10px;
}

.input-group input {
    flex: 1;
}

.form-control {
    padding: 10px;
    border: 1px solid #ddd;
    border-radius: 4px;
    font-family: inherit;
    font-size: inherit;
}

.text-danger {
    color: #dc3545;
    font-size: 13px;
    margin-top: 5px;
}
</style>
```

## Usage Instructions for Cursor

1. **Copy the DTOs first** (from the Data Collection Service section)
2. **Paste the DataCollectionService** into your application layer
3. **Add the Page Handler methods** to your chat page model
4. **Update your Razor markup** with the provided HTML
5. **Test with appointment scheduling** - it should now ask for fields one by one

## Key Integration Points

### In Your Page Model Constructor
```csharp
public ChatPageModel(
    IAgentExecutor agentExecutor,
    DataCollectionService collectionService,  // Add this
    ILogger<ChatPageModel> logger)
{
    _agentExecutor = agentExecutor;
    _collectionService = collectionService;   // Add this
    _logger = logger;
}
```

### In Your Startup/DI Configuration
```csharp
services.AddScoped<DataCollectionService>();
```

### Expected Flow
1. User: "Can you help me schedule an appointment?"
2. System: Shows "Question 1 of 6: What is your full name?"
3. User enters name ? validates ? shows "Question 2 of 6: What is your email address?"
4. ... repeats for all fields ...
5. After final field ? "Your appointment has been scheduled for..."

