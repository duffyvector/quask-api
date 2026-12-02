# Appointment Scheduling Implementation Checklist

## Overview
This checklist guides you through building a complete appointment scheduling system that integrates with your chat application.

---

## ? Phase 1: Core Architecture (1-2 hours)

### 1.1 Create Core Entity
- [ ] Create file: `src/vectorapp.Core/Scheduling/Appointment.cs`
- [ ] Add properties:
  - [ ] AppointmentId (Guid, Primary Key)
  - [ ] StoreId (Guid, Foreign Key to Store)
  - [ ] PostalCode (string)
  - [ ] County (string)
  - [ ] CustomerName (string)
  - [ ] CustomerEmail (string)
  - [ ] CustomerPhone (string)
  - [ ] PreferredDateTime (DateTime)
  - [ ] Notes (string, optional)
  - [ ] Status (AppointmentStatus enum)
  - [ ] CreatedAt (DateTime)
  - [ ] UpdatedAt (DateTime, optional)
- [ ] Create AppointmentStatus enum with values:
  - [ ] Pending
  - [ ] Confirmed
  - [ ] Completed
  - [ ] Cancelled
  - [ ] NoShow

### 1.2 Create Service Interface
- [ ] Create file: `src/vectorapp.Application/Scheduling/IAppointmentSchedulingService.cs`
- [ ] Add method: `GetCountiesForPostalCodeAsync(string postalCode)`
- [ ] Add method: `GetStoreForCountyAsync(string county)`
- [ ] Add method: `GetAvailableTimeSlotsAsync(Guid storeId, DateTime date)`
- [ ] Add method: `CreateAppointmentAsync(CreateAppointmentInput input)`
- [ ] Add method: `GetAppointmentAsync(Guid appointmentId)`

### 1.3 Create Service Implementation
- [ ] Create file: `src/vectorapp.Application/Scheduling/AppointmentSchedulingService.cs`
- [ ] Implement `GetCountiesForPostalCodeAsync`:
  - [ ] Query PostalCodeCounty repository
  - [ ] Return distinct counties for postal code
  - [ ] Validate postal code exists
  - [ ] Throw UserFriendlyException if not found
- [ ] Implement `GetStoreForCountyAsync`:
  - [ ] Query Store repository by county
  - [ ] Return store details (name, address, phone, hours)
  - [ ] Throw exception if store not found
- [ ] Implement `GetAvailableTimeSlotsAsync`:
  - [ ] Define business hours (9 AM - 5 PM)
  - [ ] Define slot duration (60 minutes)
  - [ ] Query existing appointments for date
  - [ ] Return available slots
  - [ ] Mark booked slots as unavailable
- [ ] Implement `CreateAppointmentAsync`:
  - [ ] Validate all input fields
  - [ ] Verify postal code ? county mapping
  - [ ] Get store by county
  - [ ] Verify time slot is available
  - [ ] Create appointment in database
  - [ ] Call `SendConfirmationEmailAsync`
  - [ ] Return confirmation output
- [ ] Implement `GetAppointmentAsync`:
  - [ ] Query appointment by ID
  - [ ] Join with Store data
  - [ ] Return full appointment details

### 1.4 Create DTOs
- [ ] Create file: `src/vectorapp.Application.Shared/Scheduling/AppointmentSchedulingDtos.cs`
- [ ] Create `GetCountiesForPostalCodeOutput`:
  - [ ] PostalCode (string)
  - [ ] Counties (List<string>)
  - [ ] CountyCount (int)
  - [ ] IsAmbiguous (bool)
- [ ] Create `GetStoreForCountyOutput`:
  - [ ] StoreId (Guid)
  - [ ] StoreName (string)
  - [ ] County (string)
  - [ ] Address (string)
  - [ ] Phone (string)
  - [ ] Email (string)
  - [ ] Hours (string)
  - [ ] Services (string)
- [ ] Create `TimeSlotDto`:
  - [ ] DateTime (DateTime)
  - [ ] TimeString (string)
  - [ ] IsAvailable (bool)
- [ ] Create `CreateAppointmentInput`:
  - [ ] PostalCode (string)
  - [ ] County (string)
  - [ ] CustomerName (string)
  - [ ] CustomerEmail (string)
  - [ ] CustomerPhone (string)
  - [ ] PreferredDateTime (DateTime)
  - [ ] Notes (string, optional)
- [ ] Create `CreateAppointmentOutput`:
  - [ ] AppointmentId (Guid)
  - [ ] ConfirmationNumber (string)
  - [ ] StoreName (string)
  - [ ] StorePhone (string)
  - [ ] PreferredDateTime (DateTime)
  - [ ] Message (string)
- [ ] Create `AppointmentDto`:
  - [ ] AppointmentId (Guid)
  - [ ] StoreName (string)
  - [ ] StorePhone (string)
  - [ ] StoreEmail (string)
  - [ ] CustomerName (string)
  - [ ] CustomerEmail (string)
  - [ ] CustomerPhone (string)
  - [ ] PreferredDateTime (DateTime)
  - [ ] Status (string)

### 1.5 Register Service
- [ ] Open `src/vectorapp.Application/CustomDtoMapper.cs`
- [ ] Register `IAppointmentSchedulingService` in DependencyInjection (if not auto-registered)
- [ ] Create DTOs mapping if needed

---

## ? Phase 2: Database Setup (30 minutes)

### 2.1 Create Entity Framework Configuration
- [ ] Add DbSet to `vectorappDbContext.cs`:
  - [ ] `public DbSet<Appointment> Appointments { get; set; }`
- [ ] Configure in OnModelCreating:
  - [ ] Set table name: "Appointments"
  - [ ] Primary key: AppointmentId
  - [ ] Foreign key: StoreId ? Stores table
  - [ ] Required fields validation
  - [ ] String length constraints
  - [ ] DateTime defaults

### 2.2 Create Database Migration
- [ ] Open Package Manager Console
- [ ] Run: `Add-Migration AddAppointmentScheduling -Project vectorapp.EntityFrameworkCore`
- [ ] Review generated migration
- [ ] Run: `Update-Database -Project vectorapp.EntityFrameworkCore`
- [ ] Verify Appointments table created in database

### 2.3 Verify Database
- [ ] Open SQL Server Management Studio
- [ ] Check: `Appointments` table exists
- [ ] Check: All columns created correctly
- [ ] Check: Constraints applied
- [ ] Check: Indexes created

---

## ? Phase 3: Razor Pages Form (2-3 hours)

### 3.1 Create Page Model
- [ ] Create file: `src/vectorapp.Web.Host/Pages/Appointments/Schedule.cshtml.cs`
- [ ] Inherit from `PageModel`
- [ ] Inject `IAppointmentSchedulingService`
- [ ] Add properties:
  - [ ] PostalCode (string)
  - [ ] Counties (List<string>)
  - [ ] SelectedCounty (string)
  - [ ] SelectedStore (GetStoreForCountyOutput)
  - [ ] SelectedDate (string)
  - [ ] TimeSlots (List<TimeSlotDto>)
  - [ ] SelectedTime (string)
  - [ ] SelectedDateTime (DateTime)
  - [ ] ConfirmationResult (CreateAppointmentOutput)

### 3.2 Create Page Handlers
- [ ] `OnGet()`: Initial page load (empty form)
- [ ] `OnPostGetCountiesAsync(string postalCode)`:
  - [ ] Validate postal code
  - [ ] Call `GetCountiesForPostalCodeAsync`
  - [ ] If single county, auto-advance
  - [ ] Set Counties property
  - [ ] Return Page()
- [ ] `OnPostGetStoreAsync(string county)`:
  - [ ] Validate county
  - [ ] Call `GetStoreForCountyAsync`
  - [ ] Set SelectedStore property
  - [ ] Return Page()
- [ ] `OnPostGetTimeSlotsAsync(string county, string date)`:
  - [ ] Validate date (future)
  - [ ] Call `GetStoreForCountyAsync` (get StoreId)
  - [ ] Call `GetAvailableTimeSlotsAsync`
  - [ ] Set TimeSlots property
  - [ ] Return Page()
- [ ] `OnPostSelectTimeAsync(...)`:
  - [ ] Parse selected time
  - [ ] Store in SelectedTime property
  - [ ] Return Page() (progresses to next step)
- [ ] `OnPostCreateAppointmentAsync(...)`:
  - [ ] Gather all form data
  - [ ] Create CreateAppointmentInput
  - [ ] Call `CreateAppointmentAsync`
  - [ ] Set ConfirmationResult
  - [ ] Return Page() (shows confirmation)

### 3.3 Create Razor Page UI
- [ ] Create file: `src/vectorapp.Web.Host/Pages/Appointments/Schedule.cshtml`
- [ ] Add page directive: `@page "/appointments/schedule"`
- [ ] Add model: `@model ScheduleAppointmentModel`
- [ ] Create Step 1 (Postal Code):
  - [ ] Text input for postal code
  - [ ] Submit button
  - [ ] Error display
- [ ] Create Step 2 (County Selection) - conditional:
  - [ ] Show only if `Model.Counties?.Count > 1`
  - [ ] Dropdown for county selection
  - [ ] Auto-submit on change
- [ ] Create Step 3 (Store Info & Date/Time):
  - [ ] Show only if `Model.SelectedStore != null`
  - [ ] Display store details (name, address, phone, hours)
  - [ ] Date input (min = tomorrow, max = 30 days)
  - [ ] Submit button to get time slots
- [ ] Create Step 4 (Time Selection):
  - [ ] Show only if `Model.TimeSlots?.Count > 0`
  - [ ] Radio buttons for each time slot
  - [ ] Show availability status
  - [ ] Continue button
- [ ] Create Step 5 (Customer Info):
  - [ ] Show only if time selected
  - [ ] Text input: Customer Name (required)
  - [ ] Email input: Customer Email
  - [ ] Phone input: Customer Phone (required)
  - [ ] Textarea: Appointment Notes (optional)
  - [ ] Submit button
- [ ] Create Confirmation Section:
  - [ ] Show only if appointment created
  - [ ] Display confirmation number
  - [ ] Display appointment details
  - [ ] Display store contact info
  - [ ] "Return to Chat" button

### 3.4 Add Validation & Styling
- [ ] Add client-side validation
- [ ] Add error messages for each step
- [ ] Add loading indicators
- [ ] Add success message styling
- [ ] Add responsive design
- [ ] Add accessibility attributes (labels, etc.)

---

## ? Phase 4: Chat Integration (30 minutes)

### 4.1 Update WebChatAgentExecutor
- [ ] Open `src/vectorapp.Application/Configuration/Agents/WebChatAgentExecutor.cs`
- [ ] Add to `ExpandQuery()` method:
  ```csharp
  "appointment" or "schedule" or "book" => 
      "schedule appointment book store location",
  ```
- [ ] Add to `ExecuteAsync()` method:
  - [ ] Check if userPrompt contains "appointment" or "schedule"
  - [ ] If yes, return appointment scheduling response (see below)
  - [ ] If no, proceed with normal RAG flow

### 4.2 Create Appointment Handler
- [ ] Add method: `HandleAppointmentRequestAsync()`:
  - [ ] Return WebChatAgentResponseDto
  - [ ] Set MessageText to:
    ```
    "I'd be happy to help you schedule an appointment!
    
    Our scheduling system will guide you through:
    1. Enter your postal code
    2. Select your county
    3. Choose your preferred date and time
    4. Provide your contact information
    
    Click below to get started:
    [Schedule Appointment](/appointments/schedule)
    
    Or call any of our locations directly for immediate assistance."
    ```
  - [ ] Set HasData = true
  - [ ] Return response

### 4.3 Test Chat Integration
- [ ] Start chat with "I want to schedule an appointment"
- [ ] Verify Claude responds with scheduling message
- [ ] Verify "Schedule Appointment" link is in response
- [ ] Click link and verify form loads

---

## ? Phase 5: Testing (1-2 hours)

### 5.1 Unit Tests
- [ ] Test `GetCountiesForPostalCodeAsync`:
  - [ ] Valid postal code returns counties
  - [ ] Invalid postal code throws exception
  - [ ] Single county doesn't break
  - [ ] Multiple counties returns all
- [ ] Test `GetStoreForCountyAsync`:
  - [ ] Valid county returns store
  - [ ] Invalid county throws exception
- [ ] Test `GetAvailableTimeSlotsAsync`:
  - [ ] Returns slots for future dates
  - [ ] Excludes booked slots
  - [ ] Respects store hours
- [ ] Test `CreateAppointmentAsync`:
  - [ ] Valid input creates appointment
  - [ ] Invalid postal code rejects
  - [ ] Past date rejects
  - [ ] Missing required fields rejects

### 5.2 Integration Tests
- [ ] Test entire flow:
  - [ ] Enter postal code ? Get counties
  - [ ] Select county ? Load store
  - [ ] Pick date ? Get time slots
  - [ ] Select time ? Show info form
  - [ ] Fill info ? Create appointment
  - [ ] Verify appointment in database

### 5.3 Manual Testing
- [ ] Test postal code validation:
  - [ ] Valid code (e.g., "60601")
  - [ ] Invalid code (e.g., "99999")
  - [ ] Empty input
- [ ] Test county selection:
  - [ ] Single county auto-selects
  - [ ] Multiple counties show dropdown
  - [ ] Selection loads correct store
- [ ] Test date/time:
  - [ ] Can't select past dates
  - [ ] Can select up to 30 days
  - [ ] Available slots show correctly
  - [ ] Booked slots don't show
- [ ] Test form submission:
  - [ ] All required fields needed
  - [ ] Email or phone required
  - [ ] Can go back and change info
  - [ ] Confirmation shows correctly
- [ ] Test appointment creation:
  - [ ] Appointment appears in database
  - [ ] Confirmation email sent (if configured)
  - [ ] Confirmation number unique
- [ ] Test chat integration:
  - [ ] Chat links to form
  - [ ] Can schedule and return
  - [ ] Chat confirms appointment

### 5.4 Edge Cases
- [ ] Test postal code with multiple counties:
  - [ ] User sees both options
  - [ ] Selecting either works
  - [ ] Wrong county?postal code combination fails
- [ ] Test concurrent bookings:
  - [ ] Two users booking same time slot
  - [ ] Last one gets error or next slot
- [ ] Test timezone handling:
  - [ ] Dates stored correctly
  - [ ] Times match store timezone

---

## ? Phase 6: Polish & Deployment (1 hour)

### 6.1 Email Confirmation
- [ ] Implement email sending in `SendConfirmationEmailAsync()`:
  - [ ] Use IEmailSender
  - [ ] Send to CustomerEmail if provided
  - [ ] Include confirmation number
  - [ ] Include store details
  - [ ] Include how to cancel
  - [ ] Professional HTML template

### 6.2 Error Messages
- [ ] User-friendly error messages for:
  - [ ] Invalid postal code
  - [ ] Slot not available
  - [ ] Missing required field
  - [ ] Database error
  - [ ] Email send failure

### 6.3 Documentation
- [ ] Add XML comments to service
- [ ] Add comments to page model
- [ ] Document DTO properties
- [ ] Create user guide (how to use form)

### 6.4 Deployment Checklist
- [ ] [ ] Run full build - no errors
- [ ] [ ] Run all tests - all pass
- [ ] [ ] Database migration applied
- [ ] [ ] Connection string updated (if needed)
- [ ] [ ] Configuration values set
- [ ] [ ] Email settings configured
- [ ] [ ] Review for security vulnerabilities
- [ ] [ ] Test in production-like environment

---

## ? Phase 7: Admin Features (Optional, 1-2 hours)

### 7.1 Admin Dashboard
- [ ] Create: `Pages/Admin/Appointments/List.cshtml`
- [ ] Show all appointments with:
  - [ ] Date/time
  - [ ] Customer name
  - [ ] Store location
  - [ ] Status
  - [ ] Actions (View, Edit, Cancel)

### 7.2 Admin Actions
- [ ] View appointment details
- [ ] Confirm appointment
- [ ] Cancel appointment
- [ ] Add notes
- [ ] Email customer
- [ ] Export to CSV/Excel

### 7.3 Reporting
- [ ] Appointments by date
- [ ] Appointments by store
- [ ] Cancellations
- [ ] No-shows

---

## Verification Checklist

### Build & Compilation
- [ ] Solution builds successfully
- [ ] No compiler errors
- [ ] No compiler warnings
- [ ] All projects reference correct packages

### Database
- [ ] Appointments table created
- [ ] All columns present
- [ ] Constraints applied
- [ ] Relationships configured

### Service
- [ ] All methods implemented
- [ ] All validation working
- [ ] Error messages clear
- [ ] Transactions working

### UI
- [ ] All steps display correctly
- [ ] Form validation working
- [ ] Error messages showing
- [ ] Confirmation displaying

### Integration
- [ ] Chat links to form
- [ ] Form data passes back to chat
- [ ] Confirmation shows in chat
- [ ] Email sends (if configured)

### Data Quality
- [ ] Appointment records created correctly
- [ ] No duplicate appointments
- [ ] Customer data stored accurately
- [ ] Dates/times stored in UTC

---

## Time Estimates

| Phase | Time | Status |
|-------|------|--------|
| Phase 1: Core | 1-2h | - |
| Phase 2: DB | 30m | - |
| Phase 3: Form | 2-3h | - |
| Phase 4: Chat | 30m | - |
| Phase 5: Testing | 1-2h | - |
| Phase 6: Polish | 1h | - |
| Phase 7: Admin | 1-2h | Optional |
| **Total** | **7-11h** | - |

---

## Success Criteria

? Users can enter postal code  
? Users can select county  
? Users can see available times  
? Users can submit appointment  
? Appointment saved in database  
? Confirmation email sent  
? Chat shows confirmation  
? All tests passing  
? No console errors  
? Professional user experience  

---

## Common Pitfalls to Avoid

? Forgetting to validate postal code ? county mapping  
? Allowing past dates in date picker  
? Not checking if time slot is already booked  
? Losing form data on page reload  
? Not sending confirmation email  
? Assuming single county per postal code  
? Not storing CreatedAt timestamp  
? Forgetting UTF-8 encoding for special characters  
? Not handling timezone differences  
? Assuming form data is always valid  

---

You now have everything needed to build a professional appointment scheduling system! ??

Start with Phase 1 and work through each phase in order. If you get stuck, reference the detailed guide: `APPOINTMENT_SCHEDULING_SERVICE_VS_RAG_DECISION.md`
