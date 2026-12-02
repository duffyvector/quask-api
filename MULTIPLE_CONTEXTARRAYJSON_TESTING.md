# Multiple contextArrayJson Fields - Testing & Verification

## Quick Test

### Test Your Period Comparison Use Case

#### Using curl
```bash
curl -X POST "http://localhost:5000/api/reports/generate" \
  -H "Authorization: Bearer <REDACTED>" \
  -F "datasetId=YOUR_DATASET_GUID" \
  -F "csvFile=@your_sales_data.csv" \
  -F 'contextArrayJson={"CurrentYear":"Jan-May 2026"}' \
  -F 'contextArrayJson={"PriorYear":"Jan-May 2025"}' \
  -F 'contextArrayJson={"Store":"Window World of the Carolinas"}' \
  -F 'contextArrayJson={"Region":"Mid-Atlantic"}'
```

#### Expected Response
```json
{
  "success": true,
  "jobId": "550e8400-e29b-41d4-a716-446655440000",
  "agentType": "Report"
}
```

#### Check Logs
You should see:
```
[DEBUG] Added context variable 'CurrentYear' = 'Jan-May 2026' from JSON
[DEBUG] Added context variable 'PriorYear' = 'Jan-May 2025' from JSON
[DEBUG] Added context variable 'Store' = 'Window World of the Carolinas' from JSON
[DEBUG] Added context variable 'Region' = 'Mid-Atlantic' from JSON
[INFO] GenerateReport: Extracted 4 context variables from form fields
```

### Test Using Postman

#### Setup
1. Create POST request to `http://localhost:5000/api/reports/generate`
2. Set Authorization header with your token

#### Body (form-data)
```
Key                   Type    Value
????????????????????????????????????????????????????
datasetId             text    YOUR_DATASET_GUID
csvFile               file    your_sales_data.csv
contextArrayJson      text    {"CurrentYear":"Jan-May 2026"}
contextArrayJson      text    {"PriorYear":"Jan-May 2025"}
contextArrayJson      text    {"Store":"Window World"}
contextArrayJson      text    {"Region":"Mid-Atlantic"}
```

#### Important
Make sure to add **multiple** `contextArrayJson` fields:
1. First `contextArrayJson` field
2. Click "+ Add" and add another `contextArrayJson` field
3. Repeat for each JSON object

#### Expected Result
- ? 200 response with jobId
- ? All 4 context variables extracted
- ? Report generated with all variables substituted

### Test Using PowerShell

```powershell
# Setup
$uri = "http://localhost:5000/api/reports/generate"
$headers = @{
    "Authorization" = "Bearer <REDACTED>"
}

# Prepare form data
$form = @{
    datasetId = "YOUR_DATASET_GUID"
    csvFile = Get-Item "path\to\your_sales_data.csv"
    contextArrayJson = @(
        '{"CurrentYear":"Jan-May 2026"}',
        '{"PriorYear":"Jan-May 2025"}',
        '{"Store":"Window World of the Carolinas"}',
        '{"Region":"Mid-Atlantic"}'
    )
}

# Submit request
$response = Invoke-WebRequest -Uri $uri -Method POST -Headers $headers -Form $form

# Check response
$response.StatusCode  # Should be 200
$response.Content  # Should contain jobId
```

## Detailed Testing

### Test 1: Single contextArrayJson (Backward Compatibility)
```bash
curl -X POST "http://localhost:5000/api/reports/generate" \
  -H "Authorization: Bearer TOKEN" \
  -F "datasetId=..." \
  -F "csvFile=@file.csv" \
  -F 'contextArrayJson={"Year":"2024","Store":"ABC"}'

Expected: Works as before ?
Variables extracted: 2 (Year, Store)
```

### Test 2: Multiple contextArrayJson (New Feature)
```bash
curl -X POST "http://localhost:5000/api/reports/generate" \
  -H "Authorization: Bearer TOKEN" \
  -F "datasetId=..." \
  -F "csvFile=@file.csv" \
  -F 'contextArrayJson={"Year":"2024"}' \
  -F 'contextArrayJson={"Store":"ABC"}' \
  -F 'contextArrayJson={"Region":"Northeast"}'

Expected: All merged ?
Variables extracted: 3 (Year, Store, Region)
```

### Test 3: Nested JSON Flattening
```bash
curl -X POST "http://localhost:5000/api/reports/generate" \
  -H "Authorization: Bearer TOKEN" \
  -F "datasetId=..." \
  -F "csvFile=@file.csv" \
  -F 'contextArrayJson={"period":{"current":"2026","prior":"2025"}}' \
  -F 'contextArrayJson={"location":{"store":"ABC","region":"NE"}}'

Expected: Flattened with dot notation ?
Variables extracted:
  - period.current = "2026"
  - period.prior = "2025"
  - location.store = "ABC"
  - location.region = "NE"
```

### Test 4: Mixed Valid and Invalid JSON
```bash
curl -X POST "http://localhost:5000/api/reports/generate" \
  -H "Authorization: Bearer TOKEN" \
  -F "datasetId=..." \
  -F "csvFile=@file.csv" \
  -F 'contextArrayJson={"Year":"2024"}' \
  -F 'contextArrayJson=invalid_json' \
  -F 'contextArrayJson={"Region":"NE"}'

Expected:
  - First parsed as JSON ?
  - Second treated as plain string (fallback) ?
  - Third parsed as JSON ?
Variables extracted: 3
  - Year = "2024"
  - contextArrayJson = "invalid_json"
  - Region = "NE"
```

### Test 5: Duplicate Keys (Last Wins)
```bash
curl -X POST "http://localhost:5000/api/reports/generate" \
  -H "Authorization: Bearer TOKEN" \
  -F "datasetId=..." \
  -F "csvFile=@file.csv" \
  -F 'contextArrayJson={"Year":"2024"}' \
  -F 'contextArrayJson={"Year":"2025"}' \
  -F 'contextArrayJson={"Year":"2026"}'

Expected: Last value wins ?
Variables extracted:
  - Year = "2026" (last assignment)
```

### Test 6: Complex Real-World Example
```bash
curl -X POST "http://localhost:5000/api/reports/generate" \
  -H "Authorization: Bearer TOKEN" \
  -F "datasetId=..." \
  -F "csvFile=@sales_data.csv" \
  -F 'contextArrayJson={"ReportType":"Sales Analysis"}' \
  -F 'contextArrayJson={"CurrentPeriod":"2026 Q1"}' \
  -F 'contextArrayJson={"PriorPeriod":"2025 Q1"}' \
  -F 'contextArrayJson={"Region":"Mid-Atlantic"}' \
  -F 'contextArrayJson={"Store":"Window World of the Carolinas"}' \
  -F 'contextArrayJson={"Analyst":"John Smith"}'

Expected: All 6 variables extracted ?
contextArray = {
  "ReportType": "Sales Analysis",
  "CurrentPeriod": "2026 Q1",
  "PriorPeriod": "2025 Q1",
  "Region": "Mid-Atlantic",
  "Store": "Window World of the Carolinas",
  "Analyst": "John Smith"
}
```

## Verification Checklist

### ? Functionality Tests
- [ ] Single contextArrayJson field works
- [ ] Multiple contextArrayJson fields all captured
- [ ] All fields available in context dictionary
- [ ] Template variable substitution uses all values
- [ ] Nested JSON is flattened with dot notation
- [ ] Invalid JSON falls back to string value
- [ ] Empty values are skipped
- [ ] Duplicate keys: last value wins

### ? Integration Tests
- [ ] Report generation completes successfully
- [ ] Report contains all substituted variables
- [ ] PDF generated correctly with all variables
- [ ] Email sent with correct variable substitutions
- [ ] Logs show all variables being extracted

### ? Edge Cases
- [ ] Very large JSON objects
- [ ] Deep nested JSON structures
- [ ] Special characters in values
- [ ] Unicode characters
- [ ] Empty/null values
- [ ] Very long field values

### ? Logging
- [ ] DEBUG logs show each variable added
- [ ] DEBUG logs show JSON parsing attempts
- [ ] INFO logs show total count of variables
- [ ] Error logs show any parsing failures

## Performance Check

### Response Time
Should be similar to before (no significant change):
- Parsing time: < 100ms for 10 fields
- No database calls
- No external API calls

### Memory Usage
Minimal impact:
- Each JSON parsed once
- Dictionary stores all key-value pairs
- No large buffers allocated

## Troubleshooting

### If variables not appearing:

1. **Check field names:** Verify you're using `contextArrayJson` (not `contextarray` or other variations)

2. **Check JSON format:** Ensure JSON is valid
   ```bash
   # Valid:
   -F 'contextArrayJson={"key":"value"}'
   
   # Invalid:
   -F 'contextArrayJson={key:value}'
   -F 'contextArrayJson={"key":value}'
   ```

3. **Check logs:** Enable DEBUG logging to see detailed extraction

4. **Check form data:** Verify form fields are being sent
   ```bash
   # This helps debug:
   curl ... -v \
     -F 'contextArrayJson=...'
   # Look for the form data in output
   ```

5. **Test with simple data:** Start with one field, then add more
   ```bash
   # First: Just one field
   -F 'contextArrayJson={"Year":"2024"}'
   
   # Then: Two fields
   -F 'contextArrayJson={"Year":"2024"}' \
   -F 'contextArrayJson={"Store":"ABC"}'
   ```

## Success Indicators

### ? In Response
- Status: 200 OK
- Contains jobId
- Contains "success": true

### ? In Logs
```
[DEBUG] Added context variable 'CurrentYear' = '...' from JSON
[DEBUG] Added context variable 'PriorYear' = '...' from JSON
[DEBUG] Added context variable 'Store' = '...' from JSON
[DEBUG] Added context variable 'Region' = '...' from JSON
[INFO] GenerateReport: Extracted 4 context variables from form fields
```

### ? In Generated Report
- All template variables substituted
- All variables show correct values
- No {{VariableName}} placeholders remaining

### ? In Email
- Subject has variables substituted
- Body has variables substituted
- All context data present

## Build Status
? Build successful

---

Ready to test! ??
