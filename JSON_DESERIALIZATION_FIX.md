# JSON Deserialization Fix for WebChatAgentLogicDto

## Problem
The error was:
```
The JSON value could not be converted to System.Collections.Generic.List`1[vectorapp.Configuration.Dtos.DecisionPathDto]. 
Path: $.paths | LineNumber: 13 | BytePositionInLine: 12
```

This occurred when deserializing the agent logic JSON configuration in the `ParseAgentLogic` method.

## Root Cause
The `WebChatAgentLogicDto` expects `paths` to be a **List/Array**:
```csharp
[JsonPropertyName("paths")]
public List<DecisionPathDto> Paths { get; set; } = new();
```

However, the JSON configuration file uses an **object format with named properties**:
```json
"paths": {
    "productInquiry": { ... },
    "appointmentScheduling": { ... },
    "serviceInformation": { ... }
}
```

JSON Serializer cannot automatically convert an object to a List, causing the error.

## Solution
Created a custom `DecisionPathListConverter` that handles both formats:

1. **Array format** (standard): `[ { id: "path1", ... }, { id: "path2", ... } ]`
2. **Object format** (with named keys): `{ productInquiry: { ... }, appointmentScheduling: { ... } }`

### Implementation Details

#### 1. Added Custom Converter (`WebChatAgentLogicDto.cs`)
```csharp
public class DecisionPathListConverter : JsonConverter<List<DecisionPathDto>>
{
    public override List<DecisionPathDto> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var paths = new List<DecisionPathDto>();

        if (reader.TokenType == JsonTokenType.StartArray)
        {
            // Handle array format
            var arrayList = JsonSerializer.Deserialize<List<DecisionPathDto>>(ref reader, options);
            if (arrayList != null) paths.AddRange(arrayList);
        }
        else if (reader.TokenType == JsonTokenType.StartObject)
        {
            // Handle object format: convert named properties to DecisionPathDto list
            using (JsonDocument doc = JsonDocument.ParseValue(ref reader))
            {
                foreach (var property in doc.RootElement.EnumerateObject())
                {
                    var path = JsonSerializer.Deserialize<DecisionPathDto>(property.Value.GetRawText(), options);
                    if (path != null)
                    {
                        // Set id from property name if not already set
                        if (string.IsNullOrEmpty(path.Id))
                            path.Id = property.Name;
                        paths.Add(path);
                    }
                }
            }
        }

        return paths;
    }

    public override void Write(Utf8JsonWriter writer, List<DecisionPathDto> value, JsonSerializerOptions options)
    {
        // Write as array format
        JsonSerializer.Serialize(writer, value, options);
    }
}
```

#### 2. Applied Converter to `Paths` Property
```csharp
[JsonPropertyName("paths")]
[JsonConverter(typeof(DecisionPathListConverter))]
public List<DecisionPathDto> Paths { get; set; } = new();
```

#### 3. Updated `ParseAgentLogic` Method (`WebChatAgentExecutorV2.cs`)
```csharp
private WebChatAgentLogicDto ParseAgentLogic(string agentLogicJson)
{
    if (string.IsNullOrWhiteSpace(agentLogicJson))
        return null;

    try
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new DecisionPathListConverter() }  // Register converter
        };
        return JsonSerializer.Deserialize<WebChatAgentLogicDto>(agentLogicJson, options);
    }
    catch (Exception ex)
    {
        Logger.Warn($"Failed to parse agent logic: {ex.Message}");
        return null;
    }
}
```

## Benefits
- ? Supports both JSON formats (array and object)
- ? Automatically assigns path IDs from property names when not provided
- ? Backward compatible with existing configurations
- ? No changes required to JSON format

## Files Modified
1. `src/vectorapp.Application.Shared/Configuration/Dtos/WebChatAgentLogicDto.cs`
   - Added `using System.Text.Json;` import
   - Added `[JsonConverter(typeof(DecisionPathListConverter))]` attribute to `Paths` property
   - Added `DecisionPathListConverter` class

2. `src/vectorapp.Application/Configuration/Agents/WebChatAgentExecutorV2.cs`
   - Updated `ParseAgentLogic` method to register the converter in `JsonSerializerOptions`

## Testing
The fix allows the following JSON configurations to work:

**Object format (current):**
```json
{
  "paths": {
    "productInquiry": { "name": "Product Inquiry", ... },
    "appointmentScheduling": { "name": "Appointment", ... }
  }
}
```

**Array format (alternative):**
```json
{
  "paths": [
    { "id": "productInquiry", "name": "Product Inquiry", ... },
    { "id": "appointmentScheduling", "name": "Appointment", ... }
  ]
}
```
