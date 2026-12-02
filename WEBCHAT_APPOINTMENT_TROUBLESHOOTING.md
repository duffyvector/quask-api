# WebChat Appointment Scheduling - Troubleshooting Guide

## Common Issues & Solutions

---

## Issue 1: Appointment Query Not Being Detected

### Symptoms
- User asks "Can I schedule an appointment?" but still gets RAG response
- System searches knowledge base instead of showing postal codes

### Root Causes
1. Keyword not in detection list
2. Query contains typo/variation
3. Service not properly injected

### Solutions

**Solution A: Add Missing Keyword**

```csharp
// File: WebChatAgentExecutor.cs
// Method: IsAppointmentSchedulingQuery()

private bool IsAppointmentSchedulingQuery(string userPrompt)
{
    var appointmentKeywords = new[]
    {
        "schedule", "appointment", "booking",
        // ADD YOUR KEYWORD HERE:
        "your_keyword_here"
    };
    
    return appointmentKeywords.Any(keyword => promptLower.Contains(keyword));
}
```

**Solution B: Test Keyword Detection**

```csharp
// Debug test
var executor = new WebChatAgentExecutor(...);
string testQuery = "Can I schedule an appointment?";
bool isAppointment = executor.IsAppointmentSchedulingQuery(testQuery);

if (!isAppointment)
{
    // Keyword not detected - add to list
    Logger.Info($"Query not detected: {testQuery}");
}
```

**Solution C: Verify Service Injection**

```csharp
// Check in Startup.cs or Module configuration
services.AddTransient<IAppointmentLocationService, AppointmentLocationService>();
services.AddTransient<IPostalCodesAppService, PostalCodesAppService>();
services.AddTransient<ICountiesAppService, CountiesAppService>();
services.AddTransient<IStoresAppService, StoresAppService>();

// Verify WebChatAgentExecutor constructor receives service
public WebChatAgentExecutor(
    IAppointmentLocationService appointmentLocationService) // Should not be null
{
    _appointmentLocationService = appointmentLocationService;
}
```

---

## Issue 2: No Postal Codes Showing

### Symptoms
- User gets error message "We don't currently have any locations available"
- AvailableLocations list is empty

### Root Causes
1. No postal codes in database
2. All postal codes marked as inactive (IsActive = false)
3. Database query failed
4. Tenant filtering issue

### Solutions

**Solution A: Check Database**

```sql
-- Query PostalCodes table
SELECT COUNT(*) as TotalCount, 
       SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END) as ActiveCount
FROM PostalCodes

-- Should return: TotalCount > 0, ActiveCount > 0

-- If empty, insert sample data:
INSERT INTO PostalCodes (Code, Description, IsActive, TenantId, CreationTime)
VALUES 
('60601', 'Chicago Downtown', 1, 1, GETDATE()),
('60602', 'Chicago Loop', 1, 1, GETDATE()),
('60610', 'Chicago Lakeview', 1, 1, GETDATE())
```

**Solution B: Check Active Status**

```csharp
// In PostalCodesAppService.GetAllActiveAsync()
public async Task<List<PostalCodeDto>> GetAllActiveAsync()
{
    var items = await _repository.GetAll()
        .Where(p => p.IsActive)  // <- Check this filter
        .OrderBy(p => p.Code)
        .ToListAsync();

    Logger.Info($"Found {items.Count} active postal codes");
    
    if (items.Count == 0)
    {
        Logger.Warn("No active postal codes found!");
    }
    
    return ObjectMapper.Map<List<PostalCodeDto>>(items);
}
```

**Solution C: Verify Tenant Filtering**

```sql
-- If multi-tenant, check TenantId
SELECT * FROM PostalCodes
WHERE TenantId = @currentTenantId  -- <- Make sure TenantId matches

-- For testing, check all tenants
SELECT DISTINCT TenantId, COUNT(*) FROM PostalCodes
GROUP BY TenantId
```

**Solution D: Check Response**

```csharp
// Add logging to HandleAppointmentSchedulingAsync()
private async Task<AgentResponseDto> HandleAppointmentSchedulingAsync(string userPrompt)
{
    var postalCodes = await _appointmentLocationService.GetPostalCodesAsync();
    
    Logger.Info($"PostalCodes returned: {postalCodes?.Count ?? 0}");
    
    if (postalCodes == null || postalCodes.Count == 0)
    {
        Logger.Error("No postal codes available!");
        return CreateAppointmentResponse(
            false,
            "No locations available",
            userPrompt);
    }
    
    // Continue...
}
```

---

## Issue 3: Counties Not Showing When User Selects Postal Code

### Symptoms
- User selects postal code but no counties appear
- System shows error or goes silent

### Root Causes
1. No counties in database for that postal code
2. Selected postal code doesn't exist
3. All counties marked inactive
4. Service error

### Solutions

**Solution A: Check Database**

```sql
-- Check if counties exist for postal code
SELECT c.*, p.Code
FROM Counties c
JOIN PostalCodes p ON c.PostalCodeId = p.Id
WHERE p.Code = '60601'  -- <- Your postal code
AND c.IsActive = 1

-- If empty, add sample counties:
INSERT INTO Counties (PostalCodeId, Name, Description, IsActive, TenantId, CreationTime)
SELECT 1, 'Cook County', 'Cook County, IL', 1, 1, GETDATE()
UNION
SELECT 1, 'DuPage County', 'DuPage County, IL', 1, 1, GETDATE()
```

**Solution B: Verify PostalCodeId**

```csharp
// In HandleAppointmentSchedulingAsync, after user selects postal code
var county_input = new GetCountiesByPostalCodeInput { PostalCodeId = selectedId };

Logger.Info($"Querying counties for PostalCodeId: {selectedId}");

var counties = await _appointmentLocationService
    .GetCountiesForPostalCodeAsync(county_input);

Logger.Info($"Found {counties?.Count ?? 0} counties");

if (counties == null || counties.Count == 0)
{
    Logger.Error($"No counties for PostalCodeId {selectedId}");
}
```

**Solution C: Check Query**

```csharp
// In CountiesAppService.GetCountiesByPostalCodeAsync()
public async Task<List<CountyDto>> GetCountiesByPostalCodeAsync(...)
{
    // Verify postal code exists
    var postalCode = await _postalCodeRepository
        .FirstOrDefaultAsync(p => p.Id == input.PostalCodeId);
    
    if (postalCode == null)
    {
        Logger.Error($"PostalCode {input.PostalCodeId} not found");
        throw new UserFriendlyException("Postal code not found");
    }

    var items = await _repository.GetAll()
        .Where(c => c.PostalCodeId == input.PostalCodeId && c.IsActive)
        .OrderBy(c => c.Name)
        .ToListAsync();

    Logger.Info($"Found {items.Count} counties for {postalCode.Code}");
    
    return ObjectMapper.Map<List<CountyDto>>(items);
}
```

---

## Issue 4: Stores Not Showing After County Selection

### Symptoms
- County selection works but stores don't display
- Empty store list shown

### Root Causes
1. No stores in database for county
2. All stores marked inactive
3. County ID incorrect
4. Database relationship issue

### Solutions

**Solution A: Check Database**

```sql
-- Check stores for county
SELECT s.*, c.Name as CountyName, p.Code as PostalCode
FROM Stores s
JOIN Counties c ON s.CountyId = c.Id
JOIN PostalCodes p ON c.PostalCodeId = p.Id
WHERE c.Id = 1  -- <- Your county ID
AND s.IsActive = 1

-- If empty, add sample stores:
INSERT INTO Stores (CountyId, Name, Address, Phone, Email, IsActive, TenantId, CreationTime)
SELECT 1, 'Downtown Location', '123 Main St', '(312) 555-0100', 'downtown@store.com', 1, 1, GETDATE()
UNION
SELECT 1, 'Northside Location', '456 North Ave', '(312) 555-0101', 'northside@store.com', 1, 1, GETDATE()
```

**Solution B: Verify Relationships**

```csharp
// Check county exists and has stores
var county = await _countyRepository.FirstOrDefaultAsync(c => c.Id == countyId);

if (county == null)
{
    Logger.Error($"County {countyId} not found");
    throw new UserFriendlyException("County not found");
}

var stores = await _repository.GetAll()
    .Where(s => s.CountyId == countyId && s.IsActive)
    .Include(s => s.CountyFk)
    .ThenInclude(c => c.PostalCodeFk)
    .ToListAsync();

Logger.Info($"Found {stores.Count} stores in {county.Name}");
```

---

## Issue 5: Service Dependency Injection Error

### Symptoms
- Build error: "Cannot resolve service"
- Null reference exception at runtime
- "IAppointmentLocationService not registered"

### Solutions

**Solution A: Register Services in Startup**

```csharp
// In your service registration (Startup.cs or Module)
services.AddTransient<IPostalCodesAppService, PostalCodesAppService>();
services.AddTransient<ICountiesAppService, CountiesAppService>();
services.AddTransient<IStoresAppService, StoresAppService>();
services.AddTransient<IAppointmentLocationService, AppointmentLocationService>();
services.AddTransient<IAgentExecutor, WebChatAgentExecutor>();
```

**Solution B: Check Constructor Injection**

```csharp
// Make sure WebChatAgentExecutor has the service in constructor
public WebChatAgentExecutor(
    IRepository<Dataset, Guid> datasetRepository,
    IKnowledgeChunksAppService knowledgeChunksAppService,
    IAppConfigurationAccessor appConfigurationAccessor,
    IAppointmentLocationService appointmentLocationService)  // <- This line
{
    _datasetRepository = datasetRepository;
    _knowledgeChunksAppService = knowledgeChunksAppService;
    _appConfiguration = appConfigurationAccessor.Configuration;
    _appointmentLocationService = appointmentLocationService;  // <- This line
}
```

**Solution C: Check If Already Registered**

```csharp
// In Program.cs or Startup.cs, verify order
// Services must be registered before using them

// CORRECT ORDER:
services.AddScoped<IRepository<PostalCode, int>, Repository<PostalCode, int>>();
services.AddScoped<IPostalCodesAppService, PostalCodesAppService>();
services.AddScoped<IAppointmentLocationService, AppointmentLocationService>();
services.AddScoped<WebChatAgentExecutor>();

// WRONG: Registering in wrong order
// services.AddScoped<WebChatAgentExecutor>();  // <- Too early
// services.AddScoped<IAppointmentLocationService, ...>  // <- Too late
```

---

## Issue 6: Response Not Showing Postal Codes

### Symptoms
- Response received but AvailableLocations is null/empty
- UI doesn't display postal code buttons

### Solutions

**Solution A: Check Response Building**

```csharp
// In CreateAppointmentResponse()
private WebChatAgentResponseDto CreateAppointmentResponse(...)
{
    Logger.Info($"Building response with {availableLocations?.Count ?? 0} locations");
    
    var response = new WebChatAgentResponseDto
    {
        Success = success,
        MessageText = messageText,
        UserPrompt = userPrompt,
        HasData = availableLocations?.Count > 0,  // <- Check this
        AvailableLocations = availableLocations ?? new List<AvailableLocationDto>(),
    };
    
    Logger.Info($"Response HasData: {response.HasData}");
    
    return response;
}
```

**Solution B: Check AutoMapper Configuration**

```csharp
// Verify PostalCodeDto ? AvailableLocationDto mapping exists
// In CustomDtoMapper.cs

configuration.CreateMap<PostalCodeDto, AvailableLocationDto>();

// Or manually map
var availableLocations = postalCodes
    .Select(pc => new AvailableLocationDto
    {
        Id = pc.Id,
        Code = pc.Code,
        Description = pc.Description
    })
    .ToList();
```

---

## Issue 7: Database Migration Not Applied

### Symptoms
- Tables don't exist error
- Cannot find table 'PostalCodes'
- "Invalid object name"

### Solutions

**Solution A: Check Migrations**

```bash
# List applied migrations
dotnet ef migrations list

# Should show: AddPostalCodesCountiesStores

# If missing, apply migrations
dotnet ef database update
```

**Solution B: Manual Application**

```sql
-- If automatic migration failed, run manually
-- File: 20260526020000_AddPostalCodesCountiesStores.cs

-- Execute the Up() method SQL

-- Check if applied
SELECT * FROM __EFMigrationsHistory
WHERE MigrationId LIKE '%AddPostalCodes%'
```

**Solution C: Verify Tables Exist**

```sql
-- Check for tables
SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_NAME IN ('PostalCodes', 'Counties', 'Stores')

-- Should return 3 rows
```

---

## Issue 8: Build Errors After Changes

### Symptoms
- Compilation errors
- Missing namespace
- Type not found

### Common Fixes

**Fix A: Add Missing Using Statements**

```csharp
using vectorapp.Scheduling;
using vectorapp.Scheduling.Dtos;
```

**Fix B: Check Spelling**

```csharp
// WRONG: AppointmentLocationSerivce (typo)
// RIGHT: AppointmentLocationService

// WRONG: IPostalCodeAppService
// RIGHT: IPostalCodesAppService (with 's')
```

**Fix C: Rebuild Solution**

```bash
# Clean and rebuild
dotnet clean
dotnet build

# If still failing
dotnet build --no-incremental
```

---

## Debugging Checklist

```
[ ] Keywords configured correctly
[ ] Database has postal codes (SELECT * FROM PostalCodes)
[ ] Postal codes marked IsActive = 1
[ ] Services registered in DI
[ ] Service injected in constructor
[ ] Migrations applied
[ ] Build successful
[ ] No compilation errors
[ ] Response includes AvailableLocations
[ ] Frontend properly displays options
```

---

## Quick Test

```csharp
// Quick test to verify everything works

[Test]
public async Task TestAppointmentScheduling()
{
    // 1. Create executor with mock services
    var executor = new WebChatAgentExecutor(...);
    
    // 2. Test keyword detection
    Assert.IsTrue(executor.IsAppointmentSchedulingQuery("schedule appointment"));
    Assert.IsFalse(executor.IsAppointmentSchedulingQuery("warranty info"));
    
    // 3. Test postal code retrieval
    var postalCodes = await _appointmentLocationService.GetPostalCodesAsync();
    Assert.IsNotNull(postalCodes);
    Assert.Greater(postalCodes.Count, 0);
    
    // 4. Test full flow
    var response = await executor.ExecuteAsync(dataset, "Can I book an appointment?");
    Assert.IsTrue(response.Success);
    Assert.IsNotNull(response.AvailableLocations);
    Assert.Greater(response.AvailableLocations.Count, 0);
}
```

---

## Performance Troubleshooting

### Slow Responses

```csharp
// Add timing
var stopwatch = Stopwatch.StartNew();

var postalCodes = await _appointmentLocationService.GetPostalCodesAsync();

stopwatch.Stop();
Logger.Info($"GetPostalCodes took {stopwatch.ElapsedMilliseconds}ms");

// Should be < 10ms. If > 100ms:
// 1. Check for missing indexes
// 2. Add caching
// 3. Optimize query
```

---

## Support Resources

- ?? [Complete Integration Guide](WEBCHAT_APPOINTMENT_SCHEDULING_INTEGRATION.md)
- ?? [Quick Reference](WEBCHAT_APPOINTMENT_QUICK_REF.md)
- ?? [Complete Solution](WEBCHAT_APPOINTMENT_COMPLETE_SOLUTION.md)
- ?? [Visual Guide](WEBCHAT_APPOINTMENT_VISUAL_GUIDE.md)

---

**Still stuck?** Check the logs with:

```csharp
Logger.Info("Detailed diagnostic message");
```

Enable debug logging and trace through the flow step-by-step.

**Build Status**: ? SUCCESS - Ready to troubleshoot!
