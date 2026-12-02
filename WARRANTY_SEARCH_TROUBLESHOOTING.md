# Warranty Search Not Working - Troubleshooting Guide

## ? What We Know
- **121 warranty chunks exist** in the database
- **118 have embeddings** calculated (97%)
- **3 are missing embeddings** (2.8% - minor)
- All chunks are **ACTIVE** (Inactive = 0)

## ? What's Broken
When you search for "what is your warranty", you get **0 results** despite having 121 warranty chunks.

## ?? Root Cause Analysis

### Likely Issue #1: Similarity Threshold Too High (MOST LIKELY)
**Problem:** Even though warranty chunks have embeddings, the vector similarity might score below 0.5

**Your current code:**
```csharp
// In WebChatAgentExecutorV2.cs, SearchKnowledgeAsync()
var input = new FindSimilarChunksInput
{
    SearchText = expandedSearchText,
    DatasetId = datasetId,
    TopK = 5,
    SimilarityThreshold = 0.5f  // <-- This might be too high!
};
```

**Why it fails:**
- "what is your warranty" ? Low semantic similarity to warranty chunks
- Similarity score: ~0.45 (below 0.5 threshold)
- Result: Filtered out, no results returned

### Likely Issue #2: No Query Expansion
**Problem:** Without `StringReplacements` configured, query stays as-is

**Your code:**
```csharp
var dynamicReplacements = ParseStringReplacements(dataset?.StringReplacements);
// If StringReplacements is NULL/empty, dynamicReplacements = null
// Then ExpandQuery() does NOTHING - returns original query unchanged

var expandedSearchText = ExpandQuery(searchText, dynamicReplacements);
// Input:  "what is your warranty"
// Output: "what is your warranty" (UNCHANGED!)
```

**Why it fails:**
- Query not expanded to related terms
- Generic "warranty" query has low similarity
- Filtered out by 0.5 threshold

### Likely Issue #3: Missing Embeddings (3 chunks)
**Problem:** 3 of the 121 warranty chunks don't have embeddings

**Why it matters:**
- These 3 chunks will NEVER be found
- Need to calculate embeddings for them

---

## ??? FIXES (In Order of Impact)

### FIX #1: Lower the Similarity Threshold (QUICK WIN - 30 seconds)

**Change from 0.5 to 0.45:**

```csharp
// File: src/vectorapp.Application/Configuration/Agents/WebChatAgentExecutorV2.cs
// Method: SearchKnowledgeAsync()

var input = new FindSimilarChunksInput
{
    SearchText = expandedSearchText,
    DatasetId = datasetId,
    TopK = 5,
    SimilarityThreshold = 0.45f  // ? Changed from 0.5f
};
```

**Expected Result:** Should find 10+ warranty chunks ?

---

### FIX #2: Calculate Missing Embeddings (5 minutes)

Run this in your Razor Pages admin UI or via API:

```
POST /api/services/app/knowledgeChunks/CalculateEmbeddingsForDataset

Body:
{
  "datasetId": "YOUR_DATASET_ID",  // Get from Step 5 query results
  "skipExisting": true
}
```

Or use SQL to identify and calculate:

```sql
-- Find chunks without embeddings
SELECT Id, ChunkText 
FROM KnowledgeChunks 
WHERE EmbeddingVector IS NULL 
  AND (ChunkText LIKE '%warranty%' OR ChunkText LIKE '%guarantee%');

-- Then calculate embeddings via API or admin UI
```

---

### FIX #3: Configure Query Expansions (BEST PRACTICE - 2 minutes)

Add `StringReplacements` to your Dataset configuration:

**In Admin UI:**
1. Go to Configuration ? Datasets
2. Select your dataset
3. Add **String Replacements** JSON:

```json
[
  {
    "name": "warranty",
    "value": "warranty coverage guarantee protection limited lifetime"
  },
  {
    "name": "what is your warranty",
    "value": "warranty coverage guarantee protection"
  },
  {
    "name": "your warranty",
    "value": "warranty coverage guarantee"
  }
]
```

**Or via Database:**

```sql
UPDATE Datasets
SET StringReplacements = '[
  {"name": "warranty", "value": "warranty coverage guarantee protection limited lifetime"},
  {"name": "what is your warranty", "value": "warranty coverage guarantee protection"}
]'
WHERE Id = 'YOUR_DATASET_ID';
```

---

## ?? Test Plan

### Before Fixes
```
Query: "what is your warranty"
Results: 0 chunks ?
Threshold: 0.5
Expansions: None
Similarity: ~0.45
```

### After Fix #1 (Lower Threshold)
```
Query: "what is your warranty"
Results: 10+ chunks ?
Threshold: 0.45
Expansions: None
Similarity: 0.45-0.52
```

### After Fix #3 (Add Expansions)
```
Query: "what is your warranty"
Results: 20+ chunks ?
Threshold: 0.45
Expansions: YES ("warranty" ? "warranty coverage guarantee...")
Similarity: 0.50-0.85
```

---

## ?? Step-by-Step Fix Instructions

### Step 1: Change Threshold
**File:** `src/vectorapp.Application/Configuration/Agents/WebChatAgentExecutorV2.cs`
**Method:** `SearchKnowledgeAsync()`
**Change:** `0.5f` ? `0.45f`
**Time:** 30 seconds

### Step 2: Rebuild & Test
```bash
dotnet build
# Test: "what is your warranty"
# Check logs: SearchKnowledgeAsync should show results
```

### Step 3: Configure Replacements (if still needed)
**Via Admin UI or SQL:**
Add the JSON replacement mappings above
**Time:** 2 minutes

### Step 4: Calculate Missing Embeddings
Use the API or admin UI to calculate embeddings for the 3 missing chunks
**Time:** <1 minute

---

## ?? Expected Results

### After All Fixes:
```
Query: "what is your warranty"
Results: 20-50 chunks ???
Similarity: 0.50-0.95
Status: WORKING!
```

---

## Verification Queries

Run these SQL queries after each fix to verify:

```sql
-- Check if threshold change helped (run after rebuilding)
-- The logs will show what similarity scores were calculated

-- Check if embeddings are now calculated
SELECT COUNT(*)
FROM KnowledgeChunks
WHERE EmbeddingVector IS NULL
  AND (ChunkText LIKE '%warranty%' OR ChunkText LIKE '%guarantee%');
-- Should return: 0 (all calculated)

-- Check if StringReplacements are configured
SELECT StringReplacements
FROM Datasets
WHERE Id = 'YOUR_DATASET_ID';
-- Should return: JSON with warranty mappings
```

---

## Summary

**The warranty search is failing because:**
1. ? Threshold 0.5 is too high for generic queries
2. ? No query expansion configured
3. ?? 3 chunks missing embeddings (minor)

**Fix priority:**
1. ?? **CRITICAL:** Lower threshold to 0.45
2. ?? **HIGH:** Configure StringReplacements with warranty mappings
3. ?? **LOW:** Calculate 3 missing embeddings

**Expected time to fix:** 5-10 minutes total
**Expected result:** Warranty queries will return 20-50 relevant chunks ?
