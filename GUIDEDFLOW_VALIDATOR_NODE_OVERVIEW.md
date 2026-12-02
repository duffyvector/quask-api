# Guided Flow Validator Node - Complete Overview

## ?? Problem Solved

When collecting user input (postal codes, county selections, phone numbers, etc.), you often need to validate that the input is correct before proceeding. The **Validator Node** provides flexible, declarative validation without complex nested logic.

### Example Scenario
- User enters a postal code manually
- You want to validate it against a list of valid codes
- If invalid, ask them to try again (up to 3 times)
- If they exceed retries, route to an error handler
- If valid, optionally normalize it (uppercase, format) and continue

## ?? Validation Strategies (In Priority Order)

The Validator Node supports **5 strategies**, choose based on your use case:

### 1. **allowedValues** (Recommended for fixed lists)
Best for: Postal codes, counties, product types with known lists

```json
{
  "validationStrategy": "allowedValues",
  "strategyConfig": {
    "values": ["12345", "23456", "34567", "45678"],
    "caseSensitive": false,
    "allowPartialMatch": false
  }
}
```

**Pros:**
- ? Fast (direct lookup)
- ? Simple configuration
- ? Exact or partial matching support

**Cons:**
- ? Requires maintaining a list
- ? Not flexible for formats like phone numbers

---

### 2. **regex** (Best for format validation)
Best for: Phone numbers, ZIP+4, email-like patterns, SKUs

```json
{
  "validationStrategy": "regex",
  "strategyConfig": {
    "pattern": "^\\d{5}(-\\d{4})?$",
    "caseSensitive": false
  }
}
```

**Examples:**
- US ZIP: `^\\d{5}(-\\d{4})?$` (12345 or 12345-6789)
- US Phone: `^[\\d\\s\\-\\(\\)\\+]+$` (flexible phone format)
- Postal Code: `^[A-Z0-9\\s-]{6,10}$` (UK-style)

**Pros:**
- ? Flexible format checking
- ? No database needed
- ? Works offline

**Cons:**
- ? Requires regex knowledge
- ? Can't validate against external data

---

### 3. **function** (For advanced server-side logic)
Best for: Database lookups, API validations, complex business rules

```json
{
  "validationStrategy": "function",
  "strategyConfig": {
    "endpoint": "https://api.example.com/validate-postal-code",
    "method": "POST",
    "timeout": 5000
  }
}
```

**Phase:** Not yet implemented (Phase 2+)

**Example Use Cases:**
- Check if postal code exists in service area
- Look up county from postal code
- Verify appointment availability
- Check inventory levels

---

### 4. **rag** (For natural language understanding)
Best for: Ambiguous or free-form input, spelling variations, abbreviations

```json
{
  "validationStrategy": "rag",
  "strategyConfig": {
    "prompt": "Is '{value}' a valid {fieldType}? Answer yes/no.",
    "confidence": 0.8
  }
}
```

**Phase:** Not yet implemented (Phase 2+)

**Example Scenarios:**
- User types "New York County" ? validate as valid county
- User types "Manhattan" ? recognize as NYC location
- User types "same-day" ? interpret as "Emergency" urgency

**Benefits:**
- ? Handles variations and synonyms
- ? Intelligent interpretation
- ? Most flexible

**Drawbacks:**
- ? Slower (LLM call)
- ? Non-deterministic results
- ? More expensive

---

### 5. **custom** (For specialized logic)
Best for: Multi-step validation, business logic, combinations of above

```json
{
  "validationStrategy": "custom",
  "strategyConfig": {
    "expression": "isValidPostalCode(value) && isInServiceArea(value)"
  }
}
```

**Phase:** Not yet implemented (Phase 2+)

---

## ?? Node Configuration

### Complete Validator Node Example

```json
{
  "id": "postal-code-validator",
  "type": "validator",
  "name": "Validate Postal Code",
  "description": "Ensure postal code is in our service area",
  
  "variableName": "postalCode",
  "validationStrategy": "allowedValues",
  "strategyConfig": "{\"values\": [\"12345\", \"23456\", \"34567\"], \"caseSensitive\": false}",
  
  "maxRetries": 3,
  "errorMessage": "'{value}' is not in our service area. Please enter a valid postal code.",
  "maxRetriesExceededMessage": "We couldn't find a matching postal code. Let's move on.",
  "helpMessage": "Example: Enter your 5-digit postal code (e.g., 12345)",
  
  "normalizeOnSuccess": "{\"transform\": \"uppercase\"}",
  "successNodeId": "county-selection",
  "errorNodeId": "no-service-error",
  
  "resultVariableName": "postalCodeValid",
  "errorDetailVariableName": "postalCodeError"
}
```

### Key Properties Explained

| Property | Type | Purpose | Example |
|----------|------|---------|---------|
| `variableName` | string | Variable to validate (from previous Input node) | `"postalCode"` |
| `validationStrategy` | string | Which strategy to use | `"allowedValues"`, `"regex"`, etc. |
| `strategyConfig` | JSON string | Strategy-specific configuration | Varies by strategy |
| `maxRetries` | int | How many times to ask before giving up | `3` |
| `errorMessage` | string | Show on validation failure | `"'{value}' is invalid"` |
| `helpMessage` | string | Show after first failure | `"Format: ###-###-####"` |
| `normalizeOnSuccess` | JSON string | Transform input if valid | `{"transform": "uppercase"}` |
| `successNodeId` | string | Where to go if valid | `"next-step"` |
| `errorNodeId` | string | Where to go after max retries | `"manual-entry"` |
| `resultVariableName` | string | Store validation result (true/false) | `"postalCodeValid"` |
| `errorDetailVariableName` | string | Store error reason code | `"postalCodeError"` |

---

## ?? Flow Diagram

### User Journey Through Validator Node

```
???????????????????????
?   INPUT NODE        ?
? "Enter postal code" ?
???????????????????????
           ?
           ?
???????????????????????????
?  VALIDATOR NODE         ?
? - Read user input       ?
? - Apply validation      ?
? - Check against config  ?
???????????????????????????
           ?
      ???????????
      ?          ?
      ?          ?
   VALID?    INVALID?
      ?          ?
      ?          ???????????????
      ?          ?             ?
      ?          ?             ?
      ?      Retry<Max?    Max Retries?
      ?          ?             ?
      ?       YES?NO           ?
      ?          ?             ?
      ?          ?             ?
  NORMALIZE   ASK_AGAIN   ERROR_NODE
      ?          ?             ?
      ?          ?             ?
  SUCCESS_      (back to       ?
  NODE          validator)     ?
      ?                        ?
      ??????????????????????????
                   ?
                   ?
            (Final Routing)
```

---

## ?? Practical Examples

### Example 1: Postal Code with Allowed Values

```json
{
  "id": "postal-validator",
  "type": "validator",
  "name": "Validate Service Area",
  "variableName": "postalCode",
  "validationStrategy": "allowedValues",
  "strategyConfig": "{\"values\": [\"01001\", \"02101\", \"03101\", \"04101\"], \"caseSensitive\": false}",
  "maxRetries": 3,
  "errorMessage": "Sorry, we don't service postal code '{value}'. Try another?",
  "helpMessage": "We serve: 01001, 02101, 03101, 04101",
  "successNodeId": "county-select",
  "errorNodeId": "unavailable-message"
}
```

### Example 2: Phone Number with Regex

```json
{
  "id": "phone-validator",
  "type": "validator",
  "name": "Validate Phone Number",
  "variableName": "phoneNumber",
  "validationStrategy": "regex",
  "strategyConfig": "{\"pattern\": \"^[\\\\d\\\\s\\\\-\\\\(\\\\)\\\\+]+$\", \"caseSensitive\": false}",
  "maxRetries": 2,
  "errorMessage": "'{value}' doesn't look like a valid phone number.",
  "helpMessage": "Enter a 10+ digit phone number (e.g., 555-123-4567)",
  "normalizeOnSuccess": "{\"transform\": \"format\", \"formatPattern\": \"(###) ###-####\"}",
  "successNodeId": "confirmation",
  "errorNodeId": "contact-us-instead"
}
```

### Example 3: County Selection (chained validation)

```json
{
  "postal-code-input": {
    "type": "input",
    "prompt": "What's your postal code?",
    "variableName": "postalCode",
    "fieldType": "text",
    "nextNodeId": "postal-validator"
  },
  "postal-validator": {
    "type": "validator",
    "variableName": "postalCode",
    "validationStrategy": "regex",
    "strategyConfig": "{\"pattern\": \"^\\\\d{5}(-\\\\d{4})?$\"}",
    "errorMessage": "'{value}' is not a valid postal code format.",
    "maxRetries": 2,
    "successNodeId": "county-input",
    "errorNodeId": "sorry-message"
  },
  "county-input": {
    "type": "input",
    "prompt": "Which county?",
    "variableName": "county",
    "fieldType": "select",
    "options": ["County A", "County B", "County C"],
    "switchNodeId": "confirm-switch"
  }
}
```

---

## ?? Error Handling Strategies

### Strategy 1: Strict Validation (Recommended)
```json
{
  "maxRetries": 3,
  "errorMessage": "Invalid postal code. Please try again.",
  "successNodeId": "next-step",
  "errorNodeId": "manual-lookup"  // User calls support instead
}
```

### Strategy 2: Helpful Hints
```json
{
  "maxRetries": 3,
  "errorMessage": "'{value}' is not recognized.",
  "helpMessage": "Hint: Your postal code should be 5 digits. Example: 12345",
  "successNodeId": "next-step",
  "errorNodeId": "support-request"
}
```

### Strategy 3: Fallback Alternative
```json
{
  "maxRetries": 2,
  "errorMessage": "Can't validate postal code. Let's try a different approach.",
  "successNodeId": "next-step",
  "errorNodeId": "manual-county-select"  // Skip postal, pick county instead
}
```

---

## ? Normalization Options

When validation succeeds, you can automatically transform the input:

### Available Transformations

```json
"normalizeOnSuccess": {
  "transform": "uppercase"     // "12345" ? "12345" (for postal)
  // or
  "transform": "lowercase"     // "ABC" ? "abc"
  // or
  "transform": "trim"          // "  hello  " ? "hello"
  // or
  "transform": "format",
  "formatPattern": "(###) ###-####"  // Phone formatting
}
```

### Phone Number Formatting Example

**Input:** `5551234567`  
**Config:** `{"transform": "format", "formatPattern": "(###) ###-####"}`  
**Output:** `(555) 123-4567`

---

## ?? Best Practices

### ? DO:
1. **Use allowedValues for finite lists** - Postal codes, counties, product types
2. **Use regex for format validation** - Phone, email, SKU patterns
3. **Provide helpful error messages** - Include examples or hints
4. **Set reasonable retry limits** - Usually 2-3 retries before giving up
5. **Chain validators strategically** - Validate format first, then existence

### ? DON'T:
1. **Expect function/rag strategies now** - They're Phase 2+ (not implemented yet)
2. **Use overly strict regex** - Allow format variations users expect
3. **Show technical error codes** - Use friendly messages
4. **Validate on every keystroke** - Only validate on complete input
5. **Create long retry loops** - Users get frustrated after 2-3 attempts

---

## ?? Variable Tracking

Validators can store results for later use:

```json
"resultVariableName": "postalCodeValid",      // Stores: "true" or "false"
"errorDetailVariableName": "postalCodeError"  // Stores error code if failed
```

These variables can be used in downstream nodes via placeholders:
```json
"message": "Postal code validation result: {postalCodeValid}"
```

---

## ?? Retry Counter Mechanics

Internal retry tracking (not directly exposed):

```csharp
// Validator internally tracks retries with key:
$"__validator_retries_{node.Id}"

// On each failure, increments counter
// When counter >= maxRetries:
//   - Routes to errorNodeId
//   - Shows maxRetriesExceededMessage
//   - Continues flow
```

---

## ?? Future Enhancements (Phase 2+)

### Function Strategy
```json
{
  "validationStrategy": "function",
  "strategyConfig": {
    "endpoint": "https://api.example.com/validate",
    "method": "POST",
    "timeout": 5000,
    "body": {"postalCode": "{value}", "serviceArea": true}
  }
}
```

### RAG Strategy
```json
{
  "validationStrategy": "rag",
  "strategyConfig": {
    "prompt": "Is '{value}' a valid {fieldType} in {context}?",
    "confidence": 0.8,
    "fallbackIfFailed": "allowedvalues"  // Fallback strategy
  }
}
```

### Custom Strategy
```json
{
  "validationStrategy": "custom",
  "strategyConfig": {
    "expression": "isValidPostalCode(value, region) && isInServiceArea(value)"
  }
}
```

---

## ?? Quick Reference

### Validator Node JSON Template

```json
{
  "id": "my-validator",
  "type": "validator",
  "name": "Human-readable name",
  "description": "What this validates",
  
  "variableName": "fieldToValidate",
  "validationStrategy": "allowedValues|regex|function|rag|custom",
  "strategyConfig": "JSON string with strategy-specific config",
  
  "maxRetries": 3,
  "errorMessage": "User-friendly error message with {value} placeholder",
  "maxRetriesExceededMessage": "Message when retries exhausted",
  "helpMessage": "Helpful hint after first failure",
  
  "normalizeOnSuccess": "Optional JSON string with transform config",
  "successNodeId": "next-node-on-valid",
  "errorNodeId": "node-on-max-retries",
  
  "resultVariableName": "optional-variable-for-result",
  "errorDetailVariableName": "optional-variable-for-error-code"
}
```

---

## ?? Support & Questions

- **Strategy not working?** Check `strategyConfig` JSON format
- **Retries not limiting?** Ensure `maxRetries` is set appropriately
- **Normalization not applied?** Check `normalizeOnSuccess` JSON structure
- **Variables not accessible?** Use exact variable names (case-insensitive in code)
