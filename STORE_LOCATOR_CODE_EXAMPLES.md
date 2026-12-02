# Store Locator: Ready-to-Use Code Examples

## Example 1: Simple Store Chunk Generation

### Input Data
```csharp
var store = new Store
{
    StoreId = Guid.Parse("12345678-1234-1234-1234-123456789abc"),
    StoreName = "Chicago Downtown",
    County = "Cook",
    Address = "1 N State St, Chicago, IL 60601",
    Phone = "(312) 555-0100",
    Hours = "Monday-Saturday: 10 AM - 6 PM, Sunday: 11 AM - 5 PM",
    Services = "Window Installation, Glass Repair, Free Estimates"
};

var postalCodes = new[] { "60601", "60602", "60603" };
```

### Generated Chunk Text
```
Store Name: Chicago Downtown
County: Cook
Postal Codes Served: 60601, 60602, 60603

Address: 1 N State St, Chicago, IL 60601
Phone: (312) 555-0100

Business Hours:
Monday-Saturday: 10 AM - 6 PM
Sunday: 11 AM - 5 PM

Services Offered:
- Window Installation
- Glass Repair
- Free Estimates

This location serves the Chicago downtown area and surrounding communities in Cook County.
```

### Created KnowledgeChunk
```csharp
new KnowledgeChunk
{
    Id = Guid.NewGuid(),
    DatasetId = Guid.Parse("store-locator-dataset-guid"),
    ChunkText = "[The formatted text above]",
    ChunkIndex = 0,
    Source = "store://12345678-1234-1234-1234-123456789abc",
    SourceType = KnowledgeSourceType.Manual,
    TokenCount = 95,
    EmbeddingVector = null,  // Will be calculated
    LastIndexedAt = DateTime.UtcNow,
    Inactive = false,
    TenantId = null
}
```

---

## Example 2: Handling Multiple Stores in One County

### Input: 3 Stores in Cook County
```
1. Chicago Downtown - Cook County
2. Navy Pier - Cook County  
3. Midway - Cook County
```

### Generated Chunks (3 separate chunks)
```
Chunk 1:
Store Name: Chicago Downtown
County: Cook
Address: 1 N State St, Chicago, IL 60601
Phone: (312) 555-0100
[Full details...]

Chunk 2:
Store Name: Navy Pier
County: Cook
Address: 600 E Ohio St, Chicago, IL 60611
Phone: (312) 555-0200
[Full details...]

Chunk 3:
Store Name: Midway
County: Cook
Address: 5700 S Cicero Ave, Chicago, IL 60638
Phone: (773) 555-0300
[Full details...]
```

### User Query ? RAG Response
```
User: "What stores do you have in Chicago?"

RAG finds all 3 chunks matching "Cook County" or "Chicago"

Response: "We have 3 locations serving Chicago:

1. Chicago Downtown
   1 N State St, Chicago, IL 60601
   (312) 555-0100
   Hours: Mon-Sat 10-6, Sun 11-5

2. Navy Pier
   600 E Ohio St, Chicago, IL 60611
   (312) 555-0200
   Hours: Mon-Sat 10-6, Sun 11-5

3. Midway
   5700 S Cicero Ave, Chicago, IL 60638
   (773) 555-0300
   Hours: Mon-Sat 10-6, Sun 11-5"
```

---

## Example 3: Postal Code Disambiguation

### Input Data
```
PostalCode: 12345
Counties: ["Sangamon", "Christian"]

Sangamon County ? Springfield Store
Christian County ? Taylorville Store
```

### Generated Chunk (Disambiguation)
```
Postal Code: 12345
Area: Covers Multiple Counties

This postal code spans two counties. Choose your location:

OPTION 1 - Sangamon County:
Store: Springfield Main
Address: 123 Main Street, Springfield, IL 62701
Phone: (217) 555-0100
Hours: Mon-Fri 9-6, Sat 10-4
County: Sangamon

OPTION 2 - Christian County:
Store: Taylorville
Address: 456 Market Street, Taylorville, IL 62568
Phone: (217) 555-0200
Hours: Mon-Fri 9-6, Sat 10-4
County: Christian

Both locations serve postal code 12345. Choose based on your location.
```

### User Query ? RAG Response
```
User: "Where's your store for 12345?"

RAG finds disambiguation chunk

Response: "Postal code 12345 covers two counties.

SPRINGFIELD (Sangamon County):
- Store: Springfield Main
- Address: 123 Main Street, Springfield, IL 62701
- Phone: (217) 555-0100

TAYLORVILLE (Christian County):
- Store: Taylorville
- Address: 456 Market Street, Taylorville, IL 62568
- Phone: (217) 555-0200

Which location is more convenient for you?"
```

---

## Example 4: Service-Based Query

### Input: Multiple Stores with Different Services
```
Store 1: Chicago Downtown
Services: Window Installation, Glass Repair, Free Estimates

Store 2: Springfield
Services: Replacement Doors, Free Estimates

Store 3: Peoria
Services: Window Installation, Door Installation, Emergency Repair
```

### Generated Chunks (include services in text)
```
Chunk 1:
...
Services Offered:
- Professional Window Installation
- Glass Repair and Replacement
- Free In-Home Estimates
...

Chunk 2:
...
Services Offered:
- Replacement Doors
- Door Installation
- Free In-Home Estimates
...

Chunk 3:
...
Services Offered:
- Professional Window Installation
- Door Installation
- Emergency Glass Repair (24/7)
- Free In-Home Estimates
...
```

### User Query ? RAG Response
```
User: "Where can I get an emergency glass repair?"

RAG searches for "emergency glass repair" and matches Chunk 3

Response: "We offer emergency glass repair services at our Peoria location:

Peoria Store
Address: 789 First Street, Peoria, IL 61601
Phone: (309) 555-0150
24/7 Emergency Service Available

Services:
- Professional Window Installation
- Door Installation
- Emergency Glass Repair (24/7)
- Free In-Home Estimates"
```

---

## Example 5: Embedding Vector Structure

### What Gets Stored in EmbeddingVector Column

```csharp
// EmbeddingVector is a 1536-dimensional array
// Created by your embedding service (likely OpenAI)

var embeddingVector = new float[1536]
{
    0.0234f,  // Dimension 1
    -0.1045f, // Dimension 2
    0.0823f,  // Dimension 3
    // ... 1533 more dimensions
    0.0521f   // Dimension 1536
};

// When user queries: "stores near Chicago"
// Embedding service converts this to a similar 1536-d vector
// RAG finds closest matches using cosine similarity
```

### Complete KnowledgeChunk in Database

```
Id: 11111111-1111-1111-1111-111111111111
DatasetId: 22222222-2222-2222-2222-222222222222
ChunkText: "Store Name: Chicago Downtown County: Cook..."
ChunkIndex: 0
Source: "store://12345678-1234-1234-1234-123456789abc"
SourceType: 1 (Manual)
TokenCount: 95
EmbeddingVector: [0.0234, -0.1045, 0.0823, ..., 0.0521]
LastIndexedAt: 2024-12-15 10:30:00
Inactive: false
TenantId: null
CreationTime: 2024-12-15 10:30:00
CreatorUserId: 1
```

---

## Example 6: Query Expansion for Stores

Your existing code already has query expansion. Here's how store queries would be expanded:

```csharp
// In WebChatAgentExecutor.cs ExpandQuery()

private string ExpandQuery(string query)
{
    var queryLower = query.ToLower().Trim();
    
    return queryLower switch
    {
        // ... existing expansions ...
        
        // ADD THESE FOR STORE LOCATOR:
        "store" or "stores" or "location" or "locations" => 
            "store locations address contact phone hours",
        
        "near me" or "closest" or "nearby" => 
            "store location near postal code address",
        
        "hours" or "open" => 
            "business hours open close schedule",
        
        "service" or "services" => 
            "services available offerings installation repair",
        
        "chicago" or "cook county" => 
            "Chicago Cook County Illinois stores locations",
        
        // Postal code patterns
        _ when System.Text.RegularExpressions.Regex.IsMatch(queryLower, @"\d{5}") =>
            $"{queryLower} postal code store location",
        
        _ => query
    };
}
```

**Example Expansions:**
```
User Query: "stores near me"
? Expanded: "store location near postal code address"
? Finds: All store chunks mentioning postal codes

User Query: "60601"
? Expanded: "60601 postal code store location"
? Finds: Chunks mentioning 60601

User Query: "hours in chicago"
? Expanded: "business hours Chicago Cook County Illinois stores"
? Finds: All Chicago store chunks with hours
```

---

## Example 7: Complete Flow

```csharp
// 1. USER ASKS A QUESTION
var userPrompt = "Where's your nearest store to downtown Chicago?";

// 2. QUERY EXPANSION
var expandedQuery = "store location Chicago downtown postal code address";

// 3. VECTOR SEARCH
var similarChunks = await _knowledgeChunksAppService.FindSimilarChunksAsync(
    new FindSimilarChunksInput
    {
        SearchText = expandedQuery,
        DatasetId = storeLocatorDatasetId,
        TopK = 5,
        SimilarityThreshold = 0.5f
    });

// 4. RESULTS (assuming 3 Chicago store chunks found)
// Chunk 1: Chicago Downtown - 0.92 similarity
// Chunk 2: Navy Pier - 0.88 similarity
// Chunk 3: Midway - 0.85 similarity

// 5. BUILD RAG CONTEXT
var ragContext = @"
=== RELEVANT KNOWLEDGE BASE CONTEXT ===

[1] Store Name: Chicago Downtown
County: Cook
Postal Codes: 60601, 60602, 60603
Address: 1 N State St, Chicago, IL 60601
Phone: (312) 555-0100
Hours: Mon-Sat 10-6, Sun 11-5
Services: Window Installation, Glass Repair, Free Estimates

[2] Store Name: Navy Pier
County: Cook
Postal Codes: 60611
Address: 600 E Ohio St, Chicago, IL 60611
Phone: (312) 555-0200
Hours: Mon-Sat 10-6, Sun 11-5
Services: Window Installation, Door Installation

[3] Store Name: Midway
County: Cook
Postal Codes: 60638
Address: 5700 S Cicero Ave, Chicago, IL 60638
Phone: (773) 555-0300
Hours: Mon-Sat 10-6, Sun 11-5
Services: Replacement Doors, Installation

=== END CONTEXT ===
";

// 6. BUILD AUGMENTED PROMPT
var augmentedPrompt = $@"
You are a helpful store locator assistant.
{ragContext}

USER QUESTION: {userPrompt}

Based on the store information provided, please tell the user about our nearest locations.
";

// 7. CALL CLAUDE
var aiResponse = await CallClaudeAsync(augmentedPrompt);

// 8. AI RESPONSE (Example)
/*
"Our closest location to downtown Chicago is our main Downtown store:

Chicago Downtown
1 N State St, Chicago, IL 60601
(312) 555-0100
Hours: Mon-Sat 10-6, Sun 11-5

This is located right in downtown in postal code area 60601. 
We also have other locations nearby at Navy Pier and Midway if 
either of those is more convenient for you."
*/

// 9. ENHANCE WITH SOURCE LINKS
// Response is enhanced with:
var sourceLinks = @"
---

**Learn more from the sources:**

• [Chicago Downtown](store://12345678-1234-1234-1234-123456789abc)
• [Navy Pier](store://87654321-4321-4321-4321-cba987654321)
• [Midway](store://11223344-5566-7788-99aa-bbccddeeff00)
";

// 10. FINAL RESPONSE TO USER
var finalResponse = aiResponse + sourceLinks;
```

---

## Summary: Data Flow

```
???????????????????????????????
?  Your Store Database        ?
?  - Stores (5 records)       ?
?  - PostalCodes (1000s)      ?
???????????????????????????????
               ?
               ?
???????????????????????????????
?  Chunk Generator            ?
?  Creates 5+ chunks          ?
?  (one per store)            ?
???????????????????????????????
               ?
               ?
???????????????????????????????
?  KnowledgeChunks Table      ?
?  - ChunkText (formatted)    ?
?  - Source: store://guid     ?
?  - EmbeddingVector: null    ?
???????????????????????????????
               ?
               ?
???????????????????????????????
?  Embedding Service          ?
?  (Calculates 1536-d vectors)?
???????????????????????????????
               ?
               ?
???????????????????????????????
?  Updated KnowledgeChunks    ?
?  - EmbeddingVector: [...]   ?
?  - Ready for search!        ?
???????????????????????????????
               ?
               ?
???????????????????????????????
?  User Asks Question         ?
?  "Where's your store?"      ?
???????????????????????????????
               ?
               ?
???????????????????????????????
?  Vector Search              ?
?  Finds 3-5 relevant chunks  ?
???????????????????????????????
               ?
               ?
???????????????????????????????
?  AI Response with Links     ?
?  "We have X locations..."   ?
???????????????????????????????
```

---

## You're Ready! ??

This gives you everything needed to add store locator to your RAG system. Start with Example 1, test locally, then implement in your application!
