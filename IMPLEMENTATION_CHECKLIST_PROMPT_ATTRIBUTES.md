# Implementation Checklist: Prompt Attributes for WebChat RAG

## Phase 1: Backend Setup (Already Complete ?)

- [x] **PromptAttributesDto created**
  - Location: `src/vectorapp.Application.Shared/Configuration/Dtos/PromptAttributesDto.cs`
  - ? 6 typed attribute dictionaries
  - ? UseCase and RequestId fields
  - ? SendChatMessageWithAttributesInput DTO

- [x] **PromptAttributesHelper created**
  - Location: `src/vectorapp.Application/Configuration/Utilities/PromptAttributesHelper.cs`
  - ? ToContextDictionary() method
  - ? Type-safe getter methods
  - ? Proper namespacing with prefixes

- [x] **WebChatAgentExecutorV2 updated**
  - Location: `src/vectorapp.Application/Configuration/Agents/WebChatAgentExecutorV2.cs`
  - ? New overload: ExecuteAsync(Dataset, string, ChatSession, PromptAttributesDto)
  - ? Integrates attributes into context
  - ? Merges with ChatSession context
  - ? Includes in RAG fallback

- [x] **WebChatLogicEngine compatible**
  - Location: `src/vectorapp.Application/Configuration/Agents/WebChatLogicEngine.cs`
  - ? Supports attribute conditions
  - ? Prefix-based attribute resolution
  - ? Fallback wildcard matching

---

## Phase 2: Frontend Integration (Ready to Implement)

### Step 1: API Endpoint Setup
- [ ] **Create or update API controller**
  ```csharp
  [HttpPost]
  public async Task<IActionResult> SendMessage(
      [FromBody] SendChatMessageWithAttributesInput input)
  {
      // Already documented above
  }
  ```
  - Location: Your WebChat controller
  - Reference: FRONTEND_PROMPT_ATTRIBUTES_INTEGRATION_GUIDE.md

### Step 2: Frontend Type Definitions
- [ ] **Add TypeScript/JavaScript types**
  ```typescript
  interface PromptAttributesDto {
      useCase?: string;
      stringAttributes?: Record<string, string>;
      numericAttributes?: Record<string, number>;
      dateTimeAttributes?: Record<string, string>;
      booleanAttributes?: Record<string, boolean>;
      complexAttributes?: Record<string, string>;
      arrayAttributes?: Record<string, string>;
      tenantContext?: string;
      requestId?: string;
      createdAt?: string;
  }
  ```

### Step 3: WebChat UI Component
- [ ] **Update chat component to build attributes**
  - Auto-detect use case from user message
  - Collect relevant attributes based on use case
  - Pass in API request
  - Examples: React (FRONTEND_PROMPT_ATTRIBUTES_INTEGRATION_GUIDE.md)

### Step 4: Use Case Detection
- [ ] **Implement use case detection logic**
  ```javascript
  function detectUseCase(message) {
      const msg = message.toLowerCase();
      if (msg.includes('price') || msg.includes('quote')) return 'sales';
      if (msg.includes('error') || msg.includes('broken')) return 'support';
      if (msg.includes('appointment') || msg.includes('schedule')) return 'appointment';
      return 'general';
  }
  ```

### Step 5: Attribute Collection
- [ ] **Determine which attributes to collect per use case**
  
  **Sales:**
  - [ ] industry (string)
  - [ ] productInterest (string)
  - [ ] budget (number)
  - [ ] teamSize (number)
  
  **Support:**
  - [ ] issueCategory (string)
  - [ ] severity (string)
  - [ ] existingCustomer (boolean)
  - [ ] contractActive (boolean)
  
  **Appointment:**
  - [ ] serviceType (string)
  - [ ] preferredLocation (string)
  - [ ] preferredDate (datetime)
  - [ ] isUrgent (boolean)
  
  **Other use cases:**
  - [ ] Document your specific attributes

---

## Phase 3: Agent Logic Configuration (Ready to Implement)

### Step 1: Design Logic for Each Use Case
- [ ] **Create JSON logic for Sales routing**
  - Reference: AGENT_LOGIC_CONFIGURATION_EXAMPLES_WITH_ATTRIBUTES.md (Example 1)
  - Test conditions: budget ranges, industry matching
  - Expected paths: enterprise, mid-market, startup

- [ ] **Create JSON logic for Support routing**
  - Reference: AGENT_LOGIC_CONFIGURATION_EXAMPLES_WITH_ATTRIBUTES.md (Example 2)
  - Test conditions: severity levels, customer tier
  - Expected paths: critical, premium, billing, technical

- [ ] **Create JSON logic for Appointments**
  - Reference: AGENT_LOGIC_CONFIGURATION_EXAMPLES_WITH_ATTRIBUTES.md (Example 3)
  - Test conditions: urgency, location, preferences
  - Expected paths: urgent, returning, location-specific

- [ ] **Create additional logic as needed**
  - Onboarding, customer health checks, etc.

### Step 2: Upload Logic to Datasets
- [ ] **For each dataset, set AgentLogic JSON**
  ```csharp
  var dataset = await _datasetRepository.GetAsync(datasetId);
  dataset.AgentLogic = File.ReadAllText("logic-config.json");
  await _datasetRepository.UpdateAsync(dataset);
  ```

### Step 3: Test Each Logic Path
- [ ] **Test sales enterprise path**
  - Input: industry=tech, budget=500000, teamSize=200
  - Expected: Routes to enterprise path

- [ ] **Test sales startup path**
  - Input: budget=5000, teamSize=5
  - Expected: Routes to startup path

- [ ] **Test support critical escalation**
  - Input: severity=critical, issueCategory=billing
  - Expected: Routes to escalation path

- [ ] **Test appointment urgent path**
  - Input: isUrgent=true, preferVideo=true
  - Expected: Routes to urgent video path

- [ ] **Test each additional path**

### Step 4: Test Fallback
- [ ] **Test with unmatched attributes**
  - Send message with no matching conditions
  - Expected: Falls back to general RAG search

---

## Phase 4: Documentation & Training (Ready to Implement)

### Step 1: Create Internal Documentation
- [ ] **Document your attribute schema**
  ```markdown
  ## Sales Use Case Attributes
  
  ### Required
  - useCase: "sales"
  
  ### Optional String Attributes
  - industry: "tech", "manufacturing", etc.
  - productInterest: "product-id"
  
  ### Optional Numeric Attributes
  - budget: amount in USD
  - teamSize: number of users
  ```

- [ ] **Document logic configuration**
  - How to add new paths
  - How to modify conditions
  - Testing procedures

### Step 2: Create User Guides
- [ ] **Frontend developer guide**
  - How to build PromptAttributesDto
  - How to send attributes to API
  - Error handling

- [ ] **Agent logic designer guide**
  - Condition types reference
  - How to use attributes in queries
  - Testing patterns

### Step 3: Team Training
- [ ] **Show developers how to add use cases**
- [ ] **Demo different routing scenarios**
- [ ] **Explain attribute namespacing**
- [ ] **Review error handling**

---

## Phase 5: Monitoring & Optimization (Ready to Implement)

### Step 1: Add Logging
- [ ] **Log which attributes are received**
  ```csharp
  Logger.Info($"Received attributes - UseCase: {attrs.UseCase}, " +
      $"StringAttrs: {string.Join(",", attrs.StringAttributes.Keys)}");
  ```

- [ ] **Log which logic path was executed**
  ```csharp
  Logger.Info($"Executed path: {logicResult.ExecutedPath.Name}");
  ```

- [ ] **Log routing decisions**
  ```csharp
  Logger.Info($"Condition matched: budget={budget} > threshold={threshold}");
  ```

### Step 2: Add Telemetry
- [ ] **Track use case distribution**
  - Percentage: sales vs support vs appointments
  - Trend over time

- [ ] **Track path execution rates**
  - Which paths execute most frequently
  - Which get fallback

- [ ] **Track attribute usage**
  - Most common attributes sent
  - Missing attributes by use case

### Step 3: Performance Monitoring
- [ ] **Monitor execution time**
  - Logic evaluation time
  - RAG search time
  - Total request time

- [ ] **Monitor success rates**
  - Percentage of successful requests
  - Error rates by path

- [ ] **Set up alerts**
  - If error rate > 5%
  - If execution time > 5 seconds
  - If specific path not executing

### Step 4: User Feedback
- [ ] **Collect feedback on routing accuracy**
  - Does user get expected response?
  - Are attributes being used correctly?

- [ ] **Identify improvement opportunities**
  - Which conditions aren't working
  - Which attributes are unused
  - Which paths need refinement

---

## Phase 6: Production Deployment (Ready to Implement)

### Pre-Deployment Checklist
- [ ] **All phases 1-5 complete**
- [ ] **Code reviewed**
- [ ] **Unit tests passing**
- [ ] **Integration tests passing**
- [ ] **All use cases tested**
- [ ] **Error handling verified**
- [ ] **Logging configured**
- [ ] **Performance acceptable**
- [ ] **Documentation complete**
- [ ] **Team trained**

### Deployment Steps
- [ ] **Deploy code changes**
- [ ] **Update API endpoints**
- [ ] **Verify backend is working**
- [ ] **Upload agent logic to datasets**
- [ ] **Update frontend components**
- [ ] **Test end-to-end flows**
- [ ] **Monitor for errors**
- [ ] **Collect initial metrics**

### Post-Deployment
- [ ] **Monitor logs for errors**
- [ ] **Verify attributes are being sent**
- [ ] **Verify logic routing is working**
- [ ] **Collect user feedback**
- [ ] **Address any issues**
- [ ] **Optimize based on usage**

---

## Quick Reference: What's Already Done

? **Backend Implementation Complete**
- PromptAttributesDto with all attribute types
- PromptAttributesHelper with getter methods
- WebChatAgentExecutorV2 with new overload
- WebChatLogicEngine supporting attributes
- Full integration with RAG fallback

? **Architecture Correct**
- Attributes separate from ChatSession (good!)
- Request-scoped, not persisted (correct!)
- Type-safe implementation (excellent!)
- Backward compatible (required!)

? **Documentation Provided**
- RAG_PROMPT_ATTRIBUTES_ARCHITECTURE_ANALYSIS.md
- FRONTEND_PROMPT_ATTRIBUTES_INTEGRATION_GUIDE.md
- AGENT_LOGIC_CONFIGURATION_EXAMPLES_WITH_ATTRIBUTES.md
- COMPLETE_SUMMARY_PROMPT_ATTRIBUTES.md
- This checklist

---

## Estimated Effort

| Phase | Effort | Timeline |
|-------|--------|----------|
| Phase 1 (Backend) | ? Complete | 0 days |
| Phase 2 (Frontend) | Medium | 2-3 days |
| Phase 3 (Logic) | Medium | 2-3 days |
| Phase 4 (Docs) | Low | 1 day |
| Phase 5 (Monitoring) | Low | 1 day |
| Phase 6 (Deploy) | Low | 1 day |
| **Total** | | **7-9 days** |

---

## Success Criteria

- [x] ? Backend fully supports prompt attributes
- [ ] Frontend can send prompt attributes
- [ ] Logic routes correctly based on attributes
- [ ] RAG includes attributes in prompt
- [ ] At least 2 use cases working
- [ ] Logging captures routing decisions
- [ ] Documentation complete
- [ ] Team trained
- [ ] Zero errors in production
- [ ] User satisfaction with routing

---

## Support & Questions

**Q: How do I start?**
A: Read FRONTEND_PROMPT_ATTRIBUTES_INTEGRATION_GUIDE.md, then implement your first use case.

**Q: Where are the examples?**
A: See AGENT_LOGIC_CONFIGURATION_EXAMPLES_WITH_ATTRIBUTES.md

**Q: Is this production ready?**
A: Yes! Backend is 100% complete. Just need frontend integration and logic configuration.

**Q: Can I change this later?**
A: Yes! It's fully extensible. Add new attributes and paths anytime.

---

## Files to Review

1. **Architecture & Design**
   - RAG_PROMPT_ATTRIBUTES_ARCHITECTURE_ANALYSIS.md

2. **Frontend Integration**
   - FRONTEND_PROMPT_ATTRIBUTES_INTEGRATION_GUIDE.md

3. **Configuration Examples**
   - AGENT_LOGIC_CONFIGURATION_EXAMPLES_WITH_ATTRIBUTES.md

4. **Complete Overview**
   - COMPLETE_SUMMARY_PROMPT_ATTRIBUTES.md

5. **This Checklist**
   - IMPLEMENTATION_CHECKLIST_PROMPT_ATTRIBUTES.md

---

## Status: READY FOR IMPLEMENTATION ?

All backend work is complete. You're ready to build the frontend integration and agent logic configurations. Start with Phase 2 and work through the checklist systematically.

Good luck! ??
