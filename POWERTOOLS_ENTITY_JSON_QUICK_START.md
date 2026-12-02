# ?? PowerTools entity.json Quick Start

## ?? WHAT YOU HAVE

4 AspNetZero PowerTools entity.json files ready to use:

```
POWERTOOLS_ENTITIES/
??? TextMessage.entity.json ? Main entity
??? MessageMedia.entity.json ? Media files
??? TextMessageOutboxRealtime.entity.json ? Realtime queue
??? TextMessageOutboxBatched.entity.json ? Batch queue
```

---

## ? 3-MINUTE SETUP

### Step 1: Copy Files
```
Copy from:  POWERTOOLS_ENTITIES/*.entity.json
To:         C:\Users\{YOU}\AppData\Local\AspNetZeroTools\Entities\
```

### Step 2: Open PowerTools
```
Launch AspNetZero PowerTools GUI
File ? Open Workspace ? Select vectorapp
```

### Step 3: Load Entities
```
Entities ? Load from JSON ? Select 4 files
```

### Step 4: Generate
```
Click "Generate" button
PowerTools creates 20+ files automatically
```

### Step 5: Build
```
dotnet build
Done!
```

---

## ?? WHAT GETS GENERATED

For **each of 4 entities**, PowerTools creates:

| What | Where |
|------|-------|
| Entity Class | `src\vectorapp.Core\TextMessaging\Entities\` |
| Repository | Auto-added to project |
| AppService | `src\vectorapp.Application\TextMessaging\` |
| DTOs | `src\vectorapp.Application.Shared\TextMessaging\Dtos\` |
| Controller | `src\vectorapp.Web.Host\Controllers\` |
| Tests | `test\vectorapp.Tests\` |
| Permissions | Auto-registered |

**Total: ~20-25 files generated automatically!**

---

## ?? ENTITIES INCLUDED

### 1?? TextMessage.entity.json
```
Main conversation entity
?? PhoneNumber (E.164 format)
?? MessageBody (SMS text)
?? MessageType (Outbound/Inbound)
?? Status (Pending/Sent/Delivered/Failed)
?? TwilioMessageSid
?? TenantId (multi-tenant)
?? ConversationThreadId (threading)
?? Timestamps (SentTime, DeliveredTime)

Generation: ? AppService, ? Controller, ? Permissions
```

### 2?? MessageMedia.entity.json
```
Media files (images/videos) attached to messages
?? TextMessageId (FK to TextMessage)
?? FileName
?? ContentType (image/jpeg, video/mp4, etc.)
?? BinaryData (small files < 1MB)
?? StorageUrl (large files in Blob)
?? FileSizeBytes
?? ImageWidth, ImageHeight (metadata)
?? DurationSeconds (for video)
?? TwilioMediaSid
?? UploadStatus (Pending/Uploaded/Failed)
?? DeliveryStatus

Generation: ? AppService, ? Controller (no API)
```

### 3?? TextMessageOutboxRealtime.entity.json
```
Queue for realtime sending (10-second processing)
?? TenantId (tenant isolation)
?? PhoneNumber
?? MessageBody
?? MediaFilesJson (serialized)
?? Status (Pending/Sending/Sent/Failed)
?? RetryCount & MaxRetries (5 retries)
?? NextRetryTime (exponential backoff)
?? Priority (1-10)
?? SkipTenantProcessing (admin control)
?? MainTextMessageId (link to TextMessage)

Processing: Every 10 seconds, Max 100/tenant
Generation: ? AppService, ? Controller (background job)
```

### 4?? TextMessageOutboxBatched.entity.json
```
Queue for batch sending (5-minute processing)
?? TenantId (tenant isolation)
?? BatchId (groups 100 messages)
?? BatchStatus & Status (per-message + batch)
?? PhoneNumber
?? MessageBody
?? MediaFilesJson (serialized)
?? RetryCount & MaxRetries (3 retries)
?? NextRetryTime (batch-level)
?? MessagesInBatch
?? BatchCreatedTime & BatchSentTime
?? MainTextMessageId (link to TextMessage)

Processing: Every 5 minutes, 100 msgs = 1 ESB event
Generation: ? AppService, ? Controller (background job)
```

---

## ?? CONFIGURATION SUMMARY

All 4 files are pre-configured with:

? **Namespace:** `vectorapp.TextMessaging`  
? **DbContext:** `vectorappDbContext`  
? **Base Classes:** `FullAuditedEntity` (TextMessage, Outbox) or `Entity` (Media)  
? **Max Lengths:** Properly set for all strings  
? **Nullable:** Correctly configured  
? **Descriptions:** Every property documented  

---

## ?? WHAT TO DO AFTER GENERATION

### ? Immediate (PowerTools did this)
- Entity classes created
- Repositories created
- AppServices created
- DTOs created
- Controllers created
- Tests created

### ?? Still Need to Do
1. **Add EF Core Migration**
   ```bash
   dotnet ef migrations add AddTextMessaging
   dotnet ef database update
   ```

2. **Add Custom Business Logic**
   - Queueing (realtime vs batch)
   - Retry logic
   - Tenant fairness
   - Media validation

3. **Implement Background Jobs**
   - ProcessRealtimeSenderJob (every 10s)
   - ProcessBatchSenderJob (every 5min)

4. **Add ESB Integration**
   - Event classes
   - Publishers
   - Subscribers
   - RabbitMQ topics

5. **Add Custom Indexes** (EF migration)
   ```sql
   HasIndex(x => new { x.Status, x.NextRetryTime });
   HasIndex(x => new { x.TenantId, x.Status });
   HasIndex(x => new { x.BatchId, x.TenantId });
   ```

---

## ?? FILE LOCATIONS

In your workspace:

```
Entity Files Generated:
  src/vectorapp.Core/TextMessaging/Entities/
  ?? TextMessage.cs
  ?? MessageMedia.cs
  ?? TextMessageOutboxRealtime.cs
  ?? TextMessageOutboxBatched.cs

DTOs Generated:
  src/vectorapp.Application.Shared/TextMessaging/Dtos/
  ?? TextMessageDto.cs
  ?? MessageMediaDto.cs
  ?? TextMessageOutboxRealtimeDto.cs
  ?? TextMessageOutboxBatchedDto.cs

AppServices Generated:
  src/vectorapp.Application/TextMessaging/
  ?? ITextMessagesAppService.cs
  ?? TextMessagesAppService.cs
  ?? IMessageMediasAppService.cs
  ?? MessageMediasAppService.cs

Controllers Generated:
  src/vectorapp.Web.Host/Controllers/
  ?? TextMessagesController.cs
  ?? MessageMediasController.cs
  ?? TextMessageOutboxRealtimes*.cs
```

---

## ?? POWER OF POWERTOOLS

### Without PowerTools (Manual)
- Create 4 entity classes: 1-2 hours
- Create repositories: 30 min
- Create AppServices: 2-3 hours
- Create DTOs: 1-2 hours
- Create Controllers: 1-2 hours
- Create Tests: 1-2 hours
- **Total: 7-12 hours of boilerplate!**

### With PowerTools (This Way)
- Create 4 entity.json files: 30 min ? (Already done!)
- Run PowerTools: 2 min
- Review generated code: 10 min
- **Total: 42 minutes to complete boilerplate!**

**Saves you 6+ hours! ??**

---

## ?? ENTITY.JSON PROPERTY REFERENCE

All fields in the JSON files:

```json
{
  "EntityName": "TextMessage",           // Class name
  "EntityNamePlural": "TextMessages",    // Table/endpoint name
  "TableName": "TextMessages",           // Database table
  "Namespace": "vectorapp.TextMessaging",// C# namespace
  "DbContextName": "vectorappDbContext", // Your DbContext
  "BaseClass": "FullAuditedEntity",      // Base class for auditing
  "ModuleName": "TextMessaging",         // Module grouping
  "GenerateAppService": true,            // Create service layer
  "GenerateRepository": true,            // Create data access
  "GenerateController": true,            // Create REST API
  "GeneratePermissions": true,           // Create permission definitions
  "Properties": [                        // Entity properties
    {
      "Name": "PhoneNumber",             // Property name
      "Type": "string",                  // C# type
      "MaxLength": 20,                   // For string lengths
      "IsNullable": false,               // Allow null
      "IsRequired": true,                // [Required] attribute
      "DisplayAttribute": "Phone Number",// UI label
      "Description": "..."               // Documentation
    }
  ]
}
```

---

## ?? NEXT STEPS

### Right Now
- [ ] Copy 4 files from POWERTOOLS_ENTITIES/ folder
- [ ] Paste into PowerTools Entities folder
- [ ] Open PowerTools

### Today
- [ ] Load 4 entity.json files in PowerTools
- [ ] Review settings
- [ ] Click Generate
- [ ] Build solution
- [ ] Verify no errors

### Tomorrow
- [ ] Add EF Core migration
- [ ] Add custom business logic
- [ ] Implement background jobs
- [ ] Test everything

### This Week
- [ ] Complete ESB integration
- [ ] Full end-to-end testing
- [ ] Ready for production

---

## ? YOU'RE SAVING TIME!

**Instead of:**
- Manually creating 20+ boilerplate files
- Writing repetitive CRUD code
- Setting up permissions
- Configuring entities
- Creating test classes

**You get:**
- All 4 entity.json files ?
- PowerTools generates everything ?
- You focus on business logic ?
- All in ~42 minutes ?

**That's professional-grade scaffolding automation!**

---

## ?? QUICK REFERENCE

| Task | Answer |
|------|--------|
| Where are the files? | `POWERTOOLS_ENTITIES/` folder |
| How to use them? | See: POWERTOOLS_ENTITY_JSON_USAGE_GUIDE.md |
| What will be generated? | ~20-25 boilerplate files |
| How long does it take? | ~2 minutes to generate |
| What's still manual? | Business logic, background jobs, ESB |
| What files to copy? | All 4 .entity.json files |
| Where to copy to? | PowerTools Entities folder |

---

**PowerTools is about to save you 6+ hours of repetitive work!** ??

Copy the files, run PowerTools, and let automation do the heavy lifting!
