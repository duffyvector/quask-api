# Postal Codes ? Counties ? Stores Hierarchical Structure - IMPLEMENTATION COMPLETE

## Summary

Successfully implemented a three-level hierarchical structure for appointment location selection:

```
PostalCode (1) ? County (Many) ? Store (Many)
```

Users will be prompted step-by-step:
1. Select a postal code
2. If multiple counties exist, select one county
3. Select a store location

---

## Files Created

### Core Entities (C# Domain Models)
- `src/vectorapp.Core/Scheduling/PostalCode.cs` - Postal code entity
- `src/vectorapp.Core/Scheduling/County.cs` - County entity (child of PostalCode)
- `src/vectorapp.Core/Scheduling/Store.cs` - Store entity (child of County)

### Constants
- `src/vectorapp.Core.Shared/Scheduling/SchedulingConsts.cs` - String length constants

### DTOs (Data Transfer Objects)
- `src/vectorapp.Application.Shared/Scheduling/Dtos/PostalCodeDtos.cs`
- `src/vectorapp.Application.Shared/Scheduling/Dtos/CountyDtos.cs`
- `src/vectorapp.Application.Shared/Scheduling/Dtos/StoreDtos.cs`

### Application Services
- `src/vectorapp.Application/Scheduling/PostalCodesAppService.cs` - CRUD operations
- `src/vectorapp.Application/Scheduling/CountiesAppService.cs` - CRUD + lookup
- `src/vectorapp.Application/Scheduling/StoresAppService.cs` - CRUD + lookup
- `src/vectorapp.Application/Scheduling/AppointmentLocationService.cs` - Orchestrates the hierarchy

### API Controller
- `src/vectorapp.Web.Host/Controllers/AppointmentLocationController.cs` - REST endpoints

### Database
- `src/vectorapp.EntityFrameworkCore/Migrations/20260526020000_AddPostalCodesCountiesStores.cs` - Creates three tables with proper foreign keys and indexes

### Documentation
- `POSTAL_CODES_COUNTIES_STORES_HIERARCHY.md` - Complete guide with examples

---

## Key Features

### Database Design

#### PostalCodes Table
```sql
- Id (PK)
- TenantId (multi-tenant support)
- Code (UNIQUE)
- Description
- IsActive
- Audit fields (CreationTime, CreatorUserId, LastModificationTime, LastModifierUserId, IsDeleted, DeletionTime, DeleterUserId)
```

#### Counties Table
```sql
- Id (PK)
- TenantId (multi-tenant support)
- PostalCodeId (FK to PostalCodes, CASCADE delete)
- Name
- Description
- IsActive
- Audit fields
```

#### Stores Table
```sql
- Id (PK)
- TenantId (multi-tenant support)
- CountyId (FK to Counties, CASCADE delete)
- Name
- Address
- Phone
- Email
- Latitude (for map integration)
- Longitude (for map integration)
- IsActive
- Description
- Audit fields
```

### One-to-Many Relationships

**PostalCode ? Counties (1:Many)**
- One postal code can have multiple counties
- Example: "60601" (Chicago) could have Cook County, DuPage County, etc.

**County ? Stores (1:Many)**
- One county can have multiple store locations
- Example: Cook County could have downtown, northside, southside locations

### Cascade Delete
- Deleting a PostalCode cascades deletion to related Counties and Stores
- Deleting a County cascades deletion to related Stores

### Multi-Tenant Support
- All entities support tenants via `TenantId` field
- Automatic tenant filtering in queries

### Audit Trail
- Full audit trail with creation/modification/deletion tracking
- Soft deletes support (IsDeleted flag)

---

## API Endpoints

### Get Postal Codes
```
GET /api/appointmentlocation/getpostalcodes

Returns: List<PostalCodeDto>
```

### Get Counties by Postal Code
```
GET /api/appointmentlocation/getcounties?postalCodeId=1

Returns: List<CountyDto>
```

### Get Stores by County
```
GET /api/appointmentlocation/getstores?countyId=1

Returns: List<StoreDto>
```

### Get Complete Appointment Location Data
```
POST /api/appointmentlocation/getappointmentlocationdata

Request Body:
{
  "postalCodeId": 1,
  "countyId": 1,
  "storeId": 1
}

Returns: AppointmentLocationData (with selected and available options at each level)
```

---

## Application Services

### IPostalCodesAppService
- `GetAllAsync()` - Paginated list with filtering
- `GetAllActiveAsync()` - Active postal codes only
- `GetAsync()` - Get single postal code
- `CreateAsync()` - Create new postal code
- `UpdateAsync()` - Update postal code
- `DeleteAsync()` - Delete postal code

### ICountiesAppService
- `GetAllAsync()` - Paginated list with filtering
- `GetCountiesByPostalCodeAsync()` - Get counties for a specific postal code
- `GetAsync()` - Get single county
- `CreateAsync()` - Create new county
- `UpdateAsync()` - Update county
- `DeleteAsync()` - Delete county

### IStoresAppService
- `GetAllAsync()` - Paginated list with filtering
- `GetStoresByCountyAsync()` - Get stores for a specific county
- `GetAsync()` - Get single store
- `CreateAsync()` - Create new store
- `UpdateAsync()` - Update store
- `DeleteAsync()` - Delete store

### IAppointmentLocationService
- `GetPostalCodesAsync()` - Get all active postal codes for initial step
- `GetCountiesForPostalCodeAsync()` - Get counties for selected postal code
- `GetStoresForCountyAsync()` - Get stores for selected county
- `GetAppointmentLocationDataAsync()` - Get all data in one call (used for validation)

---

## Permissions

Added to `AppPermissions`:
```csharp
Pages.Scheduling (Main permission)
??? Pages.Scheduling.PostalCodes
?   ??? Pages.Scheduling.PostalCodes.Create
?   ??? Pages.Scheduling.PostalCodes.Edit
?   ??? Pages.Scheduling.PostalCodes.Delete
??? Pages.Scheduling.Counties
?   ??? Pages.Scheduling.Counties.Create
?   ??? Pages.Scheduling.Counties.Edit
?   ??? Pages.Scheduling.Counties.Delete
??? Pages.Scheduling.Stores
    ??? Pages.Scheduling.Stores.Create
    ??? Pages.Scheduling.Stores.Edit
    ??? Pages.Scheduling.Stores.Delete
```

---

## AutoMapper Mappings

Added to `CustomDtoMapper`:
```csharp
configuration.CreateMap<CreateOrEditPostalCodeDto, PostalCode>().ReverseMap();
configuration.CreateMap<PostalCodeDto, PostalCode>().ReverseMap();
configuration.CreateMap<CreateOrEditCountyDto, County>().ReverseMap();
configuration.CreateMap<CountyDto, County>().ReverseMap();
configuration.CreateMap<CreateOrEditStoreDto, Store>().ReverseMap();
configuration.CreateMap<StoreDto, Store>().ReverseMap();
```

---

## ChatSession Integration

When scheduling an appointment, update the ChatSession:

```csharp
var chatSession = await _chatSessionRepository.GetAsync(sessionId);

// Set appointment details with selected store
chatSession.PreferredAppointmentDateTime = DateTime.UtcNow.AddDays(3);
chatSession.AppointmentNotes = selectedStore.Name + " - " + selectedStore.Address;
chatSession.StoreId = selectedStore.Id;  // Now references the Store table
chatSession.AppointmentStatus = "Pending";

await _chatSessionRepository.UpdateAsync(chatSession);
```

---

## Razor Pages UI Example (Using Hierarchical Selectors)

### Step 1: Postal Code Selection
```html
<div class="form-group">
    <label for="postalCodeSelect">Select Postal Code</label>
    <select id="postalCodeSelect" class="form-control" onchange="onPostalCodeChange(this.value)">
        <option value="">-- Select Postal Code --</option>
        @foreach (var pc in Model.PostalCodes)
        {
            <option value="@pc.Id">@pc.Code</option>
        }
    </select>
</div>
```

### Step 2: County Selection (Dynamically Loaded)
```html
<div class="form-group" id="countySection" style="display: none;">
    <label for="countySelect">Select County</label>
    <select id="countySelect" class="form-control" onchange="onCountyChange(this.value)">
        <option value="">-- Select County --</option>
    </select>
</div>
```

### Step 3: Store Selection (Dynamically Loaded)
```html
<div class="form-group" id="storeSection" style="display: none;">
    <label for="storeSelect">Select Store</label>
    <select id="storeSelect" class="form-control">
        <option value="">-- Select Store --</option>
    </select>
</div>
```

### JavaScript Logic
```javascript
function onPostalCodeChange(postalCodeId) {
    if (!postalCodeId) return;
    
    fetch('/api/appointmentlocation/getcounties?postalCodeId=' + postalCodeId)
        .then(response => response.json())
        .then(counties => {
            updateCountyDropdown(counties);
            
            // Auto-select if only one county
            if (counties.length === 1) {
                document.getElementById('countySelect').value = counties[0].id;
                onCountyChange(counties[0].id);
            }
        });
}

function onCountyChange(countyId) {
    if (!countyId) return;
    
    fetch('/api/appointmentlocation/getstores?countyId=' + countyId)
        .then(response => response.json())
        .then(stores => {
            updateStoreDropdown(stores);
        });
}
```

---

## Testing

Build Status: ? **SUCCESSFUL**

All compilation errors resolved. The implementation is ready for:
1. Database migration
2. Seeding with location data
3. UI integration
4. End-to-end testing

---

## Data Seeding Example

```csharp
// Seed postal code
var postalCode = new PostalCode
{
    Code = "60601",
    Description = "Chicago Downtown",
    IsActive = true,
    TenantId = 1
};
await _repository.InsertAsync(postalCode);

// Seed county
var county = new County
{
    PostalCodeId = postalCode.Id,
    Name = "Cook County",
    Description = "Cook County, Illinois",
    IsActive = true,
    TenantId = 1
};
await _repository.InsertAsync(county);

// Seed stores
var store1 = new Store
{
    CountyId = county.Id,
    Name = "Downtown Location",
    Address = "123 Main St, Chicago, IL 60601",
    Phone = "(312) 555-0100",
    Email = "downtown@store.com",
    Latitude = 41.8781m,
    Longitude = -87.6298m,
    IsActive = true,
    TenantId = 1
};
await _repository.InsertAsync(store1);
```

---

## Next Steps

1. **Run Migration**: Execute the EF Core migration to create the tables
2. **Seed Data**: Add postal codes, counties, and stores to your database
3. **Implement UI**: Create Razor Pages forms with cascading dropdowns
4. **Test API**: Verify endpoints return correct hierarchical data
5. **Integrate with ChatSession**: Update appointment booking flow to use Store selections
6. **Add Map Integration**: Use Latitude/Longitude in Store entity for mapping

---

## Architecture Overview

```
???????????????????????????????????????????????????????????
?                   Razor Pages UI                        ?
?          (with cascading dropdown selectors)            ?
???????????????????????????????????????????????????????????
                         ?
                         ?
        ??????????????????????????????????????
        ?  AppointmentLocationController     ?
        ?  (REST API Endpoints)              ?
        ??????????????????????????????????????
                     ?
                     ?
        ??????????????????????????????????????
        ? AppointmentLocationService         ?
        ? (Orchestrates the hierarchy)       ?
        ??????????????????????????????????????
                     ?
        ?????????????????????????????????????????????
        ?                           ?               ?
        ?                           ?               ?
   PostalCodes            Counties            Stores
   AppService             AppService          AppService
        ?                    ?                   ?
        ??????????????????????????????????????????
                             ?
                             ?
                    ????????????????????
                    ?   DbContext      ?
                    ?  (Entity Classes)?
                    ????????????????????
                             ?
                             ?
                    ????????????????????
                    ?  SQL Database    ?
                    ? (Three Tables)   ?
                    ????????????????????
```

---

## Version Info

- **Project**: vectorapp
- **.NET Target**: .NET 9
- **C# Version**: 13.0
- **ASP.NET Framework**: Razor Pages with ABP Framework
- **Created**: 2025-05-26

---

**Implementation Status**: ? COMPLETE AND BUILD SUCCESSFUL
