# SWAGGER 500 ERROR - QUICK FIX

## IMMEDIATE ACTION REQUIRED

The 500 error is likely caused by `object` types in DTOs that Swagger can't serialize.

### Root Cause
DTOs using `object` for flexible config:
```csharp
public object Config { get; set; }  // ? Swagger fails on this
public object Value { get; set; }   // ? Swagger fails on this
```

## QUICK FIX (3 Steps)

### Step 1: Stop the Debugger
- Press Shift+F5 to stop debugging
- Close IIS Express

### Step 2: Update WebChatAgentLogicDto

Edit: `src\vectorapp.Application.Shared\Configuration\Dtos\WebChatAgentLogicDto.cs`

Find these properties and change `object` to `string` or `Dictionary<string, object>`:

```csharp
// BEFORE:
public object Config { get; set; }
public object Value { get; set; }
public object Formatting { get; set; }

// AFTER:
public string Config { get; set; }  // Or parse as JSON in code
public string Value { get; set; }
public string Formatting { get; set; }
```

Or use a wrapper DTO:
```csharp
[JsonConverter(typeof(JsonStringEnumConverter))]
public Dictionary<string, object> Config { get; set; }
```

### Step 3: Rebuild and Run
```bash
dotnet clean
dotnet build  
F5 (Run)
```

Then test: https://localhost:44301/swagger

## ALTERNATIVE QUICK FIX

If you need the API working immediately, **disable Swagger temporarily**:

Edit: `src\vectorapp.Web.Core\Common\WebConsts.cs`

```csharp
public static bool SwaggerUiEnabled = false;  // ? Change this to false
```

Then rebuild. This lets you work on the API while fixing Swagger.

## BEST FIX (Recommended)

Use concrete types instead of `object`:

```csharp
// In WebChatAgentLogicDto and related DTOs:

// CHANGE THIS:
public class ActionDto
{
    public object Config { get; set; }  // ? Bad for Swagger
}

// TO THIS:
public class ActionDto
{
    public string Config { get; set; }  // ? Swagger-friendly
    
    // Or in code, parse the JSON:
    public T GetConfig<T>() where T : class
    {
        if (string.IsNullOrEmpty(Config))
            return null;
        return JsonSerializer.Deserialize<T>(Config);
    }
}
```

## FILES TO UPDATE

1. `src\vectorapp.Application.Shared\Configuration\Dtos\WebChatAgentLogicDto.cs`
   - Change `object Config` ? `string Config`
   - Change `object Value` ? `string Value`  
   - Change `object Formatting` ? `string Formatting`
   - Change `Dictionary<string, object> Parameters` ? keep as is OR change to `string ParametersJson`

2. If there are other DTOs with similar issues, apply the same fix

## VERIFY THE FIX

After rebuild, test these URLs:
- ? https://localhost:44301/swagger - Should load Swagger UI
- ? https://localhost:44301/swagger/v1/swagger.json - Should return JSON

If you still get 500 error, provide the actual error message from the JSON response.

---

**Status**: Follow these 3 steps to resolve
