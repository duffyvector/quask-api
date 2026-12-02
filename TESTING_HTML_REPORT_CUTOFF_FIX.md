# Quick Test Guide - HTML Report Cutoff Fix

## ? Verify the Fix is Working

### Step 1: Check Logs for Token Calculation

After deploying and running a report, look in your debug/application logs for:

```
[INFO] Token calculation: Prompt?7250, Reserved Output=90000, Final max_tokens=82750
[INFO] Calling AI with model: claude-haiku-4-5-20251001, max_tokens: 82750
```

**What this means:**
- ? Fix is active if you see "Dynamic based on prompt size" message
- ? Old code if you see hardcoded "max_tokens: 16384"

---

### Step 2: Test with Different CSV Sizes

#### Test Case 1: Small CSV (Should Always Work)
```csv
Name,Amount,Date
John,1000,2024-01-01
Jane,2000,2024-01-02
```

**Expected Result:** ? Complete HTML with all elements

---

#### Test Case 2: Medium CSV (This Was Broken Before)
```csv
Name,Amount,Date,Region,Department
John,1000,2024-01-01,North,Sales
Jane,2000,2024-01-02,South,Marketing
Bob,1500,2024-01-03,East,Support
Alice,2500,2024-01-04,West,Engineering
...repeat for 100 rows total...
```

**Expected Result:** 
- ? Complete HTML (FIXED)
- ? Would have been truncated before

---

#### Test Case 3: Large CSV (Now Optimized)
```csv
Name,Amount,Date,Region,Department,Status
...1000+ rows...
```

**Expected Result:**
- ? Complete report with sampling in logs
- Log message: "Large dataset (1000 rows) - providing summary + sample instead"

---

### Step 3: Verify HTML Completeness

Check the generated HTML for:

```html
<!-- ? These should all be present -->
<!DOCTYPE html>
<html>
  <head>
    <title>...</title>
    <style>...</style>
  </head>
  <body>
    <!-- Content here -->
  </body>
</html>
<!-- ? Must have closing tags -->
```

**? Truncation Indicators:**
- Missing `</body>` tag
- Missing `</html>` tag  
- Ends with incomplete tag like `<div class="chart" style="`
- Report stops mid-sentence

---

### Step 4: Monitor the Application Log

Look for these messages to confirm fix is working:

**Good Signs (Fix Working):**
```
[INFO] Token calculation: Prompt?7250, Reserved Output=90000, Final max_tokens=82750
[INFO] AI generated HTML report (45321 bytes)
[INFO] HTML contains template variables - C# will substitute actual values
```

**Warning Signs (Possible Issue):**
```
[WARN] HTML report may be truncated - missing closing tags
[WARN] Missing </html>: True, Missing </body>: True
[INFO] Added missing </body> tag
[INFO] Added missing </html> tag
```

The warnings mean truncation was detected and auto-repaired. This is better than the old behavior (completely broken HTML), but indicates token budget was tight.

**Error (Something Wrong):**
```
[ERROR] AI response content is empty or contains no text blocks
```

This means Claude returned nothing - check:
1. API key is valid
2. Network connectivity
3. Dataset configuration

---

## ?? SQL Testing (Advanced)

If you want to test the fix at the database level:

```sql
-- Create test dataset if you don't have one
INSERT INTO Datasets (
    Id, Name, AgentType, SystemPrompt, AIEndPoint, TenantId, CreatorUserId, CreationTime
) VALUES (
    NEWID(), 
    'Test Report Agent',
    'Report',
    'Generate a professional sales report in HTML format.',
    'anthropic',
    1,
    1,
    GETUTCDATE()
)

-- Test different CSV sizes
DECLARE @DatasetId UNIQUEIDENTIFIER = (SELECT TOP 1 Id FROM Datasets WHERE Name = 'Test Report Agent')
DECLARE @SmallCsv NVARCHAR(MAX) = 'Name,Amount' + CHAR(10) + 'John,1000' + CHAR(10) + 'Jane,2000'
DECLARE @MediumCsv NVARCHAR(MAX) = ... -- 100 rows
DECLARE @LargeCsv NVARCHAR(MAX) = ... -- 1000 rows

-- Execute report through your API or application code
-- The logs will show token calculation
```

---

## ?? Performance Expectations

### Token Usage Pattern

| Step | Tokens | Example |
|------|--------|---------|
| System Prompt | 500-1000 | "You are a report generator..." |
| Header/Footer Requirements | 1000-2000 | Detailed formatting instructions |
| Small CSV (10 rows) | 500-1000 | Table structure + data |
| Medium CSV (100 rows) | 3000-5000 | Larger dataset |
| Large CSV (1000+ rows) | 10000-20000+ | **? Gets sampled** |
| HTML Output (1-page) | 2000-5000 | Complete document |
| HTML Output (5-page) | 8000-15000 | Report with tables/charts |
| HTML Output (20+ page) | 30000-50000 | Comprehensive report |

### Total Token Budget Allocation

```
Total Available: 200,000 tokens (Claude 3.x context window)

Before Fix:
- Output locked to: 16,384 tokens
- Problem: Not enough for complex reports

After Fix:
- Prompt dynamically calculated
- Output gets: min(90,000, remaining tokens)
- Much better for realistic reports
```

---

## ?? Comparison: Before vs After

### Scenario: 100-row CSV Report

#### BEFORE (Broken)
```
1. Calculate tokens needed
   - Prompt: 5,000 tokens
   - Output: 16,384 tokens (hardcoded)
   
2. Claude generates:
   - Gets 11,384 tokens to output HTML
   - Stops mid-report
   
3. Result: ? Truncated HTML
   Missing: closing tags, last tables, footer
```

#### AFTER (Fixed)
```
1. Calculate tokens needed
   - Prompt: 5,000 tokens
   - Output: 195,000 - 5,000 - 1,000 = 90,000 tokens available
   
2. Claude generates:
   - Gets 90,000 tokens to output HTML
   - Completes entire report
   
3. Result: ? Complete HTML
   Includes: all tables, all sections, closing tags
```

---

## ?? Troubleshooting

### Issue 1: Still Getting "NoDataReturned"

**Cause:** Not related to this fix (that was separate issue)
**Solution:** Check your agent logic JSON configuration

### Issue 2: HTML Truncation Still Happening

**Check:**
1. Is app restarted? (Hot reload doesn't always work)
2. Look for log: `"Token calculation:"`
   - If not present: Old code still running
   - If present: Check the `max_tokens` value
   
3. If `max_tokens` is still 16384:
   - Force full rebuild: `dotnet clean && dotnet build && dotnet run`

### Issue 3: Very Large Reports Still Truncate

**Cause:** Report needs more than 90,000 tokens
**Solutions:**
1. Reduce CSV size (maybe paginate into multiple reports)
2. Simplify styling in system prompt
3. Use simpler HTML structure (less CSS)
4. Check if CSV data is being sampled properly

**Debug:** Look for log:
```
Large dataset (1234 rows) - providing summary + sample instead
```

If NOT seeing this for large CSVs, verify BuildDataContext is being called.

### Issue 4: Random Truncation on Some Reports

**Cause:** Token count varies with:
- CSV content (numbers vs text)
- System prompt complexity
- Data variation

**Solution:** No action needed - the dynamic allocation handles this
Just monitor logs to see variation:
```
Report 1: max_tokens=75,000
Report 2: max_tokens=62,000
Report 3: max_tokens=88,000
```
(These are all healthy - they're dynamic based on prompt size)

---

## ? Summary Checklist

After deploying the fix:

- [ ] Logs show "Token calculation:" message
- [ ] Small reports work (always did)
- [ ] Medium reports work (FIXED)
- [ ] Large reports work (optimized)
- [ ] Generated HTML has closing tags
- [ ] No truncation warnings in logs
- [ ] Reports display correctly
- [ ] PDFs generate without errors

---

## ?? Next Steps

1. **Deploy** the updated `ReportAgentExecutor.cs` (build is successful ?)
2. **Test** with your actual datasets using the scenarios above
3. **Monitor** logs for the token calculation messages
4. **Report** back if you see any issues

**Expected Outcome:** All HTML reports should now generate completely without cutoff!

