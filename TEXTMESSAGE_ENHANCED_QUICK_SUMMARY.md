# Enhanced Architecture: Quick Summary

## ?? WHAT CHANGED

### 3 Major Enhancements to Original Architecture

#### 1. **Tenant-Isolated Queuing** 
Problem: High-volume tenant A sends 10,000 messages and blocks tenant B's urgent messages  
Solution: Separate queues per tenant with fair processing limits

```
OLD: Single queue (FIFO, anyone can starve others)
NEW: Separate queues per tenant
     Realtime: max 100/job run per tenant
     Batched: separate batch groups per tenant
```

#### 2. **Batch vs Realtime Strategies**
Problem: Every message is treated the same (slow or expensive)  
Solution: Configurable per-tenant sending strategy

```
REALTIME: Critical messages
  • Processed every 10 seconds
  • Individual retry logic
  • Higher cost, lower latency
  • Use for: Alerts, OTPs, time-sensitive

BATCHED: Standard messages  
  • Processed every 5 minutes
  • Batch retry (all retry together)
  • Lower cost, acceptable latency
  • Use for: Marketing, updates, newsletters

HYBRID: Mix of both
  • First 100 messages realtime
  • Rest batched
  • Budget-aware enterprise
```

#### 3. **Embedded Media Support**
Problem: Images/videos are separate concerns from messages  
Solution: Media embedded in TextMessage entity

```
OLD: TextMessage ? separate MediaFile table
     Requires joins, separate queries

NEW: TextMessage {
       PhoneNumber: "+1-555-0123",
       MessageBody: "Check this out!",
       MediaFiles: [                    // Embedded collection
         {
           FileName: "photo.jpg",
           ContentType: "image/jpeg",
           BinaryData: byte[],           // Small files
           StorageUrl: "blob://...",     // Large files
           TwilioMediaSid: "CA123..."
         }
       ]
     }
```

---

## ?? ARCHITECTURE DIFFERENCES

### Tables Before (Original)
```
TextMessageOutbox (all messages together)
?? PhoneNumber
?? MessageBody
?? Status
?? RetryCount
```

### Tables After (Enhanced)
```
TextMessageOutbox_Realtime (priority messages)
?? PhoneNumber
?? MessageBody
?? Status
?? Priority: HIGH
?? Processed: Every 10 seconds

TextMessageOutbox_Batched (standard messages)
?? PhoneNumber
?? MessageBody
?? Status
?? BatchId (groups 100 messages)
?? Processed: Every 5 minutes

MessageMedia (embedded in TextMessage)
?? FileName
?? ContentType
?? BinaryData (small) OR StorageUrl (large)
?? TwilioMediaSid
?? UploadStatus: Pending/Uploaded/Failed
```

---

## ?? FLOW COMPARISON

### Original Flow
```
API Request
  ?
TextMessageOutbox (queue)
  ?
Background Job (every 30 sec, processes all)
  ?
Twilio
```

### Enhanced Flow (Realtime Path)
```
API Request (premium tenant, alert)
  ?
TextMessageOutbox_Realtime (isolated queue)
  ?
Background Job (every 10 sec, max 100/tenant)  ? Per-tenant fairness
  ?
ESB publishes event (with media URLs)
  ?
SMS Provider Service (consumes)
  ?
Twilio (sends SMS + media)
```

### Enhanced Flow (Batch Path)
```
API Request (standard tenant)
  ?
TextMessageOutbox_Batched (batch queue)
  ?
Group into batches (100 messages = 1 batch)
  ?
Background Job (every 5 min, processes batches)  ? Efficient
  ?
ESB publishes batch event (100 messages in 1 event)
  ?
SMS Provider Service (consumes)
  ?
Twilio (sends 100 SMS + media)
```

---

## ?? BENEFITS SUMMARY

| Benefit | Original | Enhanced |
|---------|----------|----------|
| **Tenant Isolation** | All queued together | Separate queues per tenant |
| **Noisy Neighbor Protection** | ? Tenant A blocks B | ? A limited to 100/job, B gets turn |
| **Cost Optimization** | 1 API call per message | 100 messages = 1 API call (batched) |
| **Latency Options** | Fixed 30 seconds | 10 sec (realtime) or 5 min (batch) |
| **Media Support** | Not included | ? Native support, embedded |
| **Configurability** | Hard-coded | ? Per-tenant strategy |
| **Scalability** | Limited by single queue | ? Independent processing paths |

---

## ?? ENTITY STRUCTURE (Simplified)

```csharp
// Main conversation entity (persistent)
TextMessage {
    PhoneNumber: "+1-555-0123",
    MessageBody: "Hello!",
    MediaFiles: [              // ? Embedded!
        {
            FileName: "photo.jpg",
            ContentType: "image/jpeg",
            BinaryData: byte[],
            TwilioMediaSid: "CA123..."
        }
    ],
    Status: "Delivered",
    SentTime: "2026-09-23T10:30:00Z"
}

// Realtime queue (temp, deleted after sent)
TextMessageOutbox_Realtime {
    PhoneNumber: "+1-555-0123",
    MessageBody: "Hello!",
    MediaFilesJson: "[{...}]",  // Serialized
    Status: "Pending",
    Priority: 10,
    TenantId: 1
}

// Batch queue (temp, deleted after sent)
TextMessageOutbox_Batched {
    PhoneNumber: "+1-555-0123",
    MessageBody: "Hello!",
    MediaFilesJson: "[{...}]",
    BatchId: "batch-001",       // Groups 100 messages
    BatchStatus: "Pending",
    TenantId: 2
}

// Media (owned by TextMessage)
MessageMedia {
    FileName: "photo.jpg",
    ContentType: "image/jpeg",
    BinaryData: byte[],         // Small files
    StorageUrl: "blob://...",   // Large files
    TwilioMediaSid: "CA123...",
    UploadStatus: "Uploaded"
}
```

---

## ?? PROCESSING SCHEDULES

### Realtime Queue (TextMessageOutbox_Realtime)
```
Every 10 seconds:
1. Find pending messages for each tenant
2. Process max 100 per tenant per job
3. Publish to ESB immediately
4. Retry on failure with backoff: 1, 2, 4, 8, 16 seconds
5. Max 5 retries

Example with 2 tenants:
- Tenant 1: 250 pending messages
  Job 1: process 100 ? send
  Job 1: process 100 ? send  
  Job 1: process 50 ? send
  
- Tenant 2: 50 pending messages
  Job 1: process 50 ? send (fair turn!)
  
No tenant starves another
```

### Batched Queue (TextMessageOutbox_Batched)
```
Every 5 minutes:
1. Group messages by BatchId
2. Each BatchId = max 100 messages
3. Publish entire batch to ESB as 1 event
4. Retry whole batch on failure: 3 retries max
5. Retry delays: 1, 2, 4 minutes

Example:
- Batch-001 (TenantId: 2): 100 messages ? 1 ESB event
- Batch-002 (TenantId: 3): 75 messages ? 1 ESB event
- Batch-003 (TenantId: 2): 100 messages ? 1 ESB event

Total: 275 SMS messages ? 3 ESB events
Original: 275 ESB events (one per message!)
Savings: 90% fewer ESB messages
```

---

## ?? ESB TOPICS (RabbitMQ)

```
Topics defined:

1. textmessages.realtime
   Event: SendOutboundSmsRealtimeEvent
   Routing: Individual messages
   TTL: 30 seconds
   
   {
     messageId: "guid",
     tenantId: 1,
     phoneNumber: "+1-555-0123",
     messageBody: "Hello",
     mediaFiles: [{
       fileName: "photo.jpg",
       contentType: "image/jpeg",
       storageUrl: "https://..."
     }],
     priority: "high"
   }

2. textmessages.batched
   Event: SendOutboundSmsBatchedEvent
   Routing: Batches (100 per event)
   TTL: 5 minutes
   
   {
     batchId: "guid",
     tenantId: 2,
     messages: [
       {
         messageId: "guid",
         phoneNumber: "+1-555-0123",
         messageBody: "Hello",
         mediaFiles: [...]
       },
       // ... 99 more messages
     ]
   }

3. textmessages.inbound
   Event: ReceiveInboundSmsEvent
   Routing: All inbound

4. textmessages.results
   Event: SmsSendResultEvent
   Routing: Status callbacks
```

---

## ?? CONFIGURATION PER TENANT

```json
{
  "tenantId": 1,
  "sendingStrategy": "realtime",
  "mediaStorageType": "blob",
  "maxMediaSizeBytes": 10000000
}

// OR

{
  "tenantId": 2,
  "sendingStrategy": "batched",
  "mediaStorageType": "database",
  "maxMediaSizeBytes": 5000000
}

// OR

{
  "tenantId": 3,
  "sendingStrategy": "hybrid",
  "realtimeLimitPerHour": 100,  // First 100 realtime
  "mediaStorageType": "auto"     // Choose based on size
}
```

---

## ? KEY DECISIONS MADE

### 1. Why Two Separate Outbox Tables?
```
Option A: One table with "Strategy" column
  ? Mixed concerns (realtime + batch logic together)
  ? Complex queries
  ? Hard to monitor/debug each strategy separately

Option B: Two separate tables (CHOSEN)
  ? Clean separation
  ? Different processing schedules
  ? Different retry strategies
  ? Easy to disable one strategy without affecting other
  ? Clear monitoring per strategy
```

### 2. Why Embedded Media (Not Separate Table)?
```
Option A: Separate MediaFile table with FK
  ? Requires joins to get full message
  ? Media lifecycle separate from message
  ? Complex queries

Option B: Embedded MessageMedia collection (CHOSEN)
  ? Message is complete with media
  ? No joins needed
  ? Media travels with message
  ? Simpler domain model
  ? Twilio sends both in same call anyway
```

### 3. Why ESB Topics (Not Database Queue)?
```
Option A: Keep everything in database
  ? Database becomes bottleneck
  ? No pub/sub flexibility
  ? Hard to add multiple consumers

Option B: Use ESB topics (CHOSEN)
  ? Decoupled from database
  ? Multiple consumers possible
  ? Easy to add SMS providers
  ? Message persistence in ESB
  ? Standard enterprise pattern
```

### 4. Why Batch by BatchId (Not Automatic)?
```
Option A: Job automatically batches pending messages
  ? Batch composition unpredictable
  ? Complex retry logic
  ? Hard to track which messages in batch

Option B: Assign BatchId when queuing (CHOSEN)
  ? Deterministic batching
  ? Easy to track batch membership
  ? Simple retry: retry entire batch
  ? User can control batch timing
```

---

## ?? MIGRATION PATH (No Backward Compat Needed!)

Since nothing is in production, you can:

1. Start fresh with new entities
2. No data migration needed
3. No versioning of queues
4. Clean slate implementation

```
Timeline:
Week 1: Create entities + migration
Week 2: Implement AppService + jobs
Week 3: Add ESB + Media handling
Week 4: Testing & deployment
```

---

## ?? WHERE TO FIND DETAILS

| Topic | Document |
|-------|----------|
| **Complete Architecture** | `TEXTMESSAGE_ENHANCED_BATCH_AND_MEDIA_ARCHITECTURE.md` |
| **Implementation Code** | `TEXTMESSAGE_BATCH_AND_MEDIA_IMPLEMENTATION_GUIDE.md` |
| **Entity Definitions** | Both docs, "Entity Definitions" section |
| **Configuration** | Implementation guide, "Configuration" section |
| **Database Schema** | Implementation guide, "Database Migration SQL" section |
| **Checklist** | Implementation guide, "Implementation Checklist" section |

---

## ?? SUMMARY

You now have an architecture that:

? **Prevents noisy neighbor** (tenant isolation)  
? **Optimizes costs** (batch = 100x fewer ESB messages)  
? **Offers flexibility** (realtime/batch/hybrid per tenant)  
? **Handles media** (embedded in messages)  
? **Scales independently** (separate processing paths)  
? **Is maintainable** (clean separation of concerns)  
? **Is testable** (each piece independently)  

**Start implementing with the guide. You've got everything you need!**

