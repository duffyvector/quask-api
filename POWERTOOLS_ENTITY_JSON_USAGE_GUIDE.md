# ?? AspNetZero PowerTools: Using entity.json Files

## ? WHAT YOU HAVE

4 production-ready **entity.json** files created for AspNetZero PowerTools:

1. **TextMessage.entity.json** - Main conversation entity
2. **MessageMedia.entity.json** - Owned media entity
3. **TextMessageOutboxRealtime.entity.json** - Realtime queue
4. **TextMessageOutboxBatched.entity.json** - Batch queue

All located in: `POWERTOOLS_ENTITIES/`

---

## ?? WHAT POWERTOOLS WILL GENERATE

When you feed these entity.json files to PowerTools, it will automatically create:

### **For Each Entity:**

? **Entity Class** (in `src\vectorapp.Core\TextMessaging\Entities\`)
- All properties with attributes
- Navigation properties (if needed)
- Interfaces (IMayHaveTenant, etc.)

? **EF Core DbSet** (automatically added to DbContext)

? **Repository** (generic repository pattern)
- CRUD operations
- Async methods
- Built-in filtering

? **DTOs** (in `src\vectorapp.Application.Shared\TextMessaging\Dtos\`)
- CreateTextMessageDto
- EditTextMessageDto
- TextMessageDto
- TextMessageListDto

? **AppService** (in `src\vectorapp.Application\TextMessaging\`)
- Async CRUD methods
- Filtering
- Sorting
- Paging
- Create, Update, Delete
- GetById, GetAll

? **AppService Interface** 
- Clean contracts
- Dependency injection ready

? **API Controller** (in `src\vectorapp.Web.Host\Controllers\`)
- HTTP endpoints
- Swagger documentation
- ASP.NET Core best practices

? **Permissions** (if GeneratePermissions: true)
- View, Create, Edit, Delete
- Registered in permission provider

? **Unit Tests**
- Basic test structure
- Mock repositories

---

## ?? HOW TO USE THESE FILES

### **Step 1: Locate PowerTools**

AspNetZero PowerTools is typically found at:
```
C:\Users\{YourUsername}\AppData\Local\AspNetZeroTools\
```

Or check your AspNetZero installation directory.

### **Step 2: Copy entity.json Files**

Copy the 4 files from `POWERTOOLS_ENTITIES/` folder:
```
TextMessage.entity.json
MessageMedia.entity.json
TextMessageOutboxRealtime.entity.json
TextMessageOutboxBatched.entity.json
```

Into PowerTools' entity definitions folder (usually):
```
C:\Users\{YourUsername}\AppData\Local\AspNetZeroTools\Entities\
```

Or wherever your PowerTools stores entity definitions.

### **Step 3: Open PowerTools**

Launch AspNetZero PowerTools application.

### **Step 4: Load the Entities**

In PowerTools:
1. **File** ? **Open Recent Workspaces**
2. Select your `vectorapp` workspace
3. Navigate to **Entities** section
4. Click **Load from JSON**
5. Select the 4 .json files you copied

### **Step 5: Configure Generation Settings**

For each entity, review:
- **Namespace:** ? Already set to `vectorapp.TextMessaging`
- **DbContext:** ? Already set to `vectorappDbContext`
- **Generate AppService:** ? Already checked
- **Generate DTOs:** ? Already checked
- **Generate Controller:** ? Already checked (for TextMessage, Outbox entities)
- **Generate Permissions:** ? For main entities

### **Step 6: Generate Code**

1. Click **Generate** button
2. PowerTools will create all files
3. Files appear in your project structure

### **Step 7: Build Solution**

Build to verify no compilation errors:
```bash
dotnet build
```

---

## ?? FILE STRUCTURE AFTER GENERATION

After PowerTools runs, you'll have:

```
src/
??? vectorapp.Core/
?   ??? TextMessaging/
?       ??? Entities/
?           ??? TextMessage.cs
?           ??? MessageMedia.cs
?           ??? TextMessageOutboxRealtime.cs
?           ??? TextMessageOutboxBatched.cs
?
??? vectorapp.Application.Shared/
?   ??? TextMessaging/
?       ??? Dtos/
?           ??? CreateTextMessageDto.cs
?           ??? EditTextMessageDto.cs
?           ??? TextMessageDto.cs
?           ??? TextMessageListDto.cs
?           ??? CreateMessageMediaDto.cs
?           ??? EditMessageMediaDto.cs
?           ??? MessageMediaDto.cs
?           ??? MessageMediaListDto.cs
?           ??? CreateTextMessageOutboxRealtimeDto.cs
?           ??? EditTextMessageOutboxRealtimeDto.cs
?           ??? TextMessageOutboxRealtimeDto.cs
?           ??? TextMessageOutboxRealtimeListDto.cs
?           ??? CreateTextMessageOutboxBatchedDto.cs
?           ??? EditTextMessageOutboxBatchedDto.cs
?           ??? TextMessageOutboxBatchedDto.cs
?           ??? TextMessageOutboxBatchedListDto.cs
?
??? vectorapp.Application/
?   ??? TextMessaging/
?       ??? ITextMessagesAppService.cs
?       ??? TextMessagesAppService.cs
?       ??? IMessageMediasAppService.cs
?       ??? MessageMediasAppService.cs
?       ??? ITextMessageOutboxRealtimesAppService.cs
?       ??? TextMessageOutboxRealtimesAppService.cs
?       ??? ITextMessageOutboxBatchedsAppService.cs
?       ??? TextMessageOutboxBatchedsAppService.cs
?
??? vectorapp.Web.Host/
?   ??? Controllers/
?       ??? TextMessagesController.cs
?       ??? MessageMediasController.cs
?       ??? TextMessageOutboxRealtimesController.cs
?       ??? TextMessageOutboxBatchedsController.cs
?
??? test/
    ??? vectorapp.Tests/
        ??? TextMessagesAppServiceTests.cs
        ??? MessageMediasAppServiceTests.cs
        ??? TextMessageOutboxRealtimesAppServiceTests.cs
        ??? TextMessageOutboxBatchedsAppServiceTests.cs
```

---

## ?? WHAT YOU STILL NEED TO DO

PowerTools generates the boilerplate. You still need to add:

### **1. Relationship/Navigation Logic**
In generated AppServices, add methods for:
- Getting TextMessage with MediaFiles
- Getting messages by batch
- Getting messages by tenant

### **2. Business Logic**
- Queueing logic (realtime vs batched)
- Retry logic (exponential backoff)
- Tenant fairness processing
- Media validation

### **3. Background Jobs**
- ProcessRealtimeSenderJob
- ProcessBatchSenderJob
- Hangfire registration

### **4. ESB Integration**
- Event publishing
- Event subscribers
- RabbitMQ topics

### **5. Domain Logic**
- Status transitions
- Error handling
- Logging

---

## ? WHAT'S ALREADY CONFIGURED IN THE JSON

All 4 entity.json files already have:

? **Correct namespaces** - vectorapp.TextMessaging  
? **Correct DbContext** - vectorappDbContext  
? **Proper base classes**
- TextMessage: FullAuditedEntity (has CreationTime, LastModificationTime, etc.)
- MessageMedia: Entity (simple entity)
- Outbox tables: FullAuditedEntity

? **Correct field types**
- GUID for IDs
- DateTime for timestamps
- Long for file sizes
- Enums for status
- Nullable fields where appropriate

? **Max lengths** (matching database constraints)
- PhoneNumber: 20 chars
- Status fields: 50 chars
- MessageBody: 4096 chars
- URLs: 2000 chars

? **Descriptions** - For every property (documentation)

? **Generation flags**
- AppService: Always true
- Repository: Always true
- DTOs: Always true
- Controller: True for main entities
- Permissions: True for main entities

---

## ?? QUICKSTART: Copy-Paste Commands

### **PowerTools Command Line (if available):**
```bash
powertools generate \
  --entity TextMessage.entity.json \
  --entity MessageMedia.entity.json \
  --entity TextMessageOutboxRealtime.entity.json \
  --entity TextMessageOutboxBatched.entity.json \
  --output-path C:\Users\duffy\source\repos\vectorapp\aspnet-core\src\
```

### **Or via GUI:**
1. Open PowerTools GUI
2. Load workspace
3. Import the 4 JSON files
4. Click Generate
5. Done!

---

## ?? KEY FEATURES OF THESE entity.json FILES

### **TextMessage.entity.json**
- ? FullAuditedEntity (tracks creator, modifier, timestamps)
- ? TenantId for multi-tenant support
- ? ConversationThreadId for threading
- ? Twilio integration fields
- ? Status tracking fields
- ? Controller generated (API endpoint)
- ? Permissions generated (View, Create, Edit, Delete)

### **MessageMedia.entity.json**
- ? Simple Entity (no auditing needed for media)
- ? TextMessageId foreign key
- ? Binary storage option (BinaryData)
- ? Blob storage option (StorageUrl)
- ? Media metadata (width, height, duration)
- ? Twilio tracking (MediaSid, MediaUrl)
- ? Status tracking (upload, delivery)
- ? No controller (managed through TextMessage)

### **TextMessageOutboxRealtime.entity.json**
- ? FullAuditedEntity (audit trail)
- ? TenantId for tenant isolation
- ? Per-tenant fairness (max 100/job)
- ? Priority field (1-10)
- ? Retry logic fields (RetryCount, MaxRetries, NextRetryTime)
- ? Exponential backoff ready
- ? Media serialization (MediaFilesJson)
- ? No controller (background job processes)

### **TextMessageOutboxBatched.entity.json**
- ? FullAuditedEntity (audit trail)
- ? BatchId for batch grouping
- ? TenantId for tenant isolation
- ? Per-message status + batch status
- ? Retry logic (batch-level)
- ? Batch timing fields (BatchCreatedTime, BatchSentTime)
- ? Media serialization (MediaFilesJson)
- ? No controller (background job processes)

---

## ?? NEXT STEPS AFTER GENERATION

After PowerTools generates all the code:

1. **Update DbContext** 
   - Add DbSets (PowerTools usually does this)
   - Add owned entity configuration (MessageMedia)

2. **Add EF Core Migration**
   ```bash
   dotnet ef migrations add AddTextMessaging
   dotnet ef database update
   ```

3. **Copy Custom Logic**
   - Use AppService code from TEXTMESSAGE_CODE_EXAMPLES_IMPLEMENTATION.md
   - Paste into generated TextMessagesAppService
   - Add business logic methods

4. **Implement Background Jobs**
   - Create ProcessRealtimeSenderJob
   - Create ProcessBatchSenderJob
   - Register with Hangfire

5. **Add ESB Integration**
   - Create event publishers
   - Create event subscribers
   - Define RabbitMQ topics

6. **Test Everything**
   - Unit tests
   - Integration tests
   - Load tests

---

## ?? IMPORTANT NOTES

### **Owned Entities**
MessageMedia is configured as a simple entity, but you may want to configure it as an Owned Entity in EF Core:

```csharp
modelBuilder.Entity<TextMessage>()
    .OwnsMany(m => m.MediaFiles, oma =>
    {
        oma.HasKey(m => m.Id);
        oma.WithOwner().HasForeignKey(m => m.TextMessageId);
    });
```

PowerTools may not generate this - you'll need to add it manually.

### **Relationships**
PowerTools doesn't generate complex navigation relationships. You may need to manually add:
```csharp
[ForeignKey(nameof(TextMessageId))]
public virtual TextMessage TextMessageFk { get; set; }
```

### **Indexes**
PowerTools won't generate the custom indexes. You'll need to add them via migration:

```csharp
HasIndex(x => new { x.Status, x.NextRetryTime });
HasIndex(x => new { x.TenantId, x.Status });
HasIndex(x => new { x.BatchId, x.TenantId });
```

---

## ?? REFERENCE

### **AspNetZero PowerTools Documentation**
- Official docs: https://aspnetzero.com/Documents/Development/Power-Tools
- Entity JSON format: Check PowerTools documentation

### **Entity.json Property Reference**
| Property | Values | Purpose |
|----------|--------|---------|
| EntityName | string | Name of entity class |
| TableName | string | Database table name |
| BaseClass | FullAuditedEntity, Entity, etc. | Base class |
| GenerateAppService | true/false | Create AppService |
| GenerateRepository | true/false | Create Repository |
| GenerateController | true/false | Create API Controller |
| GeneratePermissions | true/false | Create permissions |
| Properties | array | Entity properties |

---

## ? SUMMARY

You now have:

? **4 ready-to-use entity.json files**  
? **All properly configured for PowerTools**  
? **Will generate 20+ boilerplate files**  
? **Save hours of scaffolding work**  
? **Can then add custom business logic**  

Just:
1. Copy files to PowerTools folder
2. Load in PowerTools GUI
3. Click Generate
4. Add custom logic
5. Done!

---

**Happy generating! PowerTools will save you so much time! ??**
