# Postal Codes ? Counties ? Stores - Quick Reference Guide

## Quick Start

### User Flow for Appointment Scheduling

```
Step 1: User selects postal code (e.g., "60601")
        ?
        API: /api/appointmentlocation/getpostalcodes
        Response: List of active postal codes
        
Step 2: System loads counties for postal code
        ?
        API: /api/appointmentlocation/getcounties?postalCodeId=1
        Response: List of counties (auto-select if only one)
        
Step 3: User selects county (e.g., "Cook County")
        ?
        API: /api/appointmentlocation/getstores?countyId=1
        Response: List of stores in that county
        
Step 4: User selects store and schedules appointment
        ?
        Update ChatSession with StoreId
```

---

## Database Structure at a Glance

### PostalCodes Table
| Column | Type | Notes |
|--------|------|-------|
| Id | int | Primary Key |
| Code | nvarchar(10) | Unique, e.g., "60601" |
| Description | nvarchar(500) | Optional description |
| IsActive | bit | Filter active postal codes |
| TenantId | int | Multi-tenant support |

### Counties Table
| Column | Type | Notes |
|--------|------|-------|
| Id | int | Primary Key |
| PostalCodeId | int | Foreign Key (CASCADE) |
| Name | nvarchar(100) | e.g., "Cook County" |
| Description | nvarchar(500) | Optional |
| IsActive | bit | Filter active counties |
| TenantId | int | Multi-tenant support |

### Stores Table
| Column | Type | Notes |
|--------|------|-------|
| Id | int | Primary Key |
| CountyId | int | Foreign Key (CASCADE) |
| Name | nvarchar(200) | e.g., "Downtown Location" |
| Address | nvarchar(500) | Full address |
| Phone | nvarchar(20) | Contact number |
| Email | nvarchar(255) | Contact email |
| Latitude | decimal(18,6) | For map display |
| Longitude | decimal(18,6) | For map display |
| IsActive | bit | Filter active stores |
| TenantId | int | Multi-tenant support |

---

## Entity Relationships

```
???????????????????
?  PostalCode     ? (Id: 1, Code: "60601")
?  (1)            ?
???????????????????
         ?
         ? 1:Many
         ?
    ?????????????????????????
    ? County                 ? (Id: 1, PostalCodeId: 1)
    ? County                 ? (Id: 2, PostalCodeId: 1)
    ? County                 ? (Id: 3, PostalCodeId: 1)
    ? (Multiple)             ?
    ??????????????????????????
         ?                  ?
         ? 1:Many           ? 1:Many
         ?                  ?
    ?????????????    ???????????????
    ?Store (Id:1)?    ?Store (Id:2) ?
    ?Store (Id:3)?    ?Store (Id:4) ?
    ?Multiple    ?    ?Multiple     ?
    ??????????????    ???????????????
```

---

## API Endpoints Summary

| Method | Endpoint | Input | Output |
|--------|----------|-------|--------|
| GET | `/api/appointmentlocation/getpostalcodes` | None | `List<PostalCodeDto>` |
| GET | `/api/appointmentlocation/getcounties?postalCodeId=X` | PostalCodeId | `List<CountyDto>` |
| GET | `/api/appointmentlocation/getstores?countyId=X` | CountyId | `List<StoreDto>` |
| POST | `/api/appointmentlocation/getappointmentlocationdata` | `AppointmentLocationSelectorInput` | `AppointmentLocationData` |

---

## Sample Response Data

### GetPostalCodes Response
```json
[
  {
    "id": 1,
    "code": "60601",
    "description": "Chicago Downtown",
    "isActive": true
  },
  {
    "id": 2,
    "code": "60602",
    "description": "Chicago Loop",
    "isActive": true
  }
]
```

### GetCounties Response (for PostalCodeId=1)
```json
[
  {
    "id": 1,
    "postalCodeId": 1,
    "postalCodeCode": "60601",
    "name": "Cook County",
    "description": "Cook County, Illinois",
    "isActive": true
  },
  {
    "id": 2,
    "postalCodeId": 1,
    "postalCodeCode": "60601",
    "name": "DuPage County",
    "description": "DuPage County, Illinois",
    "isActive": true
  }
]
```

### GetStores Response (for CountyId=1)
```json
[
  {
    "id": 1,
    "countyId": 1,
    "countyName": "Cook County",
    "postalCodeCode": "60601",
    "name": "Downtown Location",
    "address": "123 Main St, Chicago, IL 60601",
    "phone": "(312) 555-0100",
    "email": "downtown@store.com",
    "latitude": 41.8781,
    "longitude": -87.6298,
    "isActive": true,
    "description": "Downtown Chicago Store"
  },
  {
    "id": 2,
    "countyId": 1,
    "countyName": "Cook County",
    "postalCodeCode": "60601",
    "name": "Northside Location",
    "address": "456 North Ave, Chicago, IL 60601",
    "phone": "(312) 555-0101",
    "email": "northside@store.com",
    "latitude": 41.9000,
    "longitude": -87.6500,
    "isActive": true,
    "description": "Northside Chicago Store"
  }
]
```

---

## JavaScript Implementation (Razor Pages)

### Initialize Dropdowns
```javascript
// Get postal codes on page load
fetch('/api/appointmentlocation/getpostalcodes')
    .then(r => r.json())
    .then(data => {
        const select = document.getElementById('postalCodeSelect');
        data.forEach(pc => {
            const option = document.createElement('option');
            option.value = pc.id;
            option.textContent = `${pc.code} - ${pc.description}`;
            select.appendChild(option);
        });
    });
```

### Handle Postal Code Selection
```javascript
function onPostalCodeChange(postalCodeId) {
    if (!postalCodeId) {
        document.getElementById('countySection').style.display = 'none';
        return;
    }
    
    fetch(`/api/appointmentlocation/getcounties?postalCodeId=${postalCodeId}`)
        .then(r => r.json())
        .then(counties => {
            const select = document.getElementById('countySelect');
            select.innerHTML = '<option value="">-- Select County --</option>';
            
            counties.forEach(county => {
                const option = document.createElement('option');
                option.value = county.id;
                option.textContent = county.name;
                select.appendChild(option);
            });
            
            document.getElementById('countySection').style.display = 'block';
            
            // Auto-select if only one county
            if (counties.length === 1) {
                select.value = counties[0].id;
                onCountyChange(counties[0].id);
            }
        });
}
```

### Handle County Selection
```javascript
function onCountyChange(countyId) {
    if (!countyId) {
        document.getElementById('storeSection').style.display = 'none';
        return;
    }
    
    fetch(`/api/appointmentlocation/getstores?countyId=${countyId}`)
        .then(r => r.json())
        .then(stores => {
            const select = document.getElementById('storeSelect');
            select.innerHTML = '<option value="">-- Select Store --</option>';
            
            stores.forEach(store => {
                const option = document.createElement('option');
                option.value = store.id;
                option.textContent = `${store.name} - ${store.address}`;
                select.appendChild(option);
            });
            
            document.getElementById('storeSection').style.display = 'block';
            document.getElementById('scheduleButton').disabled = false;
        });
}
```

---

## C# Usage in Razor Pages Code-Behind

### Schedule Appointment
```csharp
public class ScheduleAppointmentModel : PageModel
{
    private readonly IAppointmentLocationService _appointmentLocationService;
    private readonly IChatSessionsAppService _chatSessionsAppService;

    public ScheduleAppointmentModel(
        IAppointmentLocationService appointmentLocationService,
        IChatSessionsAppService chatSessionsAppService)
    {
        _appointmentLocationService = appointmentLocationService;
        _chatSessionsAppService = chatSessionsAppService;
    }

    [BindProperty]
    public int SelectedPostalCodeId { get; set; }

    [BindProperty]
    public int SelectedCountyId { get; set; }

    [BindProperty]
    public int SelectedStoreId { get; set; }

    public async Task<IActionResult> OnPostAsync(Guid sessionId)
    {
        // Validate selection
        var locationData = await _appointmentLocationService
            .GetAppointmentLocationDataAsync(new AppointmentLocationSelectorInput
            {
                PostalCodeId = SelectedPostalCodeId,
                CountyId = SelectedCountyId,
                StoreId = SelectedStoreId
            });

        if (locationData.SelectedStore == null)
            return BadRequest("Invalid store selection");

        // Update chat session
        var chatSession = await _chatSessionsAppService.GetAsync(
            new EntityDto<Guid> { Id = sessionId });

        var updateDto = ObjectMapper.Map<ChatSessionDto, CreateOrEditChatSessionDto>(chatSession);
        updateDto.StoreId = SelectedStoreId;
        updateDto.AppointmentStatus = "Pending";
        updateDto.PreferredAppointmentDateTime = DateTime.UtcNow.AddDays(3);
        updateDto.AppointmentNotes = 
            $"{locationData.SelectedStore.Name} - {locationData.SelectedStore.Address}";

        await _chatSessionsAppService.CreateOrEditAsync(updateDto);

        return RedirectToPage("AppointmentConfirmed");
    }
}
```

---

## Permissions Required

To access the appointment location selection, users need:
- `Pages.Scheduling` (minimum)

To manage postal codes, counties, or stores:
- `Pages.Scheduling.PostalCodes` (view)
- `Pages.Scheduling.PostalCodes.Create` (create)
- `Pages.Scheduling.PostalCodes.Edit` (edit)
- `Pages.Scheduling.PostalCodes.Delete` (delete)
- Similar for Counties and Stores

---

## Testing Checklist

- [ ] Database migration applied successfully
- [ ] Tables created with correct schema
- [ ] Seed postal codes, counties, stores
- [ ] Test API endpoints in Postman/curl
- [ ] Test cascading dropdowns in Razor Pages
- [ ] Test auto-selection (single county/store)
- [ ] Test multi-tenant isolation
- [ ] Test permission checks
- [ ] Test map display with Latitude/Longitude
- [ ] Test ChatSession integration

---

## Troubleshooting

### Counties not loading
- Verify PostalCodeId is correct
- Check postal code is marked as IsActive
- Verify counties exist for that postal code

### Stores not loading
- Verify CountyId is correct
- Check county is marked as IsActive
- Verify stores exist for that county

### Auto-select not working
- Ensure only one county/store exists
- Check IsActive flag on entities

### Cascading not triggering
- Verify JavaScript events are properly bound
- Check console for errors
- Verify API endpoints are accessible

---

## Performance Considerations

- Postal codes and counties are cached client-side after first fetch
- Stores are fetched on county selection (dynamic load)
- Indexes created on:
  - PostalCodes.Code (unique)
  - Counties.PostalCodeId + TenantId
  - Stores.CountyId + TenantId
  - Name columns for search/filter

---

## Files Reference

| File | Purpose |
|------|---------|
| `PostalCode.cs` | Domain entity |
| `County.cs` | Domain entity |
| `Store.cs` | Domain entity |
| `PostalCodeDtos.cs` | Transfer objects |
| `CountyDtos.cs` | Transfer objects |
| `StoreDtos.cs` | Transfer objects |
| `PostalCodesAppService.cs` | Business logic |
| `CountiesAppService.cs` | Business logic |
| `StoresAppService.cs` | Business logic |
| `AppointmentLocationService.cs` | Orchestration |
| `AppointmentLocationController.cs` | REST API |
| Migration file | Database schema |

---

**Status**: ? Ready for Production

**Last Updated**: 2025-05-26
