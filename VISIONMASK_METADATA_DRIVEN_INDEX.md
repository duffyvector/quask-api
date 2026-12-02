# Vision Mask Agent - Metadata-Driven Architecture Complete Package

## ?? Overview

Complete guide to refactoring Vision Mask Agent from **hardcoded window detection** to **completely metadata-driven object detection** where all detection logic comes from Dataset.SystemPrompt, not code.

## ?? Your Requirement
> "I do not want to hard code any object detection. This should all be metadata driven by the dataset agent's prompt and the result DTOs should be abstract."

**? This package delivers exactly that.**

## ?? Documentation Files

### Quick Decision (5 minutes)
**? START HERE:** `VISIONMASK_METADATA_DECISION_GUIDE.md`
- What this means
- Architecture at a glance
- Before/After comparison
- Decision points and rationale

### Architecture Deep Dive (15 minutes)
**? UNDERSTAND:** `VISIONMASK_METADATA_DRIVEN_ARCHITECTURE.md`
- Complete architecture design
- Component responsibilities
- Example configurations
- Benefits analysis
- Prompt-driven detection flow

### Implementation Guide (30 minutes)
**? IMPLEMENT:** `VISIONMASK_METADATA_IMPLEMENTATION.md`
- Step-by-step code changes
- Create PromptAnalyzer service
- Refactor Response DTOs
- Update VisionMaskAgentExecutor
- Register in DI container
- Test with multiple datasets

### Summary & Roadmap (10 minutes)
**? EXECUTE:** `VISIONMASK_METADATA_DRIVEN_SUMMARY.md`
- Executive summary
- Files to create/modify
- Prompt syntax for users
- Testing strategy
- Implementation steps

## ?? Key Concepts

### What Gets Metadata-Driven
```
BEFORE (Hardcoded)          AFTER (Metadata-Driven)
?????????????????          ???????????????????
if (tag == "window")       var keywords = promptAnalyzer
  found_window()             .AnalyzePrompt(dataset.SystemPrompt)
                           if (keywords.Contains(tag))
                             found_feature()
```

### How It Works
1. **User Creates Dataset** with SystemPrompt specifying what to detect
2. **PromptAnalyzer Reads Prompt** and extracts detection keywords
3. **VisionMaskAgentExecutor Uses Keywords** (not hardcoded) to filter tags
4. **Generic Response** returns DetectedFeatureDto objects
5. **Client Gets Rich Metadata** showing what was looked for and found

### Example Prompt
```
"Analyze for WINDOWS. Look for: window, glass, pane, sash, casement, dormer, frame"
```
Parsed to:
- PrimaryTarget: "windows"
- Keywords: ["window", "glass", "pane", "sash", "casement", "dormer", "frame"]

## ??? Components to Create/Modify

| # | File | Type | Purpose |
|---|------|------|---------|
| 1 | `Agents/PromptAnalyzer.cs` | NEW | Parse dataset prompt ? extract detection intent |
| 2 | `Configuration/Dtos/AgentResponseDto.cs` | MODIFY | Add generic DTOs (not window-specific) |
| 3 | `Agents/VisionMaskAgentExecutor.cs` | MODIFY | Use PromptAnalyzer, remove hardcoding |
| 4 | `vectorappApplicationModule.cs` | MODIFY | Register PromptAnalyzer in DI |

## ?? PromptAnalyzer (The Key Service)

**One job:** Parse Dataset.SystemPrompt ? Extract detection keywords

**Supports:**
- "Analyze for WINDOWS. Look for: window, glass, pane"
- "Find DOORS in this image. Keywords: door, gate, entrance"
- "Detect TREES. Characteristics: foliage, green, trunk"

**Returns:** DetectionIntent with keywords for filtering

```csharp
public class PromptAnalyzer
{
    public DetectionIntent AnalyzePrompt(string systemPrompt)
    {
        // Parse prompt, extract keywords, return intent
        // Keywords used for tag filtering (not hardcoded!)
    }
}
```

## ?? Response Structure (Generic, Not Windows-Specific)

### BEFORE
```json
{
  "masks": [],
  "metadata": {
    "WindowRelatedTags": ["window"],
    "ObjectCounts": {}
  }
}
```
? Windows-specific names and structure

### AFTER
```json
{
  "detectedFeatures": [
    {
      "label": "window",
      "confidence": 0.93,
      "matchType": "keyword_match"
    }
  ],
  "analysisMetadata": {
    "detectionIntent": {
      "primaryTarget": "windows",
      "keywords": ["window", "glass", "pane"]
    },
    "matchingTags": ["window"],
    "summary": "Found 1 window."
  }
}
```
? Generic, works for any detection type

## ?? How to Use

### Create Different Datasets (Users Do This)
```sql
-- Window Detective
INSERT INTO Datasets 
  (Name, AgentType, SystemPrompt)
VALUES 
  ('Window Detective', 'VisionMask', 
   'Analyze for WINDOWS. Look for: window, glass, pane...');

-- Door Detective (Same Code!)
INSERT INTO Datasets 
  (Name, AgentType, SystemPrompt)
VALUES 
  ('Door Detective', 'VisionMask', 
   'Analyze for DOORS. Look for: door, entrance, gate...');
```

### Call Same Endpoint (Code Stays Same)
```csharp
// Call with window dataset ? Detects windows
await agent.ExecuteAsync(windowDataset, prompt, images);

// Call with door dataset ? Detects doors (same code!)
await agent.ExecuteAsync(doorDataset, prompt, images);
```

## ?? Processing Flow

```
Dataset (User Creates)
    ?
    ?? Name: "Window Detective"
    ?? SystemPrompt: "Analyze for WINDOWS. Look for: ..."
         ?
PromptAnalyzer (Extracts Intent)
    ?
    ?? PrimaryTarget: "windows"
    ?? Keywords: ["window", "glass", "pane", ...]
         ?
VisionMaskAgentExecutor (Generic Processing)
    ?
    1. Call Azure Vision API
    2. Get tags, objects, description
    3. Filter using keywords (not hardcoded!)
    4. Create DetectedFeatureDto (generic)
    5. Populate metadata with intent
         ?
Response (Rich & Abstract)
    ?
    ?? detectionIntent (what was looked for)
    ?? detectedFeatures (what was found)
    ?? analysisMetadata (complete story)
    ?? summary (human-readable)
```

## ? Implementation Steps

**Phase 1: Foundation** (1-2 hours)
- [ ] Create PromptAnalyzer service
- [ ] Add DetectionIntent class
- [ ] Create Unit tests for prompt parsing

**Phase 2: Refactor DTOs** (30 minutes)
- [ ] Add DetectedFeatureDto
- [ ] Add AnalysisMetadataDto
- [ ] Add DetectionIntentDto
- [ ] Update VisionMaskResponseDto

**Phase 3: Update Executor** (1-2 hours)
- [ ] Inject PromptAnalyzer
- [ ] Parse dataset.SystemPrompt
- [ ] Use keywords for filtering (not hardcoded)
- [ ] Populate rich metadata
- [ ] Remove all hardcoded tag arrays

**Phase 4: Integration** (30 minutes)
- [ ] Register PromptAnalyzer in DI
- [ ] Update application module
- [ ] Test dependency injection

**Phase 5: Testing** (1-2 hours)
- [ ] Test with window detection dataset
- [ ] Test with door detection dataset
- [ ] Test with furniture detection dataset
- [ ] Test with multi-feature detection
- [ ] Verify generic responses

**Phase 6: Documentation** (30 minutes)
- [ ] Document prompt syntax
- [ ] Create example datasets
- [ ] Update user documentation

**Total Estimated Time: 4-6 hours**

## ?? Test Scenarios

### Test 1: Prompt Parsing
```csharp
var prompt = "Analyze for WINDOWS. Look for: window, glass, pane";
var intent = analyzer.AnalyzePrompt(prompt);

Assert.Equal("windows", intent.PrimaryTarget);
Assert.Contains("window", intent.Keywords);
Assert.Contains("glass", intent.Keywords);
```

### Test 2: Generic Processing
```csharp
// Same code, different datasets
var windowResult = await executor.ExecuteAsync(windowDataset, prompt, images);
var doorResult = await executor.ExecuteAsync(doorDataset, prompt, images);

// Both succeed, different detection intent
Assert.Equal("windows", windowResult.AnalysisMetadata.DetectionIntent.PrimaryTarget);
Assert.Equal("doors", doorResult.AnalysisMetadata.DetectionIntent.PrimaryTarget);
```

### Test 3: Keyword Filtering
```csharp
// Tags from Azure Vision
var allTags = ["window", "building", "glass", "house"];

// Keywords from prompt (for windows)
var windowKeywords = ["window", "glass", "pane"];

// Filtering should use keywords, not hardcoded array
var matching = allTags.Where(t => 
    windowKeywords.Any(k => t.Contains(k))
).ToList();

Assert.Contains("window", matching);
Assert.Contains("glass", matching);
Assert.DoesNotContain("house", matching);
```

## ?? Benefits Summary

| Aspect | Before | After |
|--------|--------|-------|
| **Hardcoding** | Yes (["window", "glass"]) | No (from prompt) |
| **New Detection Type** | Code + Deploy | Create dataset |
| **Response DTOs** | Windows-specific | Generic/Abstract |
| **Extensibility** | Limited | Infinite |
| **User Flexibility** | Developers only | Anyone |
| **Reusability** | Single-purpose | Multi-purpose |
| **Maintainability** | Hard | Easy |

## ?? Learning Path

1. **Understand the Problem** (5 min)
   ? Read: `VISIONMASK_METADATA_DECISION_GUIDE.md`

2. **Learn the Architecture** (15 min)
   ? Read: `VISIONMASK_METADATA_DRIVEN_ARCHITECTURE.md`

3. **Implement It** (3-4 hours)
   ? Follow: `VISIONMASK_METADATA_IMPLEMENTATION.md`

4. **Execute & Test** (1-2 hours)
   ? Use: `VISIONMASK_METADATA_DRIVEN_SUMMARY.md`

5. **Deploy & Document** (1 hour)
   ? Share with team

## ?? Files in This Package

1. **VISIONMASK_METADATA_DECISION_GUIDE.md**
   - Quick decisions
   - Architecture overview
   - Before/after comparison

2. **VISIONMASK_METADATA_DRIVEN_ARCHITECTURE.md**
   - Complete architecture
   - Component design
   - Configuration examples
   - Code examples

3. **VISIONMASK_METADATA_IMPLEMENTATION.md**
   - Step-by-step implementation
   - Actual code to write
   - Integration points
   - DI registration

4. **VISIONMASK_METADATA_DRIVEN_SUMMARY.md**
   - Executive summary
   - Files to change
   - Implementation roadmap
   - Success metrics

5. **VISIONMASK_METADATA_DRIVEN_INDEX.md** (This File)
   - Navigation guide
   - Quick reference
   - Complete package overview

## ? Quick Start

1. **Read** VISIONMASK_METADATA_DECISION_GUIDE.md (5 min)
2. **Implement** VISIONMASK_METADATA_IMPLEMENTATION.md (3-4 hours)
3. **Test** with multiple datasets
4. **Deploy** with confidence

## ?? Key Questions Answered

**Q: How do I add window detection without modifying code?**
A: Create a dataset with prompt specifying windows. PromptAnalyzer reads it.

**Q: How do I detect doors instead?**
A: Create a dataset with prompt specifying doors. Same code handles it!

**Q: Are response DTOs windows-specific?**
A: No! DetectedFeatureDto and AnalysisMetadataDto are completely generic.

**Q: Can I detect multiple object types?**
A: Yes! Create dataset with all keywords: "Analyze for ARCHITECTURE. Look for: window, door, roof..."

**Q: Who creates datasets?**
A: Anyone! No code knowledge needed—just write the prompt.

## ?? Outcome

**You Will Have:**
- ? Completely metadata-driven Vision Mask Agent
- ? Zero hardcoded object detection
- ? Generic, abstract response DTOs
- ? Prompt-based detection intent extraction
- ? Infinite extensibility
- ? Production-ready implementation

**Users Can:**
- ? Create new detection types by creating datasets
- ? Change detection by changing prompts
- ? Detect windows, doors, trees, vehicles, people, etc.
- ? Use same API endpoint for all detection types

**Code Is:**
- ? Clean and maintainable
- ? Free of hardcoding
- ? Reusable across use cases
- ? Extensible without limits
- ? Fully metadata-driven

---

## ?? Ready to Implement?

Start with: **VISIONMASK_METADATA_DECISION_GUIDE.md** (5 minutes)

Then follow: **VISIONMASK_METADATA_IMPLEMENTATION.md** (3-4 hours)

Result: **Completely metadata-driven Vision Mask Agent!** ?

---

**Package Created:** September 2026  
**Status:** ? Complete & Ready to Implement  
**Time to Deploy:** 4-6 hours  
**Complexity:** Medium  
**Impact:** High - Infinite extensibility!
