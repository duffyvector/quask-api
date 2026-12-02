# ? Agent Logic JSON - Complete Implementation Checklist

## ?? Pre-Implementation Checklist

### JSON Validation
- [ ] JSON is valid (use https://jsonlint.com/)
- [ ] All string values in `config` are properly escaped
- [ ] No trailing commas
- [ ] All brackets/braces are matched
- [ ] Property names use camelCase consistently

### Configuration Fields
- [ ] `paths` object has at least one path
- [ ] Each path has `id`, `name`, and `conditions` or `actions`
- [ ] Condition `type` is lowercase: "in", "contains", "matches", etc.
- [ ] Condition `target` matches available fields (see list below)
- [ ] Action `type` is lowercase: "rag", "appointment"
- [ ] Action `config` is a valid JSON string (escaped)

### Available Condition Targets
```
? userInput             - Raw user message
? userInputLower        - Lowercased message
? context               - Entire context dict
? time                  - Current DateTime
? customerName          - From ChatSession
? customerEmail         - From ChatSession
? customerPhone         - From ChatSession
? postalCode            - From ChatSession
? county                - From ChatSession
? sessionDurationMinutes - Calculated
? isReturningCustomer   - Session ended before
? appointmentStatus     - From ChatSession
```

### Available Condition Types
```
? "in"           - Value is in array
? "contains"     - Target contains value
? "matches"      - Target matches regex
? "equals"       - Target equals value
? "startswith"   - Target starts with value
? "endswith"     - Target ends with value
? "greaterThan"  - Numeric comparison
? "lessThan"     - Numeric comparison
```

---

## ?? Immediate Deployment (Day 1)

### Step 1: Create Dataset
- [ ] Login to admin panel
- [ ] Navigate to Configuration ? Datasets
- [ ] Create new dataset
- [ ] Name: "Window World Chat"
- [ ] Description: "Multi-path chat agent for appointments, products, services"

### Step 2: Add Agent Logic
- [ ] Copy your JSON configuration
- [ ] Paste into "Agent Logic" field
- [ ] Click Validate (if available)
- [ ] Save Dataset

### Step 3: Test Basic Routing
- [ ] Open Chat page
- [ ] Select your dataset
- [ ] Type: "What products do you have?"
  - Expected: Returns product information from knowledge base
  - Success: ? If you see product details
  - Issue: ? If RAG returns empty, check knowledge chunks exist

- [ ] Type: "I want to schedule an appointment"
  - Expected: Shows appointment scheduling prompt
  - Success: ? If you see appointment message
  - Issue: ?? Won't collect fields yet

- [ ] Type: "How do I fix a broken window?"
  - Expected: Returns service/troubleshooting information
  - Success: ? If you see service tips
  - Issue: ? If empty, verify service knowledge chunks

### Step 4: Verify in Logs
- [ ] Check WebChat logs for "Logic path executed"
- [ ] Verify correct path was matched
- [ ] Check RAG actions executed if applicable

---

## ?? Phase 1 Implementation (Week 2, ~3 hours)

### Pre-Implementation
- [ ] Read `APPOINTMENT_DATA_COLLECTION_IMPLEMENTATION_GUIDE.md`
- [ ] Review AppointmentDataCollector pseudocode
- [ ] Plan DTOs to add
- [ ] Identify files to modify

### Add DTOs
- [ ] Edit: `src\vectorapp.Application.Shared\Configuration\Dtos\WebChatAgentLogicDto.cs`
- [ ] Add: `FieldDefinitionDto` class (6 properties)
- [ ] Add: `EnhancedAppointmentActionConfigDto` class (7 properties)
- [ ] Verify compilation
- [ ] Commit: "Add DTO for appointment field collection"

### Create Service
- [ ] Create: `src\vectorapp.Application\Configuration\Agents\AppointmentDataCollector.cs`
- [ ] Implement: `IAppointmentDataCollector` interface
- [ ] Add validation methods:
  - [ ] ValidateEmail()
  - [ ] ValidatePhone()
  - [ ] ValidateDate()
  - [ ] ValidateSelect()
  - [ ] ValidateString()
- [ ] Verify compilation
- [ ] Commit: "Add AppointmentDataCollector service"

### Update Executor
- [ ] Edit: `src\vectorapp.Application\Configuration\Agents\WebChatAgentExecutorV2.cs`
- [ ] Add: `IAppointmentDataCollector` dependency
- [ ] Update: Constructor to inject service
- [ ] Update: `ProcessAppointmentActionAsync()` method
  - [ ] Deserialize requiredFields
  - [ ] Implement field collection logic
  - [ ] Add validation
  - [ ] Store in ChatSession
- [ ] Verify compilation
- [ ] Run build
- [ ] Commit: "Implement appointment field collection"

### Update JSON Config
- [ ] Add field definitions to appointment action config
- [ ] Include all 5 fields: name, email, phone, date, time
- [ ] Test with new JSON
- [ ] Commit: "Update JSON config with field definitions"

### Testing
- [ ] Build solution
- [ ] Test: User says "schedule appointment"
  - [ ] System asks for name
  - [ ] User provides name
  - [ ] System validates and asks for email
  - [ ] Continue through all fields
  - [ ] Confirmation message shows

- [ ] Test validation:
  - [ ] Invalid email ? Error message ? Retry
  - [ ] Invalid phone ? Error message ? Retry
  - [ ] Past date ? Error message ? Retry

- [ ] Test storage:
  - [ ] All fields stored in ChatSession.CollectedFields
  - [ ] Can retrieve in next conversation turn

### Deployment
- [ ] Deploy to test environment
- [ ] Verify in staging
- [ ] Get approval
- [ ] Deploy to production

---

## ?? Path-by-Path Checklist

### Path: Appointment Scheduling
- [ ] Condition triggers on: "schedule", "appointment", "book", "reserve"
- [ ] Action type: "appointment"
- [ ] Field collection implemented: name, email, phone, date, time
- [ ] Validation works for each field type
- [ ] Confirmation message generated
- [ ] Data stored in ChatSession

### Path: Product Inquiry
- [ ] Condition triggers on: "product", "window", "door", "price", "cost"
- [ ] Action type: "rag"
- [ ] Search query includes user input
- [ ] Knowledge base has product chunks
- [ ] Response includes source references
- [ ] Follow-up questions shown

### Path: Service Information
- [ ] Condition triggers on: "service", "maintenance", "repair", "help", "support"
- [ ] Action type: "rag"
- [ ] Search query includes user input
- [ ] Knowledge base has service chunks
- [ ] Troubleshooting steps provided
- [ ] Escalation option available

### Fallback Path
- [ ] Defined as "defaultPath"
- [ ] No conditions (always matches)
- [ ] RAG with user input
- [ ] Helpful message if knowledge not found
- [ ] Redirect to main paths if nothing matches

---

## ?? Testing Checklist

### Unit Tests (AppointmentDataCollector)
- [ ] ValidateEmail() 
  - [ ] Valid: "john@example.com" ?
  - [ ] Invalid: "john@example" ?
  - [ ] Invalid: "john@.com" ?

- [ ] ValidatePhone()
  - [ ] Valid: "(555) 123-4567" ?
  - [ ] Valid: "+1-555-123-4567" ?
  - [ ] Invalid: "555" ?

- [ ] ValidateDate()
  - [ ] Valid: Future date ?
  - [ ] Invalid: Past date ?
  - [ ] Invalid: "not a date" ?

- [ ] ValidateSelect()
  - [ ] Valid: "Morning" ?
  - [ ] Invalid: "Midnight" ?

### Integration Tests (End-to-End)
- [ ] JSON parses correctly
- [ ] Path conditions match
- [ ] Actions execute in order
- [ ] Fields collect progressively
- [ ] Validation feedback works
- [ ] Session storage works
- [ ] Confirmation message displays

### User Acceptance Tests
- [ ] User can schedule appointment
- [ ] User gets confirmation
- [ ] User can ask product questions
- [ ] User can ask service questions
- [ ] System handles gibberish gracefully
- [ ] All paths work as documented

---

## ?? Metrics to Track

### Path Routing
- [ ] % of conversations triggering appointment path
- [ ] % of conversations triggering product inquiry path
- [ ] % of conversations using fallback path
- [ ] Average condition evaluation time

### Appointment Flow (After Implementation)
- [ ] % appointments completed vs. abandoned
- [ ] Average fields collected
- [ ] Most common validation failure point
- [ ] Time from start to completion

### RAG Performance
- [ ] Knowledge chunks returned per query
- [ ] Average relevance score
- [ ] Claude response latency
- [ ] User satisfaction with answers

---

## ?? Common Issues & Fixes

### Issue: Path doesn't match even with right keywords
**Fix**:
- [ ] Check condition uses "in" or "contains"
- [ ] Verify keywords are in lowercase array
- [ ] Check target is "userInputLower" not "userInput"
- [ ] Ensure value is valid JSON string

### Issue: RAG returns empty results
**Fix**:
- [ ] Verify knowledge chunks exist
- [ ] Check similarity threshold isn't too high
- [ ] Try query with fewer specific terms
- [ ] Check dataset is assigned to chat

### Issue: Appointment field validation fails
**Fix**:
- [ ] Verify regex pattern is valid
- [ ] Check dataType matches validation rules
- [ ] Ensure error message is user-friendly
- [ ] Test with sample data

### Issue: JSON doesn't validate
**Fix**:
- [ ] Use jsonlint.com to find errors
- [ ] Check all strings in config are escaped
- [ ] Verify property names are correct
- [ ] Ensure no trailing commas

---

## ?? Pre-Launch Review

### Code Quality
- [ ] No TODO comments
- [ ] All methods documented
- [ ] Error handling in place
- [ ] Logging added
- [ ] No hard-coded values

### Testing
- [ ] Unit tests pass
- [ ] Integration tests pass
- [ ] Manual testing done
- [ ] Edge cases handled
- [ ] Performance acceptable

### Documentation
- [ ] README updated
- [ ] API docs updated
- [ ] User guide updated
- [ ] Admin guide updated

### Deployment
- [ ] Database migrations run
- [ ] Configuration updated
- [ ] Dependencies installed
- [ ] Build successful
- [ ] Tests pass in CI/CD

---

## ?? Post-Launch Monitoring

- [ ] Monitor error logs
- [ ] Check conversation metrics
- [ ] Gather user feedback
- [ ] Monitor performance
- [ ] Plan Phase 2 work

---

## ?? Reference Links

- JSON Validator: https://jsonlint.com/
- Regex Tester: https://regex101.com/
- Field Validation: `APPOINTMENT_DATA_COLLECTION_IMPLEMENTATION_GUIDE.md`
- Execution Flow: `AGENT_LOGIC_EXECUTION_FLOW.md`
- Full Analysis: `YOUR_JSON_DETAILED_ANALYSIS.md`

---

## ? Final Sign-Off

- [ ] All checklist items completed
- [ ] Code reviewed and approved
- [ ] Testing completed
- [ ] Documentation updated
- [ ] Ready for production deployment

**Completion Date**: _____________
**Approved By**: _____________
**Notes**: _____________________________________________

---

**Good luck with your implementation!** ??
