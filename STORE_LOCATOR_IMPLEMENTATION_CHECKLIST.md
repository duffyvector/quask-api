# Store Locator Implementation Checklist

## Quick Start: Getting Store Locator into RAG in 5 Steps

### Step 1: Define Your Entities ?
```csharp
// You already have:
- Store (StoreName, County, Address, Phone, Hours, Services)
- PostalCodeCounty (PostalCode, County)
```

### Step 2: Create the Chunk Generator Service
- [ ] Create `IStoreLocatorChunkGeneratorService`
- [ ] Implement `GenerateStoreChunksAsync()`
- [ ] Test chunk text generation

### Step 3: Create the AppService
- [ ] Create `IStoreLocatorAppService`
- [ ] Implement `IndexStoresAsync()`
- [ ] Add permission checks

### Step 4: Add to Dataset Configuration
```json
{
  "datasetId": "YOUR_GUID",
  "name": "Store Locator",
  "agentType": "WebChat",
  "systemPrompt": "You are a helpful store locator assistant. Help customers find our locations by postal code or county."
}
```

### Step 5: Index Stores
```csharp
// Call from your admin panel or scheduled job
await storeLocatorAppService.IndexStoresAsync(datasetId);

// Wait for embeddings to calculate (5-10 minutes)
// Then test: "What stores are near 60601?"
```

---

## Data Format Example

### Raw Store Data
```
StoreId: 12345-abcd
StoreName: Downtown Chicago
County: Cook County
Address: 1 N State St, Chicago, IL 60601
Phone: (312) 555-0100
Hours: Mon-Sat 10-6, Sun 11-5
Services: Window Installation, Glass Repair, Free Estimates
```

### Generated Chunk Text
```
Store: Downtown Chicago
County: Cook County
Postal Codes Served: 60601, 60602, 60603

Address: 1 N State St, Chicago, IL 60601
Phone: (312) 555-0100

Hours: Mon-Sat 10-6, Sun 11-5

Services: Window Installation, Glass Repair, Free Estimates

This location serves Cook County residents and businesses.
```

### In Database
```
KnowledgeChunks Table:
- Id: [GUID]
- DatasetId: [Your Store Locator Dataset]
- ChunkText: [The formatted text above]
- Source: store://12345-abcd
- SourceType: Manual
- TokenCount: 85
- EmbeddingVector: [1536 floats - calculated by embedding service]
- LastIndexedAt: [Today]
```

---

## Testing Your Implementation

### Test 1: Exact Postal Code
```
Query: "Do you have a store in 60601?"

Expected:
- Finds postal code chunk
- Returns Downtown Chicago location
- Provides address and phone

Response: "Yes! We have a location at 1 N State St, 
Chicago, IL 60601. Phone: (312) 555-0100"
```

### Test 2: County Search
```
Query: "Where are you in Cook County?"

Expected:
- Finds all Cook County store chunks
- Lists all locations

Response: "We have 3 locations in Cook County:
1. Downtown Chicago: 1 N State St...
2. Navy Pier: 600 E Ohio St...
3. Midway: 5700 S Cicero Ave..."
```

### Test 3: Service Search
```
Query: "Where can I get a glass repair?"

Expected:
- Matches "Glass Repair" in chunk text
- Returns all stores offering that service

Response: "We offer glass repair at multiple locations..."
```

### Test 4: Natural Language
```
Query: "Nearest store to downtown?"

Expected:
- Finds nearby postal codes
- Suggests Downtown Chicago location

Response: "The closest location to downtown Chicago 
is our main office at 1 N State St..."
```

---

## Integration Points

### 1. Where to Call Indexing
**Option A: Admin Panel**
```csharp
// In StoreLocatorController.cs
[AbpAuthorize(AppPermissions.Pages_Datasets_Edit)]
public async Task<IActionResult> IndexStores(Guid datasetId)
{
    var count = await _storeLocatorAppService.IndexStoresAsync(datasetId);
    return Ok(new { message = $"Indexed {count} stores" });
}
```

**Option B: Scheduled Job**
```csharp
// Daily re-indexing to catch store updates
public class IndexStoresJob : AsyncBackgroundJob<IndexStoresJobArgs>
{
    private readonly IStoreLocatorAppService _appService;

    public override async Task ExecuteAsync(IndexStoresJobArgs args)
    {
        await _appService.IndexStoresAsync(args.DatasetId);
    }
}
```

**Option C: Manual in Test**
```csharp
// In test or seed data
var count = await storeLocatorAppService.IndexStoresAsync(storeDatasetId);
Assert.Equal(5, count);  // Should have indexed 5 stores
```

### 2. Permission
```csharp
// Add to AppPermissions.cs
Pages_Datasets_Edit = "Pages.Datasets.Edit";
```

### 3. DTO Registration (AutoMapper)
```csharp
// In CustomDtoMapper.cs if needed
CreateMap<Store, StoreDto>();
```

---

## File Structure
```
/src/vectorapp.Application/
  /StoreLocator/
    - IStoreLocatorChunkGeneratorService.cs
    - StoreLocatorChunkGeneratorService.cs
    - IStoreLocatorAppService.cs
    - StoreLocatorAppService.cs

/src/vectorapp.Web.Host/
  /Controllers/
    - StoreLocatorController.cs
```

---

## Troubleshooting

### Issue: Chunks not found in search
**Check:**
1. Did you call `IndexStoresAsync()`?
2. Are embeddings calculated? (Check last_indexed_at timestamp)
3. Is the dataset ID correct?

### Issue: Postal codes not matching
**Check:**
1. Postal code in query matches database exactly
2. Expansion logic includes postal codes
3. Chunk text includes postal codes

### Issue: Multiple counties showing for one postal code
**Expected behavior!**
This is handled by the disambiguation chunk text. Include both stores.

### Issue: Too many/too few results
**Adjust:**
1. Similarity threshold (default 0.5)
2. TopK parameter (default 5)
3. Query expansion terms

---

## Performance Notes

- **Chunk Creation:** ~10ms per store
- **Embedding:** ~1-2 seconds per chunk
- **Total Time:** For 100 stores = 2-3 minutes
- **Search Time:** ~50-100ms per query

---

## Next Steps

1. ? Implement chunk generator
2. ? Create AppService
3. ? Add UI button to index stores
4. ? Test with sample queries
5. ? Add to scheduled job for daily re-indexing
6. ? Monitor and refine query expansion terms

---

**You're ready to add store locator to your RAG system!** ??
