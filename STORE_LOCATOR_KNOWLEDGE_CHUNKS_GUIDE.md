# Store Locator as KnowledgeChunks: Complete Guide

## Overview

You have a store locator system with:
- **Postal Code ? County ? Store** relationship
- Multiple stores per county possible
- Need to handle disambiguations when multiple counties share a postal code

This guide shows how to structure this data as `KnowledgeChunk` entries so your RAG system can answer store location queries.

---

## Data Structure

### Your Existing Tables
```
PostalCodes Table:
- PostalCode (string)
- County (string)

Stores Table:
- StoreId (Guid)
- StoreName (string)
- County (string)
- Address (string)
- Phone (string)
- Hours (string)
- Services (string)
```

---

## Strategy: When to Use KnowledgeChunks

### ? Use KnowledgeChunks When:
1. You want the RAG to find stores by natural language queries
   - "Find stores near 12345"
   - "What stores do you have in Springfield?"
   - "Where's your nearest location to 60601?"

2. You want rich contextual information
   - Store hours, services, directions
   - County-level information
   - Regional availability

3. You want to track store changes over time
   - Easy audit trail
   - Soft deletes

### ? Don't Use KnowledgeChunks When:
1. You just need exact postal code lookups
   - Use direct database queries instead
   - KnowledgeChunks have embedding overhead

2. Real-time store data is critical
   - KnowledgeChunks are static after indexing
   - Updates require re-embedding

---

## Implementation: Two Approaches

### Approach 1: County-Based Chunks (Recommended for Store Locators)

Best for: Geographic queries, regional information

**Chunk Structure:**
```csharp
public class StoreLocatorChunk
{
    public string County { get; set; }
    public string PostalCodes { get; set; }  // Comma-separated
    public string StoreName { get; set; }
    public string Address { get; set; }
    public string Phone { get; set; }
    public string Hours { get; set; }
    public string Services { get; set; }
}
```

**Example Chunk Text (what gets embedded):**
```
Store Name: Springfield Main Location
County: Sangamon County
Location: Springfield, Illinois
Postal Codes Served: 62701, 62702, 62703, 62704, 62705

Address: 123 Main Street, Springfield, IL 62701
Phone: (217) 555-0100

Business Hours:
Monday-Friday: 9:00 AM - 6:00 PM
Saturday: 10:00 AM - 4:00 PM
Sunday: CLOSED

Services Offered:
- Professional Window Installation
- Glass Repair and Replacement
- Free In-Home Estimates
- Same-Day Service Available
- Vinyl, Wood, and Fiberglass Windows
- Replacement Doors

Service Area: Serves residents and businesses throughout Sangamon County including:
Springfield, Chatham, Loami, Tri-City, and surrounding areas.
```

**Why This Works:**
- ? Embeds entire store with context
- ? Postal codes included in chunk text
- ? Natural language matches ("Springfield Main Location")
- ? Services searchable by keywords
- ? County information clear

---

### Approach 2: Postal Code + County Disambiguation Chunks

Best for: Exact postal code queries with disambiguation

**Chunk Structure:**
```csharp
public class PostalCodeChunk
{
    public string PostalCode { get; set; }
    public List<string> Counties { get; set; }  // Multiple if ambiguous
    public string ChunkText { get; set; }
}
```

**Example Chunk (Single County):**
```
Postal Code: 60601
Location: Chicago, Cook County, Illinois

This postal code serves the Loop area of downtown Chicago.
Store nearest to this area:

Downtown Chicago Location
Address: 1 N State St, Chicago, IL 60601
Phone: (312) 555-0123
Hours: Monday-Saturday 10 AM-6 PM, Sunday 11 AM-5 PM
County: Cook County
```

**Example Chunk (Multiple Counties - Disambiguation):**
```
Postal Code: 12345
Multiple County Service Areas

This postal code spans multiple counties. Please choose your county:

Option 1 - Sangamon County:
Springfield Location
Address: 123 Main Street, Springfield, IL 62701
Phone: (217) 555-0100

Option 2 - Christian County:
Taylorville Location
Address: 456 Market Street, Taylorville, IL 62568
Phone: (217) 555-0200

Both locations provide full services. Choose based on your location convenience.
```

---

## Implementation Code

### Create Store Locator Chunks (Entity)

```csharp
// In src/vectorapp.Core/Chat/KnowledgeChunk.cs
// Add this metadata class

public class StoreLocatorMetadata
{
    public string StoreName { get; set; }
    public string County { get; set; }
    public string PostalCodes { get; set; }  // Comma-separated
    public string Address { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public bool IsAmbiguous { get; set; }  // For postal codes with multiple counties
}
```

### Service to Generate Store Chunks

```csharp
// Create: src/vectorapp.Application/StoreLocator/StoreLocatorChunkGeneratorService.cs

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.UI;
using vectorapp.Chat;
using vectorapp.Enums;

namespace vectorapp.StoreLocator;

public interface IStoreLocatorChunkGeneratorService
{
    Task<List<KnowledgeChunk>> GenerateStoreChunksAsync(Guid datasetId);
    Task<List<KnowledgeChunk>> GeneratePostalCodeChunksAsync(Guid datasetId);
}

public class StoreLocatorChunkGeneratorService : IStoreLocatorChunkGeneratorService, ITransientDependency
{
    private readonly IRepository<KnowledgeChunk> _knowledgeChunkRepository;
    private readonly IRepository<Store> _storeRepository;  // Your Store entity
    private readonly IRepository<PostalCodeCounty> _postalCodeRepository;  // Your PostalCode entity

    public StoreLocatorChunkGeneratorService(
        IRepository<KnowledgeChunk> knowledgeChunkRepository,
        IRepository<Store> storeRepository,
        IRepository<PostalCodeCounty> postalCodeRepository)
    {
        _knowledgeChunkRepository = knowledgeChunkRepository;
        _storeRepository = storeRepository;
        _postalCodeRepository = postalCodeRepository;
    }

    /// <summary>
    /// Generates store-based chunks (Approach 1)
    /// Each store = one chunk with full details
    /// </summary>
    public async Task<List<KnowledgeChunk>> GenerateStoreChunksAsync(Guid datasetId)
    {
        var stores = await _storeRepository.GetAllListAsync();
        var chunks = new List<KnowledgeChunk>();

        foreach (var store in stores)
        {
            // Get postal codes for this county
            var postalCodes = await GetPostalCodesForCounty(store.County);
            var postalCodeList = string.Join(", ", postalCodes);

            var chunkText = BuildStoreChunkText(store, postalCodeList);

            var chunk = new KnowledgeChunk
            {
                DatasetId = datasetId,
                ChunkText = chunkText,
                Source = $"store://{store.StoreId}",
                SourceType = KnowledgeSourceType.Manual,
                ChunkIndex = chunks.Count,
                TokenCount = EstimateTokenCount(chunkText),
                LastIndexedAt = DateTime.UtcNow,
                Inactive = false,
                TenantId = null
            };

            chunks.Add(chunk);
        }

        return chunks;
    }

    /// <summary>
    /// Generates postal-code based chunks (Approach 2)
    /// For disambiguation of multi-county postal codes
    /// </summary>
    public async Task<List<KnowledgeChunk>> GeneratePostalCodeChunksAsync(Guid datasetId)
    {
        var postalCodeGroups = await _postalCodeRepository
            .GetAll()
            .GroupBy(p => p.PostalCode)
            .Select(g => new { PostalCode = g.Key, Counties = g.Select(p => p.County).Distinct().ToList() })
            .ToListAsync();

        var chunks = new List<KnowledgeChunk>();

        foreach (var group in postalCodeGroups)
        {
            var isAmbiguous = group.Counties.Count > 1;
            var chunkText = await BuildPostalCodeChunkText(group.PostalCode, group.Counties);

            var chunk = new KnowledgeChunk
            {
                DatasetId = datasetId,
                ChunkText = chunkText,
                Source = $"postal://{group.PostalCode}",
                SourceType = KnowledgeSourceType.Manual,
                ChunkIndex = chunks.Count,
                TokenCount = EstimateTokenCount(chunkText),
                LastIndexedAt = DateTime.UtcNow,
                Inactive = false,
                TenantId = null
            };

            chunks.Add(chunk);
        }

        return chunks;
    }

    private string BuildStoreChunkText(Store store, string postalCodes)
    {
        var sb = new StringBuilder();

        sb.AppendLine($"Store: {store.StoreName}");
        sb.AppendLine($"County: {store.County}");
        sb.AppendLine($"Postal Codes Served: {postalCodes}");
        sb.AppendLine();

        sb.AppendLine($"Address: {store.Address}");
        sb.AppendLine($"Phone: {store.Phone}");
        sb.AppendLine();

        sb.AppendLine($"Hours: {store.Hours}");
        sb.AppendLine();

        if (!string.IsNullOrEmpty(store.Services))
        {
            sb.AppendLine($"Services: {store.Services}");
            sb.AppendLine();
        }

        sb.AppendLine($"This location serves {store.County}. Find us near postal code area.");

        return sb.ToString();
    }

    private async Task<string> BuildPostalCodeChunkText(string postalCode, List<string> counties)
    {
        var sb = new StringBuilder();

        sb.AppendLine($"Postal Code: {postalCode}");
        sb.AppendLine($"Counties: {string.Join(", ", counties)}");
        sb.AppendLine();

        if (counties.Count > 1)
        {
            sb.AppendLine("Multiple counties serve this postal code. Here are your nearest locations:");
            sb.AppendLine();

            foreach (var county in counties)
            {
                var store = await _storeRepository.FirstOrDefaultAsync(s => s.County == county);
                if (store != null)
                {
                    sb.AppendLine($"County: {county}");
                    sb.AppendLine($"Store: {store.StoreName}");
                    sb.AppendLine($"Address: {store.Address}");
                    sb.AppendLine($"Phone: {store.Phone}");
                    sb.AppendLine();
                }
            }
        }
        else if (counties.Count == 1)
        {
            var county = counties.First();
            var stores = await _storeRepository.GetAllListAsync(s => s.County == county);
            
            sb.AppendLine($"County: {county}");
            sb.AppendLine("Locations serving this area:");
            sb.AppendLine();

            foreach (var store in stores)
            {
                sb.AppendLine($"- {store.StoreName}: {store.Address}, Phone: {store.Phone}");
            }
        }

        return sb.ToString();
    }

    private async Task<List<string>> GetPostalCodesForCounty(string county)
    {
        var codes = await _postalCodeRepository.GetAll()
            .Where(p => p.County == county)
            .Select(p => p.PostalCode)
            .ToListAsync();

        return codes;
    }

    private int EstimateTokenCount(string text)
    {
        return (int)Math.Ceiling(text.Length / 4.0);
    }
}
```

### Create AppService to Index Stores

```csharp
// Create: src/vectorapp.Application/StoreLocator/StoreLocatorAppService.cs

public interface IStoreLocatorAppService
{
    Task<int> IndexStoresAsync(Guid datasetId);
}

[AbpAuthorize(AppPermissions.Pages_Datasets_Edit)]
public class StoreLocatorAppService : IStoreLocatorAppService, ITransientDependency
{
    private readonly IStoreLocatorChunkGeneratorService _chunkGenerator;
    private readonly IRepository<KnowledgeChunk> _knowledgeChunkRepository;
    private readonly IKnowledgeChunksAppService _knowledgeChunksAppService;

    public StoreLocatorAppService(
        IStoreLocatorChunkGeneratorService chunkGenerator,
        IRepository<KnowledgeChunk> knowledgeChunkRepository,
        IKnowledgeChunksAppService knowledgeChunksAppService)
    {
        _chunkGenerator = chunkGenerator;
        _knowledgeChunkRepository = knowledgeChunkRepository;
        _knowledgeChunksAppService = knowledgeChunksAppService;
    }

    public async Task<int> IndexStoresAsync(Guid datasetId)
    {
        // Clear existing store chunks
        await _knowledgeChunkRepository.DeleteAsync(c => 
            c.DatasetId == datasetId && c.Source.StartsWith("store://"));

        // Generate new chunks
        var chunks = await _chunkGenerator.GenerateStoreChunksAsync(datasetId);

        // Insert all chunks
        foreach (var chunk in chunks)
        {
            await _knowledgeChunkRepository.InsertAsync(chunk);
        }

        // Calculate embeddings
        await _knowledgeChunksAppService.CalculateEmbeddingsForDatasetAsync(
            new CalculateEmbeddingsRequest
            {
                DatasetId = datasetId,
                SkipExisting = true
            });

        return chunks.Count;
    }
}
```

---

## Testing the Implementation

### Test Query 1: Postal Code Query
```
User: "What stores do you have near 60601?"

RAG Search:
1. Expands to: "store location near 60601 Chicago Illinois"
2. Finds postal code chunk for 60601
3. Returns nearby stores

Response: "We have a location at 1 N State St, Chicago, IL 60601..."
```

### Test Query 2: County Query
```
User: "Store locations in Cook County"

RAG Search:
1. Expands to: "stores Cook County Illinois"
2. Finds all store chunks for Cook County
3. Lists all Cook County locations

Response: "We have X locations in Cook County:
- Downtown Chicago Location
- Near Navy Pier Location
- etc."
```

### Test Query 3: Ambiguous Postal Code
```
User: "Nearest store to 12345"

RAG Search:
1. Finds postal code chunk for 12345
2. Shows it spans multiple counties
3. Lists options with phone numbers

Response: "Postal code 12345 spans multiple areas.
Choose by county:
- Sangamon County: Springfield (217) 555-0100
- Christian County: Taylorville (217) 555-0200"
```

---

## Advantages of This Approach

? **Natural Language** - Users say "near 60601" not query database  
? **Context Rich** - Includes hours, services, directions  
? **Disambiguation** - Handles multi-county postal codes  
? **Auditability** - Track when store info changed  
? **Searchability** - Find by store name, county, services  
? **Updates** - Easy to refresh index when stores change  

---

## Summary

| Aspect | Approach 1 (Store-Based) | Approach 2 (Postal-Based) |
|--------|--------------------------|--------------------------|
| **Best For** | Natural queries | Exact lookups + disambiguation |
| **Chunk Count** | 1 per store | 1 per postal code |
| **Embedding** | Full store context | Location + county info |
| **User Query** | "Stores in Springfield" | "What's near 12345?" |
| **Complexity** | Simple | Handles ambiguity |

**Recommendation:** Use **Approach 1** for store locator - it provides rich context and handles natural language queries about stores, counties, and services!
