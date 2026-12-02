# Quick Reference: Appointment Data in ChatSession

## Location
All appointment data is now in the `ChatSession` entity in `src/vectorapp.Core/Chat/ChatSession.cs`

## Properties

```csharp
public virtual DateTime? PreferredAppointmentDateTime { get; set; }  // Appointment date/time
public virtual string AppointmentNotes { get; set; }                // Notes (max 1000 chars)
public virtual int? StoreId { get; set; }                           // Store location
public virtual string AppointmentStatus { get; set; }               // Status (max 50 chars)
```

## Customer Info (Also in ChatSession)

```csharp
public virtual string Name { get; set; }              // Customer name
public virtual string Email { get; set; }             // Customer email
public virtual string Phone { get; set; }             // Customer phone (max 15)
public virtual string PostalCode { get; set; }        // Postal code (max 10)
public virtual string County { get; set; }            // County (max 60)
public virtual string State { get; set; }             // State (2 chars)
```

## Usage

```csharp
// Create/Update
var session = new ChatSession
{
    Name = "John Doe",
    Email = "john@example.com",
    Phone = "(312) 555-0100",
    PostalCode = "60601",
    County = "Cook",
    State = "IL",
    PreferredAppointmentDateTime = DateTime.UtcNow.AddDays(3),
    AppointmentNotes = "Prefers morning",
    StoreId = 5,
    AppointmentStatus = "Pending"
};

// Read
var appointment = new
{
    session.Name,
    session.Email,
    session.Phone,
    session.PreferredAppointmentDateTime,
    session.AppointmentNotes,
    session.StoreId,
    session.AppointmentStatus
};

// Send to 3rd party
await _thirdPartyService.SendAsync(appointment);
```

## Possible Statuses

```csharp
// Suggested values for AppointmentStatus:
"Pending"      // Initial state
"Confirmed"    // Confirmed with customer
"Completed"    // Appointment completed
"Cancelled"    // Appointment cancelled
"NoShow"       // Customer didn't show
```

## Database

**Table:** `ChatSessions`

**New Columns:**
```sql
PreferredAppointmentDateTime [datetime2] NULL
AppointmentNotes [nvarchar(1000)] NULL
StoreId [int] NULL
AppointmentStatus [nvarchar(50)] NULL
```

## Migration

**File:** `20260526014500_MoveAppointmentPropertiesToChatSession.cs`

**To Apply:**
```powershell
Update-Database -Project vectorapp.EntityFrameworkCore
```

**To Revert:**
```powershell
Update-Database -Project vectorapp.EntityFrameworkCore -Migration "20260526011759_Schedule data"
```

## Architecture

```
Chat Flow
    ?
ChatSession (stores customer + appointment info)
    ?
Your Application Logic
    ?
3rd Party Appointment Service
    ?
Confirmation Back to Chat
```

## Notes

- All appointment fields are nullable (optional)
- ChatSession inherits from `FullAuditedEntity<Guid>` (has CreationTime, LastModificationTime, etc.)
- ChatSession is multi-tenant (has TenantId)
- Use `IRepository<ChatSession>` to access
- Easy to query: `chatSessions.Where(x => x.AppointmentStatus == "Pending")`

---

**Ready to implement! ??**
