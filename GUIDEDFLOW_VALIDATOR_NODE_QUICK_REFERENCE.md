# Validator Node - Quick Reference Guide

## ?? Quick Start

### Step 1: Add Input Node (Collect Data)
```json
{
  "type": "input",
  "prompt": "What's your postal code?",
  "variableName": "postalCode",
  "nextNodeId": "postal-validator"
}
```

### Step 2: Add Validator Node (Validate Data)
```json
{
  "type": "validator",
  "variableName": "postalCode",
  "validationStrategy": "allowedValues",
  "strategyConfig": "{\"values\": [\"12345\", \"23456\"], \"caseSensitive\": false}",
  "successNodeId": "next-step",
  "errorNodeId": "error-handler"
}
```

### Step 3: Handle Success/Error
```json
{
  "id": "next-step",
  "type": "message",
  "message": "Great! Your postal code is {postalCode}. Let's continue."
}
```

---

## ?? Validation Strategies at a Glance

| Strategy | Use Case | Example | Status |
|----------|----------|---------|--------|
| **allowedValues** | Fixed list of valid options | Postal codes, counties | ? Ready |
| **regex** | Format validation | Phone, ZIP+4, email | ? Ready |
| **function** | Database/API lookup | Verify postal code exists | ?? Phase 2+ |
| **rag** | Natural language interpretation | Abbreviations, synonyms | ?? Phase 2+ |
| **custom** | Complex business logic | Multi-step validation | ?? Phase 2+ |

---

## ?? Configuration Templates

### Template 1: Allowed Values (Most Common)
```json
{
  "id": "postal-validator",
  "type": "validator",
  "variableName": "postalCode",
  "validationStrategy": "allowedValues",
  "strategyConfig": "{\"values\": [\"01001\", \"02101\", \"03101\"], \"caseSensitive\": false, \"allowPartialMatch\": false}",
  "maxRetries": 3,
  "errorMessage": "'{value}' is not in our service area.",
  "helpMessage": "Try: 01001, 02101, or 03101",
  "successNodeId": "continue",
  "errorNodeId": "no-service"
}
```

### Template 2: Regex (Format Validation)
```json
{
  "id": "phone-validator",
  "type": "validator",
  "variableName": "phoneNumber",
  "validationStrategy": "regex",
  "strategyConfig": "{\"pattern\": \"^[\\\\d\\\\s\\\\-\\\\(\\\\)\\\\+]{10,}$\", \"caseSensitive\": false}",
  "maxRetries": 2,
  "errorMessage": "'{value}' needs at least 10 digits.",
  "helpMessage": "Format: (555) 123-4567",
  "normalizeOnSuccess": "{\"transform\": \"format\", \"formatPattern\": \"(###) ###-####\"}",
  "successNodeId": "continue",
  "errorNodeId": "manual-entry"
}
```

### Template 3: With Normalization
```json
{
  "id": "postal-validator",
  "type": "validator",
  "variableName": "postalCode",
  "validationStrategy": "allowedValues",
  "strategyConfig": "{\"values\": [\"CA\", \"NY\", \"TX\"], \"caseSensitive\": false}",
  "normalizeOnSuccess": "{\"transform\": \"uppercase\"}",
  "successNodeId": "continue",
  "errorNodeId": "error"
}
```

---

## ?? Common Use Cases

### Use Case 1: Postal Code Validation
**Scenario:** User must be in service area
```json
{
  "type": "validator",
  "variableName": "postalCode",
  "validationStrategy": "allowedValues",
  "strategyConfig": "{\"values\": [\"12345\", \"23456\", \"34567\"]}",
  "errorMessage": "We don't service '{value}'. Try another.",
  "maxRetries": 3,
  "successNodeId": "next-question",
  "errorNodeId": "service-unavailable"
}
```

### Use Case 2: Phone Number Validation
**Scenario:** Collect valid phone for callback
```json
{
  "type": "validator",
  "variableName": "phone",
  "validationStrategy": "regex",
  "strategyConfig": "{\"pattern\": \"^[\\\\d\\\\s\\\\-\\\\(\\\\)\\\\+]{10,}$\"}",
  "errorMessage": "Phone must be 10+ digits.",
  "normalizeOnSuccess": "{\"transform\": \"format\", \"formatPattern\": \"(###) ###-####\"}",
  "maxRetries": 2,
  "successNodeId": "confirm",
  "errorNodeId": "try-email"
}
```

### Use Case 3: County Selection with Postal Lookup
**Scenario:** Validate postal code, then show relevant counties
```json
{
  "postal-input": {
    "type": "input",
    "variableName": "postalCode",
    "nextNodeId": "postal-validator"
  },
  "postal-validator": {
    "type": "validator",
    "variableName": "postalCode",
    "validationStrategy": "regex",
    "strategyConfig": "{\"pattern\": \"^\\\\d{5}(-\\\\d{4})?$\"}",
    "successNodeId": "county-select",
    "errorNodeId": "postal-error"
  },
  "county-select": {
    "type": "input",
    "prompt": "Which county?",
    "variableName": "county",
    "fieldType": "select",
    "options": ["County A", "County B", "County C"],
    "nextNodeId": "confirm"
  }
}
```

### Use Case 4: Product Code Validation
**Scenario:** User enters SKU/product code
```json
{
  "type": "validator",
  "variableName": "productCode",
  "validationStrategy": "regex",
  "strategyConfig": "{\"pattern\": \"^[A-Z]{2}\\\\d{4}$\"}",
  "errorMessage": "'{value}' is not a valid product code. Format: AB1234",
  "maxRetries": 2,
  "successNodeId": "show-product",
  "errorNodeId": "manual-search"
}
```

---

## ?? Storage & Variables

### Storing Validation Results
```json
{
  "type": "validator",
  "resultVariableName": "postalValid",      // Stores "true" or "false"
  "errorDetailVariableName": "postalError"  // Stores error code
}
```

**Available error codes:**
- `"empty_input"` - User entered nothing
- `"invalid_value"` - Value not in allowed list
- `"format_mismatch"` - Regex didn't match

### Using Results Downstream
```json
{
  "type": "message",
  "message": "Postal code valid: {postalValid}"
}
```

---

## ?? Advanced Options

### Partial Matching
Allow substring matches instead of exact:
```json
"strategyConfig": "{\"values\": [\"NYC\", \"NYC County\"], \"allowPartialMatch\": true}"
// "NYC" ? matches both values
```

### Case Sensitivity
```json
"strategyConfig": "{\"values\": [\"CA\", \"NY\"], \"caseSensitive\": true}"
// "ca" ? INVALID
// "CA" ? VALID
```

### Format Transformations
```json
"normalizeOnSuccess": {
  "transform": "uppercase"      // "abc" ? "ABC"
  // OR
  "transform": "lowercase"      // "ABC" ? "abc"
  // OR
  "transform": "trim"           // "  text  " ? "text"
  // OR
  "transform": "format",        // Phone formatting
  "formatPattern": "(###) ###-####"
}
```

---

## ?? Error Handling

### Show After First Failure
```json
{
  "errorMessage": "'{value}' is invalid. Try again."
}
```

### Show After Second+ Failure (Hint)
```json
{
  "helpMessage": "Postal code should be 5 digits, like 12345"
  // Shown after retry #2+
}
```

### Show On Max Retries
```json
{
  "maxRetriesExceededMessage": "We couldn't validate that. Let's move on."
}
```

---

## ?? Flow Examples

### Example 1: Simple Validation
```
INPUT ? VALIDATOR ? SUCCESS? ? Continue
                  ? FAIL? ? Error Handler
```

### Example 2: With Retries
```
INPUT ? VALIDATOR ? VALID?  ? Continue
                 ? INVALID? 
                    ?
                 Retry < 3? 
                    ?? YES ? ASK AGAIN ? (back to validator)
                    ?? NO  ? Error Handler
```

### Example 3: Chain Multiple Validators
```
INPUT1 ? VALIDATOR1 ? Continue? ? INPUT2 ? VALIDATOR2 ? NEXT
                  ? No             ?
                    Error Handler  VALIDATOR1 (again for retry)
```

---

## ? Checklist Before Deployment

- [ ] Validate JSON syntax in `strategyConfig`
- [ ] Test with sample valid inputs
- [ ] Test with sample invalid inputs
- [ ] Verify retry limit is reasonable (2-3)
- [ ] Check error messages are user-friendly
- [ ] Confirm `successNodeId` and `errorNodeId` exist
- [ ] If using normalization, verify output format
- [ ] If using regex, test pattern with common variations
- [ ] If using allowedValues, ensure list is complete

---

## ?? Debugging

### Issue: Validation always passes
**Solution:** Check if `strategyConfig` is valid JSON. Invalid JSON = fallback to "valid"

### Issue: Retries not working
**Solution:** Verify `maxRetries` is set to number ? 1

### Issue: Normalized value looks wrong
**Solution:** Check `formatPattern` syntax and test with sample input

### Issue: Variable not accessible downstream
**Solution:** Use exact variable name, case-insensitive in config but check spelling

---

## ?? Next Steps

1. **Try allowedValues** - Simplest strategy, perfect for learning
2. **Then try regex** - More flexible, learn common patterns
3. **Wait for Phase 2+** - Function/RAG strategies coming soon
4. **Combine validators** - Chain multiple for complex flows

---

## ?? Reference Links

- Full Overview: `GUIDEDFLOW_VALIDATOR_NODE_OVERVIEW.md`
- Example Flow: `VALIDATOR_NODE_EXAMPLE.json`
- Node Dtos: `src/vectorapp.Application.Shared/Configuration/Dtos/GuidedFlowNodeDtos.cs`
- Handler: `src/vectorapp.Application/Configuration/Agents/GuidedFlowTopicHandler.cs`
