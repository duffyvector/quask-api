# Appointment Scheduling Refactor: Using ChatSession Instead of Appointments Table

## Summary

You've decided to store appointment scheduling data directly in the `ChatSession` entity instead of creating a separate `Appointments` table. This is a smart approach since you'll be sending appointment attributes to a 3rd party service anyway.

## Changes Made

### 1. ? Updated ChatSession Entity
**File:** `src/vectorapp.Core/Chat/ChatSession.cs`

Added 4 new properties to store appointment information:
```csharp
// Appointment Scheduling Properties
public virtual DateTime? PreferredAppointmentDateTime { get; set; }
public virtual string AppointmentNotes { get; set; }
public virtual int? StoreId { get; set; }
public virtual string AppointmentStatus { get; set; }
```

### 2. ? Removed Separate Appointments Infrastructure
Deleted the following files (no longer needed):
- `src/vectorapp.Core/Scheduling/Appointment.cs` - Entity removed
- `src/vectorapp.Application/Scheduling/IAppointmentSchedulingService.cs` - Interface removed
- `src/vectorapp.Application/Scheduling/AppointmentSchedulingService.cs` - Service removed
- `src/vectorapp.Application.Shared/Scheduling/AppointmentSchedulingDtos.cs` - DTOs removed
- `src/vectorapp.Web.Host/Pages/Appointments/ScheduleAppointment.cshtml` - Razor page removed
- `src/vectorapp.Web.Host/Pages/Appointments/ScheduleAppointment.cshtml.cs` - Page model removed

### 3. ? Updated DbContext
**File:** `src/vectorapp.EntityFrameworkCore/EntityFrameworkCore/vectorappDbContext.cs`

- Removed: `DbSet<Appointment> Appointments` 
- Removed: Appointment model configuration
- Removed: `using vectorapp.Scheduling;` namespace
- Added: Property constraints to ChatSession for new appointment columns:
  ```csharp
  modelBuilder.Entity<ChatSession>(c =>
  {
      c.HasIndex(e => new { e.TenantId });
      c.Property(e => e.AppointmentNotes).HasMaxLength(1000);
      c.Property(e => e.AppointmentStatus).HasMaxLength(50);
  });
  ```

### 4. ? Created Migration
**File:** `src/vectorapp.EntityFrameworkCore/Migrations/20260526014500_MoveAppointmentPropertiesToChatSession.cs`

This migration:
- **Up:** Drops the `Appointments` table and adds 4 new columns to `ChatSessions`
- **Down:** Reverses the changes (recreates `Appointments` table)

## Database Changes

### Columns Added to ChatSessions Table:
```sql
PreferredAppointmentDateTime [datetime2] NULL
AppointmentNotes [nvarchar(1000)] NULL
StoreId [int] NULL
AppointmentStatus [nvarchar(50)] NULL
```

## Next Steps

### To Apply Migration:
```powershell
# In Package Manager Console
Update-Database -Project vectorapp.EntityFrameworkCore
```

### To Revert if Needed:
```powershell
# Revert to previous migration
Update-Database -Project vectorapp.EntityFrameworkCore -Migration "20260526011759_Schedule data"
```

## Benefits of This Approach

? **Simpler Schema** - No separate Appointments table
? **Chat Context** - Keeps appointment data with the chat session
? **Easy Integration** - Pass ChatSession properties directly to 3rd party service
? **Flexible** - Can store any additional appointment-related info
? **Better Auditing** - Chat history includes appointment context
? **Reduced Complexity** - No need for appointment repository, service, or DTOs

## How to Use

When working with appointment data in code, access it directly from ChatSession:

```csharp
var chatSession = await _chatSessionRepository.GetAsync(sessionId);

// Setting appointment details
chatSession.PreferredAppointmentDateTime = DateTime.UtcNow.AddDays(3).AddHours(2);
chatSession.AppointmentNotes = "Customer prefers morning appointment";
chatSession.StoreId = 5;
chatSession.AppointmentStatus = "Pending";

await _chatSessionRepository.UpdateAsync(chatSession);

// Send to 3rd party service
await _thirdPartyAppointmentService.SendAsync(new
{
    CustomerName = chatSession.Name,
    CustomerEmail = chatSession.Email,
    CustomerPhone = chatSession.Phone,
    PostalCode = chatSession.PostalCode,
    County = chatSession.County,
    PreferredDateTime = chatSession.PreferredAppointmentDateTime,
    Notes = chatSession.AppointmentNotes,
    StoreId = chatSession.StoreId,
    Status = chatSession.AppointmentStatus
});
```

## Database Schema

### ChatSession Table Now Includes:
- Name (customer name)
- Email (customer email)
- Phone (customer phone)
- PostalCode (customer postal code)
- County (customer county)
- State (customer state)
- **PreferredAppointmentDateTime** (appointment date/time)
- **AppointmentNotes** (appointment notes)
- **StoreId** (store ID for the appointment)
- **AppointmentStatus** (appointment status)

All appointment information is now stored in a single ChatSession record, making it easy to:
1. Retrieve chat history with appointment context
2. Update appointment status based on chat
3. Send all necessary data to 3rd party service
4. Track appointment lifecycle within chat session

## Files Changed Summary

| File | Action | Details |
|------|--------|---------|
| `ChatSession.cs` | Updated | Added 4 appointment properties |
| `vectorappDbContext.cs` | Updated | Removed Appointment DbSet & config |
| `Appointment.cs` | ? Deleted | No longer needed |
| `IAppointmentSchedulingService.cs` | ? Deleted | No longer needed |
| `AppointmentSchedulingService.cs` | ? Deleted | No longer needed |
| `AppointmentSchedulingDtos.cs` | ? Deleted | No longer needed |
| `ScheduleAppointment.cshtml` | ? Deleted | No longer needed |
| `ScheduleAppointment.cshtml.cs` | ? Deleted | No longer needed |
| Migration | ? Created | Transforms database schema |

## Status

? **Build Successful** - No compilation errors
? **All references updated**
? **Ready for migration**
? **Backward compatible** (can revert if needed)

---

**Migration Date:** 2025-05-26
**Migration Name:** MoveAppointmentPropertiesToChatSession
**Status:** ? Ready for deployment

