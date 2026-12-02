# Postal Code ? County ? Store Hierarchical Structure

## Overview

This guide explains the hierarchical structure for appointment location selection:
- **PostalCode** (1) ? **County** (Many) ? **Store** (Many)

## Database Structure

### Tables

```sql
-- PostalCodes Table
CREATE TABLE PostalCodes (
    Id INT PRIMARY KEY,
    TenantId INT NULL,
    Code NVARCHAR(10) UNIQUE NOT NULL,
    Description NVARCHAR(500),
    IsActive BIT DEFAULT 1,
    -- Audit fields
)

-- Counties Table
CREATE TABLE Counties (
    Id INT PRIMARY KEY,
    TenantId INT NULL,
    PostalCodeId INT FOREIGN KEY,
    Name NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500),
    IsActive BIT DEFAULT 1,
    -- Audit fields
)

-- Stores Table
CREATE TABLE Stores (
    Id INT PRIMARY KEY,
    TenantId INT NULL,
    CountyId INT FOREIGN KEY,
    Name NVARCHAR(200) NOT NULL,
    Address NVARCHAR(500),
    Phone NVARCHAR(20),
    Email NVARCHAR(255),
    Latitude DECIMAL(18,6),
    Longitude DECIMAL(18,6),
    IsActive BIT DEFAULT 1,
    Description NVARCHAR(500),
    -- Audit fields
)
```

## Relationships

### PostalCode ? Counties (1:Many)
- One postal code can have multiple counties
- Example: Postal code "60601" (Chicago) could include Cook County, DuPage County, etc.

### County ? Stores (1:Many)
- One county can have multiple stores
- Example: Cook County could have multiple store locations

## C# Entity Classes

### PostalCode Entity
```csharp
public class PostalCode : FullAuditedEntity<int>, IMayHaveTenant
{
    public string Code { get; set; }                    // e.g., "60601"
    public string Description { get; set; }
    public bool IsActive { get; set; }
    public virtual ICollection<County> Counties { get; set; }
}
```

### County Entity
```csharp
public class County : FullAuditedEntity<int>, IMayHaveTenant
{
    public int PostalCodeId { get; set; }
    public virtual PostalCode PostalCodeFk { get; set; }
    public string Name { get; set; }                    // e.g., "Cook County"
    public string Description { get; set; }
    public bool IsActive { get; set; }
    public virtual ICollection<Store> Stores { get; set; }
}
```

### Store Entity
```csharp
public class Store : FullAuditedEntity<int>, IMayHaveTenant
{
    public int CountyId { get; set; }
    public virtual County CountyFk { get; set; }
    public string Name { get; set; }                    // e.g., "Downtown Location"
    public string Address { get; set; }
    public string Phone { get; set; }
    public string Email { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public bool IsActive { get; set; }
    public string Description { get; set; }
}
```

## Application Flow

### Step 1: User Selects Postal Code
```
1. Show all active postal codes
   - API: GET /api/appointmentlocation/getpostalcodes
   - Returns: List<PostalCodeDto>

2. User selects: "60601"
```

### Step 2: Load Counties for Postal Code
```
1. Retrieve counties for selected postal code
   - API: GET /api/appointmentlocation/getcounties?postalCodeId=1
   - Returns: List<CountyDto>

2. If multiple counties exist:
   - Show dropdown/selection UI
   - If only one county:
     - Auto-select and proceed to Step 3

3. User selects: "Cook County"
```

### Step 3: Load Stores for County
```
1. Retrieve stores for selected county
   - API: GET /api/appointmentlocation/getstores?countyId=1
   - Returns: List<StoreDto>

2. Display available stores
   - Show store names, addresses, phone numbers
   - Optionally show map with locations (using Latitude/Longitude)

3. User selects: "Downtown Location"
```

## API Endpoints

### Get Postal Codes
```
GET /api/appointmentlocation/getpostalcodes

Response:
[
  {
    "id": 1,
    "code": "60601",
    "description": "Chicago Downtown",
    "isActive": true
  }
]
```

### Get Counties by Postal Code
```
GET /api/appointmentlocation/getcounties?postalCodeId=1

Response:
[
  {
    "id": 1,
    "postalCodeId": 1,
    "postalCodeCode": "60601",
    "name": "Cook County",
    "description": "Cook County, IL",
    "isActive": true
  }
]
```

### Get Stores by County
```
GET /api/appointmentlocation/getstores?countyId=1

Response:
[
  {
    "id": 1,
    "countyId": 1,
    "countyName": "Cook County",
    "postalCodeCode": "60601",
    "name": "Downtown Location",
    "address": "123 Main St",
    "phone": "(312) 555-0100",
    "email": "downtown@store.com",
    "latitude": 41.8781,
    "longitude": -87.6298,
    "isActive": true,
    "description": "Downtown Chicago Store"
  }
]
```

### Get Complete Location Data
```
POST /api/appointmentlocation/getappointmentlocationdata

Request Body:
{
  "postalCodeId": 1,
  "countyId": 1,
  "storeId": 1
}

Response:
{
  "selectedPostalCode": { /* PostalCodeDto */ },
  "selectedCounty": { /* CountyDto */ },
  "selectedStore": { /* StoreDto */ },
  "availablePostalCodes": [ /* PostalCodeDto[] */ ],
  "availableCounties": [ /* CountyDto[] */ ],
  "availableStores": [ /* StoreDto[] */ ]
}
```

## Razor Pages Usage Example

### 1. Postal Code Selection
```html
@model ScheduleAppointmentModel

<div class="form-group">
    <label for="postalCodeSelect">Select Postal Code</label>
    <select id="postalCodeSelect" class="form-control" asp-for="SelectedPostalCodeId" 
            onchange="@("onPostalCodeChange(this.value)")">
        <option value="">-- Select Postal Code --</option>
        @foreach (var pc in Model.PostalCodes)
        {
            <option value="@pc.Id">@pc.Code - @pc.Description</option>
        }
    </select>
</div>

<script>
function onPostalCodeChange(postalCodeId) {
    if (!postalCodeId) return;
    
    fetch('/api/appointmentlocation/getcounties?postalCodeId=' + postalCodeId)
        .then(response => response.json())
        .then(counties => {
            updateCountyDropdown(counties);
        });
}

function updateCountyDropdown(counties) {
    const select = document.getElementById('countySelect');
    select.innerHTML = '<option value="">-- Select County --</option>';
    
    counties.forEach(county => {
        const option = document.createElement('option');
        option.value = county.id;
        option.textContent = county.name;
        select.appendChild(option);
    });
    
    // Show/hide county section based on count
    if (counties.length === 1) {
        select.value = counties[0].id;
        onCountyChange(counties[0].id);
    }
}
</script>
```

### 2. County Selection
```html
<div class="form-group" id="countySection" style="display: none;">
    <label for="countySelect">Select County</label>
    <select id="countySelect" class="form-control" 
            onchange="@("onCountyChange(this.value)")">
        <option value="">-- Select County --</option>
    </select>
</div>

<script>
function onCountyChange(countyId) {
    if (!countyId) return;
    
    document.getElementById('countySection').style.display = 'block';
    
    fetch('/api/appointmentlocation/getstores?countyId=' + countyId)
        .then(response => response.json())
        .then(stores => {
            updateStoreDropdown(stores);
        });
}
</script>
```

### 3. Store Selection
```html
<div class="form-group" id="storeSection" style="display: none;">
    <label for="storeSelect">Select Store</label>
    <select id="storeSelect" class="form-control" asp-for="SelectedStoreId"
            onchange="@("onStoreChange(this.value)")">
        <option value="">-- Select Store --</option>
    </select>
</div>

<script>
function updateStoreDropdown(stores) {
    const select = document.getElementById('storeSelect');
    select.innerHTML = '<option value="">-- Select Store --</option>';
    
    stores.forEach(store => {
        const option = document.createElement('option');
        option.value = store.id;
        option.textContent = store.name + ' - ' + store.address;
        select.appendChild(option);
    });
    
    document.getElementById('storeSection').style.display = 'block';
}

function onStoreChange(storeId) {
    if (!storeId) return;
    document.getElementById('scheduleButton').disabled = false;
}
</script>
```

## Application Services

### IAppointmentLocationService
```csharp
public interface IAppointmentLocationService
{
    // Get all active postal codes
    Task<List<PostalCodeDto>> GetPostalCodesAsync();

    // Get counties for a postal code
    Task<List<CountyDto>> GetCountiesForPostalCodeAsync(int postalCodeId);

    // Get stores for a county
    Task<List<StoreDto>> GetStoresForCountyAsync(int countyId);

    // Get complete data in one call
    Task<AppointmentLocationData> GetAppointmentLocationDataAsync(
        AppointmentLocationSelectorInput input);
}
```

## ChatSession Integration

When appointment is confirmed:
```csharp
var chatSession = await _chatSessionRepository.GetAsync(sessionId);

// Set appointment details with selected store
chatSession.PreferredAppointmentDateTime = DateTime.UtcNow.AddDays(3);
chatSession.AppointmentNotes = selectedStore.Name + " - " + selectedStore.Address;
chatSession.StoreId = selectedStore.Id;  // Now references the Store table
chatSession.AppointmentStatus = "Pending";
chatSession.PostalCode = selectedStore.CountyFk.PostalCodeFk.Code;
chatSession.County = selectedStore.CountyFk.Name;

await _chatSessionRepository.UpdateAsync(chatSession);
```

## Migration

The migration `AddPostalCodesCountiesStores` creates:
1. PostalCodes table with unique index on Code
2. Counties table with foreign key to PostalCodes (CASCADE delete)
3. Stores table with foreign key to Counties (CASCADE delete)
4. Proper indexes for performance

## Permissions

Created permission structure:
```
Pages.Scheduling (Main)
??? Pages.Scheduling.PostalCodes
??? Pages.Scheduling.Counties
??? Pages.Scheduling.Stores
```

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

// Seed county
var county = new County
{
    PostalCodeId = postalCode.Id,
    Name = "Cook County",
    Description = "Cook County, Illinois",
    IsActive = true,
    TenantId = 1
};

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
```

## Summary

This hierarchical structure allows users to:
1. Select a postal code (e.g., "60601")
2. Choose a county within that postal code (if multiple exist)
3. Select a specific store location within the county
4. Book an appointment at that store

The structure is flexible and supports:
- Multi-tenant scenarios
- Soft deletes (audit trail)
- Geographic coordinates for map integration
- Contact information (phone, email)
- Active/Inactive status for locations
