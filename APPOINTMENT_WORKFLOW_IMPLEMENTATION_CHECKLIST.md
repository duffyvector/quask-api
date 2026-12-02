# Appointment Workflow - Implementation Checklist

## Pre-Implementation Review

- [ ] Read [APPOINTMENT_WORKFLOW_SETUP_SUMMARY.md](APPOINTMENT_WORKFLOW_SETUP_SUMMARY.md) (5 minutes)
- [ ] Review [APPOINTMENT_WORKFLOW_VISUAL_EXAMPLES.md](APPOINTMENT_WORKFLOW_VISUAL_EXAMPLES.md) (10 minutes)
- [ ] Have access to:
  - [ ] `AppointmentWorkflowHandler.cs` (created)
  - [ ] `appointment-workflow-config-example.json` (created)
  - [ ] `WebChatAgentExecutor.cs` (existing)
  - [ ] Database with Counties, PostalCodes, Stores tables populated

---

## Phase 1: Code Integration (30 minutes)

### 1.1 Register Handler in DI Container
- [ ] Open `AppModule.cs` or `Program.cs` (dependency injection setup)
- [ ] Add:
  ```csharp
  IocManager.Register<IAppointmentWorkflowHandler, AppointmentWorkflowHandler>(DependencyLifeStyle.Transient);
  ```
- [ ] Verify no compilation errors

### 1.2 Inject Handler into WebChatAgentExecutor
- [ ] Open `src/vectorapp.Application/Configuration/Agents/WebChatAgentExecutor.cs`
- [ ] Add constructor parameter:
  ```csharp
  IAppointmentWorkflowHandler appointmentWorkflowHandler
  ```
- [ ] Assign to field:
  ```csharp
  _appointmentWorkflowHandler = appointmentWorkflowHandler;
  ```
- [ ] Verify no compilation errors
- [ ] Run: `dotnet build` ? Build should succeed

### 1.3 Handle Workflow Actions (Optional - for full integration)
- [ ] In `WebChatAgentExecutor.ExecuteAsync()`, add handler for workflow actions
- [ ] Check action type for "appointment_workflow_start"
- [ ] Call `_appointmentWorkflowHandler.StartAppointmentCollectionAsync()`

---

## Phase 2: Configuration Setup (15 minutes)

### 2.1 Prepare Configuration JSON
- [ ] Copy content from `appointment-workflow-config-example.json`
- [ ] Review keywords - do they match your business terminology?
- [ ] Add/remove keywords as needed
- [ ] Save to your preferred location

### 2.2 Configure CRM Endpoint
- [ ] Open `appsettings.json`
- [ ] Add section:
  ```json
  {
    "Appointment": {
      "CrmWebLeadEndpoint": "https://your-crm.com/api/webleads",
      "CrmApiKey": "your-api-key-here",
      "CrmTimeout": 30,
      "RequirePhoneOrEmail": true,
      "AutoSelectSingleCounty": true
    }
  }
  ```
- [ ] Replace with your actual CRM endpoint URL
- [ ] Update timeout if needed (default: 30 seconds)

### 2.3 Verify Database Setup
- [ ] Check that `PostalCodes` table has data:
  ```sql
  SELECT * FROM PostalCodes
  ```
- [ ] Check that `Counties` table has data:
  ```sql
  SELECT * FROM Counties
  ```
- [ ] Verify relationship:
  ```sql
  SELECT pc.Code, c.Name FROM PostalCodes pc
  JOIN Counties c ON c.PostalCodeId = pc.Id
  ```

---

## Phase 3: Dataset Creation (20 minutes)

### 3.1 Create Dataset in Database
- [ ] Via API or UI, create new Dataset:
  - [ ] Name: "Appointment Scheduler"
  - [ ] Type: "WebChat"
  - [ ] Description: "Multi-step appointment collection workflow"

### 3.2 Load Configuration
- [ ] Paste the appointment workflow JSON into `AgentLogic` field:
  - [ ] Ensure full JSON is included
  - [ ] Validate JSON syntax (use online JSON validator if needed)
  - [ ] Check all quotation marks are correct

### 3.3 Add Sample Prompts (Optional)
- [ ] Add system prompt:
  ```
  You are a helpful appointment scheduler assistant. 
  Guide customers through scheduling appointments with friendly, 
  professional communication.
  ```
- [ ] Add description

### 3.4 Save Dataset
- [ ] Save dataset to database
- [ ] Note the Dataset ID for testing

---

## Phase 4: Testing - Local Testing (45 minutes)

### 4.1 Basic Workflow Test
**Scenario**: Standard single county

```
Test Input: "I'd like to schedule an appointment"
Expected: Workflow starts, asks for phone/email
Result: ? / ?

Test Input: "555-0123, john@example.com"
Expected: Shows postal codes
Result: ? / ?

Test Input: "90210"
Expected: Shows date/time prompt (if only 1 county in 90210)
Result: ? / ?

Test Input: "Next Tuesday 10am"
Expected: Confirmation message with ID
Result: ? / ?
```

### 4.2 Multiple County Test
**Scenario**: Postal code with multiple counties

```
Test Input: "I want to book a visit"
Expected: Workflow starts
Result: ? / ?

Test Input: "555-0456"
Expected: Shows postal codes
Result: ? / ?

Test Input: "91234" (assuming multiple counties)
Expected: Shows county selection
Result: ? / ?

Test Input: "Los Angeles"
Expected: Shows date/time prompt
Result: ? / ?

Test Input: "Friday afternoon"
Expected: Confirmation
Result: ? / ?
```

### 4.3 Urgent Appointment Test
**Scenario**: Urgent request handling

```
Test Input: "I need an urgent appointment!"
Expected: Workflow starts with urgent message
Result: ? / ?

Test Input: "555-0789"
Expected: Shows postal codes
Result: ? / ?

[Continue through workflow...]

Verify: State includes urgent flag
Result: ? / ?
```

### 4.4 Error Handling Test
**Scenario**: Invalid inputs

```
Test Input: "schedule appointment"
? User Input: "" (empty)
Expected: Error message
Result: ? / ?

Test Input: "schedule appointment"
? User Input: "99999" (invalid postal code)
Expected: Error with available options
Result: ? / ?

Test Input: "schedule appointment"
? Workflow State: null
Expected: Initialize and start
Result: ? / ?
```

### 4.5 CRM Integration Test
**Scenario**: Verify CRM submission

```
Prerequisites:
  - [ ] CRM endpoint is accessible
  - [ ] API key is valid
  - [ ] Test endpoint accepts POST requests

Test Steps:
  - [ ] Complete full workflow
  - [ ] Check CRM endpoint receives payload
  - [ ] Verify all fields present in payload
  - [ ] Confirm response includes confirmationId
  - [ ] Verify confirmationId returned to user
```

### 4.6 State Persistence Test
**Scenario**: Verify state carries between steps

```
At Step 1 (Contact Info):
  - [ ] State has phoneNumber
  - [ ] State has emailAddress

At Step 2 (Postal Code):
  - [ ] Phone and email persisted
  - [ ] Add postalCode

At Step 3 (County):
  - [ ] All previous fields persisted
  - [ ] Add countyId, countyName

At Step 4 (CRM):
  - [ ] All fields present
  - [ ] CRM payload includes all data
```

---

## Phase 5: Integration Testing (30 minutes)

### 5.1 Database Queries Test
- [ ] Test GetPostalCodesAsync():
  ```sql
  SELECT DISTINCT PostalCode FROM Counties WHERE IsActive = 1
  ```
  Expected: Returns list of postal codes ?

- [ ] Test GetCountiesForPostalCodeAsync():
  ```sql
  SELECT * FROM Counties WHERE PostalCode = '90210' AND IsActive = 1
  ```
  Expected: Returns counties for postal code ?

- [ ] Test GetStoresForCountyAsync():
  ```sql
  SELECT * FROM Stores WHERE CountyId = 1 AND IsActive = 1
  ```
  Expected: Returns stores for county ?

### 5.2 API Endpoint Testing
- [ ] POST `/api/chat/message`:
  ```json
  {
    "message": "schedule appointment",
    "datasetId": "{DATASET_ID}"
  }
  ```
  Expected: Returns workflow start message ?

- [ ] Verify response includes:
  - [ ] `success: true`
  - [ ] `messageText` (with contact info prompt)
  - [ ] `nextStep`: "collect_contact_info"

### 5.3 Configuration Validation
- [ ] Load configuration from Dataset
- [ ] Verify JSON is valid
- [ ] Check all paths are present
- [ ] Verify conditions are correct
- [ ] Check actions are valid

---

## Phase 6: Deployment (15 minutes)

### 6.1 Pre-Deployment Checks
- [ ] All unit tests pass
- [ ] All integration tests pass
- [ ] No compiler warnings
- [ ] Configuration reviewed
- [ ] CRM endpoint tested
- [ ] Database data verified
- [ ] Disaster recovery plan in place

### 6.2 Staging Deployment
- [ ] Deploy to staging environment
- [ ] Run smoke tests:
  - [ ] Basic appointment flow
  - [ ] CRM submission
  - [ ] Error scenarios
- [ ] Monitor for errors
- [ ] Review logs

### 6.3 Production Deployment
- [ ] Schedule maintenance window (optional)
- [ ] Backup database
- [ ] Deploy code
- [ ] Deploy configuration
- [ ] Verify deployment:
  - [ ] Endpoint responds
  - [ ] Workflow starts
  - [ ] CRM receives submissions
- [ ] Monitor logs
- [ ] Have rollback plan ready

### 6.4 Post-Deployment
- [ ] Announce feature to users
- [ ] Monitor error logs
- [ ] Track CRM confirmations
- [ ] Gather initial feedback
- [ ] Plan improvements

---

## Phase 7: Monitoring & Optimization (Ongoing)

### 7.1 Metrics to Track
- [ ] Workflow start count
- [ ] Completion rate
- [ ] Abandonment points
- [ ] Average time per step
- [ ] CRM submission success rate
- [ ] Error rates

### 7.2 Log Monitoring
- [ ] Check daily for errors:
  ```
  - "Error processing postal code"
  - "CRM submission failed"
  - "Invalid workflow state"
  ```
- [ ] Set up alerts for critical errors
- [ ] Review slow queries

### 7.3 Feedback Collection
- [ ] User feedback on workflow
- [ ] Support ticket analysis
- [ ] CRM confirmation rates
- [ ] Plan improvements based on data

### 7.4 Optimization Tasks
- [ ] [ ] Add more keywords based on user feedback
- [ ] [ ] Optimize response messages based on usage
- [ ] [ ] Add additional workflow paths if needed
- [ ] [ ] Improve error messages based on issues encountered

---

## Troubleshooting Checklist

### Issue: Workflow not starting
- [ ] Check keywords in JSON match user input
- [ ] Verify dataset AgentLogic contains valid JSON
- [ ] Check WebChatAgentExecutor integration
- [ ] Verify handler is registered in DI

### Issue: Postal codes not showing
- [ ] Verify PostalCodes table has data
- [ ] Check GetPostalCodesAsync() query
- [ ] Verify Counties table populated
- [ ] Check IsActive flag on records

### Issue: Counties not returning for postal code
- [ ] Verify foreign key relationships
- [ ] Check postal code spelling matches exactly
- [ ] Verify counties are marked IsActive = true
- [ ] Check query in GetCountiesForPostalCodeAsync()

### Issue: CRM submission failing
- [ ] Verify CRM endpoint URL is correct
- [ ] Check API key in appsettings
- [ ] Verify network connectivity to CRM
- [ ] Check CRM API accepts POST requests
- [ ] Verify payload format matches CRM API

### Issue: State not persisting between steps
- [ ] Check state is returned in API response
- [ ] Verify frontend sends state with next message
- [ ] Check state deserialization
- [ ] Verify WorkflowState field populated

### Issue: Single county not auto-skipping
- [ ] Check AutoSelectSingleCounty setting
- [ ] Verify only 1 county returns for postal code
- [ ] Check county query returns exact count
- [ ] Review ProcessPostalCodeSelectionAsync logic

---

## Sign-Off Checklist

- [ ] **Developer**: Code review complete
- [ ] **Tester**: All test scenarios passed
- [ ] **DBA**: Database queries optimized
- [ ] **DevOps**: Deployment ready
- [ ] **Product Manager**: Feature meets requirements
- [ ] **Customer Success**: Ready for user communication

---

## Final Verification

Before marking as complete:

```
? Code compiles without errors
? All configuration loaded
? Database queries work
? API endpoints respond
? Workflow starts on keywords
? Multi-step collection works
? Single county auto-skips
? Multiple counties prompt selection
? CRM submission succeeds
? Confirmation ID returned
? Error handling works
? State persists correctly
? Logging shows expected messages
? Documentation is complete
? Team trained on system
```

---

## Success Criteria

The implementation is successful when:

1. ? Customer says "schedule appointment"
2. ? System prompts for phone/email
3. ? Customer provides phone number
4. ? System shows postal codes
5. ? Customer selects postal code
6. ? System auto-selects county (if 1) or prompts (if multiple)
7. ? System prompts for date/time
8. ? Customer provides date/time preference
9. ? System submits to CRM
10. ? System returns confirmation ID
11. ? CRM receives complete lead information
12. ? User sees confirmation message

**Status**: ? Ready to implement

---

## Quick Reference

| Task | Time | Difficulty | Priority |
|------|------|-----------|----------|
| Setup DI | 5 min | Easy | ?? Critical |
| Configure CRM | 10 min | Easy | ?? Critical |
| Load JSON Config | 5 min | Easy | ?? Critical |
| Test Basic Flow | 15 min | Medium | ?? High |
| Test All Scenarios | 45 min | Medium | ?? High |
| Deploy to Production | 15 min | Medium | ?? High |

---

## Additional Resources

- **Error Reference**: [APPOINTMENT_WORKFLOW_SETUP_SUMMARY.md](APPOINTMENT_WORKFLOW_SETUP_SUMMARY.md) - Common Issues
- **Visual Guide**: [APPOINTMENT_WORKFLOW_VISUAL_EXAMPLES.md](APPOINTMENT_WORKFLOW_VISUAL_EXAMPLES.md)
- **Config Reference**: [appointment-workflow-config-example.json](appointment-workflow-config-example.json)
- **Implementation Guide**: [APPOINTMENT_WORKFLOW_COMPLETE_IMPLEMENTATION.md](APPOINTMENT_WORKFLOW_COMPLETE_IMPLEMENTATION.md)

---

**Estimated Total Time**: 3-4 hours (including testing)
**Complexity**: Medium
**Risk Level**: Low (isolated feature)

**Ready to start?** Begin with Phase 1! ?

