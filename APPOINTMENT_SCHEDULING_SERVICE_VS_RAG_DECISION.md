# Store Locator Appointment Scheduler: Service vs RAG Decision

## The Question
Should appointment scheduling be:
- **Part of the RAG/WebChat Agent** (conversational flow)
- **A Separate Service** (dedicated appointment logic)
- **Both** (hybrid approach)

---

## Analysis: RAG vs Service

### ? RAG/WebChat Alone Has Problems

**Why RAG isn't ideal for appointment scheduling:**

1. **Transactional Data Lost**
   - Claude can't store state between API calls
   - Each message is stateless
   - Can't reliably track "user selected Sangamon County"

2. **Database Operations Complex**
   - RAG is for reading/searching (embeddings)
   - Appointments need CRUD operations
   - Claude might suggest illogical data

3. **User Validation Issues**
   - "Did they enter a valid postal code?"
   - "Is that county actually served?"
   - Claude might accept invalid input

4. **Multi-Step Form Logic Hard**
   - Postal Code ? Validate ? County Selection ? Date Picker ? Confirm
   - Claude can suggest steps but can't enforce them
   - No guarantee user follows the flow

5. **Payment/Confirmation Problems**
   - Claude doesn't "confirm" appointments
   - Can't send confirmation emails reliably
   - No transaction audit trail

**Example Problem:**
```
User: "I want to schedule an appointment"
Claude: "Great! What's your postal code?"
User: "60601"
Claude: "That's in Cook County. What time works?"
User: "Next week"
Claude: "Perfect! I'll schedule that."
[Appointment never created - Claude only talked about it]
```

---

### ? Why a Service Makes More Sense

**For appointment scheduling, a dedicated service is better because:**

1. **State Management**
   ```csharp
   var session = new AppointmentSession
   {
       PostalCode = "60601",
       County = "Cook",
       Store = "Chicago Downtown",
       PreferredDate = DateTime.Parse("2025-01-15"),
       PreferredTime = "2:00 PM",
       CustomerName = "John Doe",
       Phone = "(312) 555-1234"
   };
   ```
   - Stores all info temporarily
   - Validates at each step
   - Can retry if validation fails

2. **Direct Database Operations**
   ```csharp
   // Service can directly:
   - Query available time slots
   - Create appointment in database
   - Send confirmation email
   - Manage calendar
   ```

3. **Form Validation**
   ```csharp
   // Validate postal code
   var counties = await GetCountiesForPostalCode(postalCode);
   if (!counties.Any())
       return "Postal code not served";
   
   // Validate store hours
   var store = await GetStoreByCounty(county);
   if (!store.IsOpen(preferredTime))
       return "Store closed at that time";
   ```

4. **Step-by-Step Flow Control**
   - Razor Pages form with built-in validation
   - Can't skip steps
   - Progressive disclosure (show next step only after current validates)

5. **Audit Trail**
   ```csharp
   new Appointment
   {
       PostalCode = "60601",
       County = "Cook",
       StoreId = storeId,
       CustomerName = "John",
       CustomerEmail = "john@example.com",
       CustomerPhone = "(312) 555-1234",
       PreferredDateTime = new DateTime(2025, 1, 15, 14, 0, 0),
       Status = AppointmentStatus.Pending,
       CreatedAt = DateTime.UtcNow
   }
   ```

---

## ? Recommended Architecture: Hybrid

Use **both** in a coordinated way:

### Flow:
```
1. User enters chat: "I want to schedule an appointment"
   ?
2. RAG/Claude recommends: "Let's find your nearest location!"
   ?
3. Claude says: "I'll connect you with our scheduling assistant"
   ?
4. Redirect to Appointment Service (Razor Pages form)
   ?
5. Service handles:
   - Postal code input + validation
   - County selection (dropdown from validated counties)
   - Store selection (shows phone/hours)
   - Date/time picker (only available slots)
   - Customer info collection
   - Confirmation
   ?
6. Appointment created in database
   ?
7. Confirmation email sent
   ?
8. Return user to chat with success message
```

---

## Implementation: Separate Appointment Service

### Create the Appointment Service

**File: `src/vectorapp.Application/Scheduling/AppointmentSchedulingService.cs`**

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Authorization;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.UI;
using vectorapp.Storage;

namespace vectorapp.Scheduling;

public interface IAppointmentSchedulingService
{
    /// <summary>
    /// Validate postal code and get available counties
    /// </summary>
    Task<GetCountiesForPostalCodeOutput> GetCountiesForPostalCodeAsync(string postalCode);

    /// <summary>
    /// Get store details for a county
    /// </summary>
    Task<GetStoreForCountyOutput> GetStoreForCountyAsync(string county);

    /// <summary>
    /// Get available time slots for a store on a given date
    /// </summary>
    Task<List<TimeSlotDto>> GetAvailableTimeSlotsAsync(Guid storeId, DateTime date);

    /// <summary>
    /// Create appointment
    /// </summary>
    Task<CreateAppointmentOutput> CreateAppointmentAsync(CreateAppointmentInput input);

    /// <summary>
    /// Get appointment details
    /// </summary>
    Task<AppointmentDto> GetAppointmentAsync(Guid appointmentId);
}

public class AppointmentSchedulingService : IAppointmentSchedulingService, ITransientDependency
{
    private readonly IRepository<PostalCodeCounty> _postalCodeCountyRepository;
    private readonly IRepository<Store> _storeRepository;
    private readonly IRepository<Appointment> _appointmentRepository;
    private readonly IEmailSender _emailSender;

    public AppointmentSchedulingService(
        IRepository<PostalCodeCounty> postalCodeCountyRepository,
        IRepository<Store> storeRepository,
        IRepository<Appointment> appointmentRepository,
        IEmailSender emailSender)
    {
        _postalCodeCountyRepository = postalCodeCountyRepository;
        _storeRepository = storeRepository;
        _appointmentRepository = appointmentRepository;
        _emailSender = emailSender;
    }

    /// <summary>
    /// Step 1: Validate postal code and get counties
    /// </summary>
    public async Task<GetCountiesForPostalCodeOutput> GetCountiesForPostalCodeAsync(string postalCode)
    {
        if (string.IsNullOrWhiteSpace(postalCode))
            throw new UserFriendlyException("Postal code is required.");

        var counties = await _postalCodeCountyRepository.GetAll()
            .Where(p => p.PostalCode == postalCode.Trim())
            .Select(p => p.County)
            .Distinct()
            .ToListAsync();

        if (!counties.Any())
            throw new UserFriendlyException($"Postal code {postalCode} is not in our service area.");

        return new GetCountiesForPostalCodeOutput
        {
            PostalCode = postalCode,
            Counties = counties,
            CountyCount = counties.Count,
            IsAmbiguous = counties.Count > 1
        };
    }

    /// <summary>
    /// Step 2: Get store for selected county
    /// </summary>
    public async Task<GetStoreForCountyOutput> GetStoreForCountyAsync(string county)
    {
        if (string.IsNullOrWhiteSpace(county))
            throw new UserFriendlyException("County is required.");

        var store = await _storeRepository.FirstOrDefaultAsync(s => s.County == county);

        if (store == null)
            throw new UserFriendlyException($"No store found for {county}.");

        return new GetStoreForCountyOutput
        {
            StoreId = store.StoreId,
            StoreName = store.StoreName,
            County = store.County,
            Address = store.Address,
            Phone = store.Phone,
            Email = store.Email,
            Hours = store.Hours,
            Services = store.Services
        };
    }

    /// <summary>
    /// Step 3: Get available time slots
    /// </summary>
    public async Task<List<TimeSlotDto>> GetAvailableTimeSlotsAsync(Guid storeId, DateTime date)
    {
        var store = await _storeRepository.GetAsync(storeId);

        // Get existing appointments for this date
        var existingAppointments = await _appointmentRepository.GetAll()
            .Where(a => a.StoreId == storeId && 
                        a.PreferredDateTime.Date == date.Date &&
                        a.Status != AppointmentStatus.Cancelled)
            .ToListAsync();

        // Generate time slots (e.g., 9 AM, 10 AM, 11 AM, etc.)
        var slots = new List<TimeSlotDto>();
        var startHour = 9;  // 9 AM
        var endHour = 17;   // 5 PM
        var slotDuration = 60; // 60 minutes

        for (int hour = startHour; hour < endHour; hour++)
        {
            var slotTime = date.Date.AddHours(hour);

            // Check if slot is already booked
            var isBooked = existingAppointments.Any(a =>
                a.PreferredDateTime.Hour == hour);

            if (!isBooked)
            {
                slots.Add(new TimeSlotDto
                {
                    DateTime = slotTime,
                    TimeString = slotTime.ToString("h:mm tt"),
                    IsAvailable = true
                });
            }
        }

        return slots;
    }

    /// <summary>
    /// Step 4: Create appointment
    /// </summary>
    public async Task<CreateAppointmentOutput> CreateAppointmentAsync(CreateAppointmentInput input)
    {
        // Validate all inputs
        if (string.IsNullOrWhiteSpace(input.PostalCode))
            throw new UserFriendlyException("Postal code is required.");
        if (string.IsNullOrWhiteSpace(input.County))
            throw new UserFriendlyException("County is required.");
        if (string.IsNullOrWhiteSpace(input.CustomerName))
            throw new UserFriendlyException("Customer name is required.");
        if (string.IsNullOrWhiteSpace(input.CustomerEmail) && 
            string.IsNullOrWhiteSpace(input.CustomerPhone))
            throw new UserFriendlyException("Email or phone is required.");
        if (input.PreferredDateTime < DateTime.UtcNow.AddHours(1))
            throw new UserFriendlyException("Please select a time at least 1 hour in the future.");

        // Verify postal code -> county mapping
        var counties = await _postalCodeCountyRepository.GetAll()
            .Where(p => p.PostalCode == input.PostalCode && p.County == input.County)
            .ToListAsync();

        if (!counties.Any())
            throw new UserFriendlyException("Invalid postal code / county combination.");

        // Get store
        var store = await _storeRepository.FirstOrDefaultAsync(s => s.County == input.County);
        if (store == null)
            throw new UserFriendlyException("Store not found for this county.");

        // Create appointment
        var appointment = new Appointment
        {
            AppointmentId = Guid.NewGuid(),
            StoreId = store.StoreId,
            PostalCode = input.PostalCode,
            County = input.County,
            CustomerName = input.CustomerName,
            CustomerEmail = input.CustomerEmail,
            CustomerPhone = input.CustomerPhone,
            PreferredDateTime = input.PreferredDateTime,
            Notes = input.Notes,
            Status = AppointmentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _appointmentRepository.InsertAsync(appointment);

        // Send confirmation email
        await SendConfirmationEmailAsync(appointment, store);

        return new CreateAppointmentOutput
        {
            AppointmentId = appointment.AppointmentId,
            ConfirmationNumber = appointment.AppointmentId.ToString("N").Substring(0, 8).ToUpper(),
            StoreName = store.StoreName,
            StorePhone = store.Phone,
            PreferredDateTime = appointment.PreferredDateTime,
            Message = $"Appointment scheduled for {appointment.PreferredDateTime:MMMM d, yyyy 'at' h:mm tt}"
        };
    }

    private async Task SendConfirmationEmailAsync(Appointment appointment, Store store)
    {
        if (string.IsNullOrEmpty(appointment.CustomerEmail))
            return;

        var emailBody = $@"
<h2>Appointment Confirmation</h2>
<p>Hi {appointment.CustomerName},</p>
<p>Your appointment has been scheduled!</p>

<h3>Appointment Details:</h3>
<ul>
    <li><strong>Date & Time:</strong> {appointment.PreferredDateTime:MMMM d, yyyy 'at' h:mm tt}</li>
    <li><strong>Location:</strong> {store.StoreName}</li>
    <li><strong>Address:</strong> {store.Address}</li>
    <li><strong>Phone:</strong> {store.Phone}</li>
    <li><strong>Confirmation #:</strong> {appointment.AppointmentId.ToString("N").Substring(0, 8).ToUpper()}</li>
</ul>

<p>If you need to reschedule or cancel, please call us at {store.Phone}.</p>
";

        // TODO: Send via email service
        // await _emailSender.SendAsync(appointment.CustomerEmail, "Appointment Confirmation", emailBody);
    }

    public async Task<AppointmentDto> GetAppointmentAsync(Guid appointmentId)
    {
        var appointment = await _appointmentRepository.GetAsync(appointmentId);
        var store = await _storeRepository.GetAsync(appointment.StoreId);

        return new AppointmentDto
        {
            AppointmentId = appointment.AppointmentId,
            StoreName = store.StoreName,
            StorePhone = store.Phone,
            StoreEmail = store.Email,
            CustomerName = appointment.CustomerName,
            CustomerEmail = appointment.CustomerEmail,
            CustomerPhone = appointment.CustomerPhone,
            PreferredDateTime = appointment.PreferredDateTime,
            Status = appointment.Status.ToString()
        };
    }
}
```

### DTOs

**File: `src/vectorapp.Application.Shared/Scheduling/AppointmentSchedulingDtos.cs`**

```csharp
using System;
using System.Collections.Generic;

namespace vectorapp.Scheduling;

// Input DTOs
public class CreateAppointmentInput
{
    public string PostalCode { get; set; }
    public string County { get; set; }
    public string CustomerName { get; set; }
    public string CustomerEmail { get; set; }
    public string CustomerPhone { get; set; }
    public DateTime PreferredDateTime { get; set; }
    public string Notes { get; set; }
}

// Output DTOs
public class GetCountiesForPostalCodeOutput
{
    public string PostalCode { get; set; }
    public List<string> Counties { get; set; }
    public int CountyCount { get; set; }
    public bool IsAmbiguous { get; set; }
}

public class GetStoreForCountyOutput
{
    public Guid StoreId { get; set; }
    public string StoreName { get; set; }
    public string County { get; set; }
    public string Address { get; set; }
    public string Phone { get; set; }
    public string Email { get; set; }
    public string Hours { get; set; }
    public string Services { get; set; }
}

public class CreateAppointmentOutput
{
    public Guid AppointmentId { get; set; }
    public string ConfirmationNumber { get; set; }
    public string StoreName { get; set; }
    public string StorePhone { get; set; }
    public DateTime PreferredDateTime { get; set; }
    public string Message { get; set; }
}

public class AppointmentDto
{
    public Guid AppointmentId { get; set; }
    public string StoreName { get; set; }
    public string StorePhone { get; set; }
    public string StoreEmail { get; set; }
    public string CustomerName { get; set; }
    public string CustomerEmail { get; set; }
    public string CustomerPhone { get; set; }
    public DateTime PreferredDateTime { get; set; }
    public string Status { get; set; }
}

public class TimeSlotDto
{
    public DateTime DateTime { get; set; }
    public string TimeString { get; set; }
    public bool IsAvailable { get; set; }
}
```

### Core Entities

**File: `src/vectorapp.Core/Scheduling/Appointment.cs`**

```csharp
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities;

namespace vectorapp.Storage;

[Table("Appointments")]
public class Appointment : Entity
{
    [Key]
    public Guid AppointmentId { get; set; }

    public Guid StoreId { get; set; }

    [StringLength(10)]
    public string PostalCode { get; set; }

    [StringLength(100)]
    public string County { get; set; }

    [StringLength(200)]
    public string CustomerName { get; set; }

    [StringLength(255)]
    public string CustomerEmail { get; set; }

    [StringLength(20)]
    public string CustomerPhone { get; set; }

    public DateTime PreferredDateTime { get; set; }

    [StringLength(1000)]
    public string Notes { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

public enum AppointmentStatus
{
    Pending = 0,
    Confirmed = 1,
    Completed = 2,
    Cancelled = 3,
    NoShow = 4
}
```

---

## Razor Pages UI (Step-by-Step Form)

**File: `src/vectorapp.Web.Host/Pages/Appointments/Schedule.cshtml`**

```html
@page
@model ScheduleAppointmentModel
@{
    ViewData["Title"] = "Schedule Appointment";
}

<div class="container mt-5">
    <h1>Schedule Your Appointment</h1>
    <div class="row">
        <div class="col-md-8">
            <!-- Step 1: Postal Code -->
            <div class="card mb-4">
                <div class="card-header">
                    <h5>Step 1: Enter Your Postal Code</h5>
                </div>
                <div class="card-body">
                    <form id="postalCodeForm" method="post" asp-page-handler="GetCounties">
                        <div class="form-group">
                            <label for="postalCode">Postal Code:</label>
                            <input type="text" class="form-control" id="postalCode" 
                                   name="postalCode" placeholder="e.g., 60601" 
                                   required maxlength="10">
                        </div>
                        <button type="submit" class="btn btn-primary">Find Your Area</button>
                    </form>
                </div>
            </div>

            <!-- Step 2: County Selection (shown if ambiguous) -->
            @if (Model.Counties?.Count > 1)
            {
                <div class="card mb-4">
                    <div class="card-header">
                        <h5>Step 2: Select Your County</h5>
                    </div>
                    <div class="card-body">
                        <p>This postal code serves multiple counties. Choose yours:</p>
                        <form id="countyForm" method="post" asp-page-handler="GetStore">
                            <div class="form-group">
                                <select class="form-control" id="county" name="county" required onchange="this.form.submit()">
                                    <option value="">-- Select County --</option>
                                    @foreach (var county in Model.Counties)
                                    {
                                        <option value="@county">@county County</option>
                                    }
                                </select>
                            </div>
                        </form>
                    </div>
                </div>
            }

            <!-- Step 3: Store Info & Date/Time Selection -->
            @if (Model.SelectedStore != null)
            {
                <div class="card mb-4">
                    <div class="card-header">
                        <h5>Step 3: Our Location & Available Times</h5>
                    </div>
                    <div class="card-body">
                        <div class="store-info mb-4 p-3 bg-light">
                            <h6>@Model.SelectedStore.StoreName</h6>
                            <p>
                                @Model.SelectedStore.Address<br>
                                <strong>Phone:</strong> <a href="tel:@Model.SelectedStore.Phone">@Model.SelectedStore.Phone</a><br>
                                <strong>Hours:</strong> @Model.SelectedStore.Hours
                            </p>
                        </div>

                        <form id="dateTimeForm" method="post" asp-page-handler="GetTimeSlots">
                            <input type="hidden" name="county" value="@Model.SelectedCounty">
                            <div class="form-group">
                                <label for="appointmentDate">Preferred Date:</label>
                                <input type="date" class="form-control" id="appointmentDate" 
                                       name="appointmentDate" required 
                                       min="@DateTime.Now.AddDays(1).ToString("yyyy-MM-dd")">
                            </div>
                            <button type="submit" class="btn btn-info">View Available Times</button>
                        </form>
                    </div>
                </div>
            }

            <!-- Step 4: Time Slot Selection -->
            @if (Model.TimeSlots?.Count > 0)
            {
                <div class="card mb-4">
                    <div class="card-header">
                        <h5>Step 4: Select Your Time</h5>
                    </div>
                    <div class="card-body">
                        <form id="timeForm" method="post" asp-page-handler="SelectTime">
                            <input type="hidden" name="county" value="@Model.SelectedCounty">
                            <input type="hidden" name="appointmentDate" value="@Model.SelectedDate">
                            
                            <div class="time-slots">
                                @foreach (var slot in Model.TimeSlots)
                                {
                                    <div class="form-check">
                                        <input class="form-check-input" type="radio" 
                                               name="selectedTime" id="time_@slot.TimeString" 
                                               value="@slot.DateTime" required>
                                        <label class="form-check-label" for="time_@slot.TimeString">
                                            @slot.TimeString
                                        </label>
                                    </div>
                                }
                            </div>
                            <button type="submit" class="btn btn-info mt-3">Continue</button>
                        </form>
                    </div>
                </div>
            }

            <!-- Step 5: Customer Info -->
            @if (!string.IsNullOrEmpty(Model.SelectedTime))
            {
                <div class="card mb-4">
                    <div class="card-header">
                        <h5>Step 5: Your Contact Information</h5>
                    </div>
                    <div class="card-body">
                        <form id="customerForm" method="post" asp-page-handler="CreateAppointment">
                            <input type="hidden" name="county" value="@Model.SelectedCounty">
                            <input type="hidden" name="postalCode" value="@Model.PostalCode">
                            <input type="hidden" name="preferredDateTime" value="@Model.SelectedDateTime">
                            
                            <div class="form-group">
                                <label for="customerName">Your Name *</label>
                                <input type="text" class="form-control" id="customerName" 
                                       name="customerName" placeholder="John Doe" required>
                            </div>

                            <div class="form-group">
                                <label for="customerEmail">Email Address</label>
                                <input type="email" class="form-control" id="customerEmail" 
                                       name="customerEmail" placeholder="john@example.com">
                            </div>

                            <div class="form-group">
                                <label for="customerPhone">Phone Number *</label>
                                <input type="tel" class="form-control" id="customerPhone" 
                                       name="customerPhone" placeholder="(312) 555-0123" required>
                            </div>

                            <div class="form-group">
                                <label for="notes">Appointment Notes (Optional)</label>
                                <textarea class="form-control" id="notes" name="notes" 
                                          rows="3" placeholder="Tell us about your needs..."></textarea>
                            </div>

                            <button type="submit" class="btn btn-success btn-lg">
                                Schedule Appointment
                            </button>
                        </form>
                    </div>
                </div>
            }

            <!-- Confirmation -->
            @if (Model.ConfirmationResult != null)
            {
                <div class="alert alert-success" role="alert">
                    <h4 class="alert-heading">Appointment Scheduled!</h4>
                    <p>Confirmation #: <strong>@Model.ConfirmationResult.ConfirmationNumber</strong></p>
                    <p>@Model.ConfirmationResult.Message</p>
                    <hr>
                    <p>
                        <strong>Store:</strong> @Model.ConfirmationResult.StoreName<br>
                        <strong>Phone:</strong> <a href="tel:@Model.ConfirmationResult.StorePhone">@Model.ConfirmationResult.StorePhone</a>
                    </p>
                </div>
            }
        </div>
    </div>
</div>
```

**File: `src/vectorapp.Web.Host/Pages/Appointments/Schedule.cshtml.cs`**

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using vectorapp.Scheduling;

namespace vectorapp.Web.Pages.Appointments;

public class ScheduleAppointmentModel : PageModel
{
    private readonly IAppointmentSchedulingService _appointmentService;

    public ScheduleAppointmentModel(IAppointmentSchedulingService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    // Current Form State
    public string PostalCode { get; set; }
    public List<string> Counties { get; set; }
    public string SelectedCounty { get; set; }
    public GetStoreForCountyOutput SelectedStore { get; set; }
    public string SelectedDate { get; set; }
    public List<TimeSlotDto> TimeSlots { get; set; }
    public string SelectedTime { get; set; }
    public DateTime SelectedDateTime { get; set; }
    public CreateAppointmentOutput ConfirmationResult { get; set; }

    public void OnGet()
    {
        // Page loads fresh
    }

    // Step 1: Get Counties
    public async Task<IActionResult> OnPostGetCountiesAsync(string postalCode)
    {
        if (string.IsNullOrEmpty(postalCode))
        {
            ModelState.AddModelError("", "Postal code is required.");
            return Page();
        }

        try
        {
            this.PostalCode = postalCode;
            var result = await _appointmentService.GetCountiesForPostalCodeAsync(postalCode);
            this.Counties = result.Counties;

            if (!result.IsAmbiguous)
            {
                // Auto-select if only one county
                this.SelectedCounty = result.Counties.First();
                return await OnPostGetStoreAsync(this.SelectedCounty);
            }
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", ex.Message);
        }

        return Page();
    }

    // Step 2: Get Store
    public async Task<IActionResult> OnPostGetStoreAsync(string county)
    {
        if (string.IsNullOrEmpty(county))
        {
            ModelState.AddModelError("", "County is required.");
            return Page();
        }

        try
        {
            this.SelectedCounty = county;
            this.SelectedStore = await _appointmentService.GetStoreForCountyAsync(county);
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", ex.Message);
        }

        return Page();
    }

    // Step 3: Get Time Slots
    public async Task<IActionResult> OnPostGetTimeSlotsAsync(string county, string appointmentDate)
    {
        try
        {
            this.SelectedCounty = county;
            this.SelectedDate = appointmentDate;

            var date = DateTime.Parse(appointmentDate);
            this.SelectedStore = await _appointmentService.GetStoreForCountyAsync(county);
            this.TimeSlots = await _appointmentService.GetAvailableTimeSlotsAsync(
                this.SelectedStore.StoreId, date);
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", ex.Message);
        }

        return Page();
    }

    // Step 4: Select Time (just stores selection, progresses to form)
    public IActionResult OnPostSelectTimeAsync(string county, string appointmentDate, string selectedTime)
    {
        this.SelectedCounty = county;
        this.SelectedDate = appointmentDate;
        this.SelectedTime = selectedTime;
        this.SelectedDateTime = DateTime.Parse(selectedTime);
        return Page();
    }

    // Step 5: Create Appointment
    public async Task<IActionResult> OnPostCreateAppointmentAsync(
        string postalCode,
        string county,
        DateTime preferredDateTime,
        string customerName,
        string customerEmail,
        string customerPhone,
        string notes)
    {
        try
        {
            var input = new CreateAppointmentInput
            {
                PostalCode = postalCode,
                County = county,
                CustomerName = customerName,
                CustomerEmail = customerEmail,
                CustomerPhone = customerPhone,
                PreferredDateTime = preferredDateTime,
                Notes = notes
            };

            this.ConfirmationResult = await _appointmentService.CreateAppointmentAsync(input);
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", ex.Message);
        }

        return Page();
    }
}
```

---

## Integration with RAG Chat

### Modify WebChatAgentExecutor to Direct to Appointment Scheduler

```csharp
// In WebChatAgentExecutor.cs - Add to ExpandQuery

private string ExpandQuery(string query)
{
    var queryLower = query.ToLower().Trim();

    return queryLower switch
    {
        // ... existing expansions ...

        // APPOINTMENT SCHEDULING
        "appointment" or "schedule" or "book" => 
            "schedule appointment book time store hours",
        
        "schedule appointment" or "book appointment" => 
            "I can help you schedule an appointment. Let me connect you to our scheduling system.",

        _ => query
    };
}

// Add new method to handle appointment requests
private async Task<AgentResponseDto> HandleAppointmentRequestAsync(Dataset dataset, string userPrompt)
{
    return new WebChatAgentResponseDto
    {
        Success = true,
        MessageText = @"I'd be happy to help you schedule an appointment! 

To find your nearest location and schedule a time, I'm going to connect you with our appointment scheduler. 

Please click the button below to get started:

[Schedule Appointment](/appointments/schedule)

Our scheduling system will guide you through:
1. Entering your postal code
2. Selecting your county
3. Choosing your preferred date and time
4. Confirming your appointment

You can also call us directly at any of our store locations.",
        UserPrompt = userPrompt,
        HasData = true
    };
}
```

---

## Architecture Decision: Why This is Better

| Aspect | RAG Only | Service Only | **Hybrid (Recommended)** |
|--------|----------|--------------|--------------------------|
| **Conversational** | ? Natural | ? Robotic | ? Natural flow into form |
| **State Management** | ? Stateless | ? Persistent | ? Form maintains state |
| **Validation** | ? Unreliable | ? Strict | ? Strict where needed |
| **Database CRUD** | ? Unsafe | ? Safe | ? Safe |
| **User Experience** | ?? Confusing | ? Clear | ? Clear & engaging |
| **Audit Trail** | ? None | ? Full | ? Full |
| **Error Recovery** | ? Lost | ? Saved | ? Saved |

---

## Summary

### Use the Service (Not RAG) For:
- ? Appointment scheduling
- ? Form submissions
- ? Payment processing
- ? Account creation
- ? Data that needs validation and storage

### Use RAG (Not Service) For:
- ? General questions ("What's your warranty?")
- ? Information retrieval ("Tell me about vinyl windows")
- ? Guidance ("How do I prepare my home?")
- ? Browsing ("Show me your options")

### Use Both For:
- ? Appointment scheduling flow
  - Chat: "Hello! Help me find a store"
  - RAG: Recommends locations, handles questions
  - Service: Handles the actual scheduling
  - Chat: Confirms appointment back to user

**This gives you the best of both worlds!** ??
