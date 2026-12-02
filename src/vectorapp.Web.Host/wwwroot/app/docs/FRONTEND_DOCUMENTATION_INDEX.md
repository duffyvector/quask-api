# Frontend Documentation Index

## Quick Navigation

### ?? Getting Started (Start Here)
- **[Frontend Quick Start for Cursor](FRONTEND_QUICK_START_FOR_CURSOR.md)** ? Copy-paste ready code
  - Validation Service (TypeScript)
  - Data Collection Service (C#)
  - Razor Page Handler
  - HTML/Razor markup
  - Ready to integrate into Cursor

### ?? Comprehensive Guides
- **[Frontend Data Collection Guide](FRONTEND_DATA_COLLECTION_GUIDE.md)** - Full implementation details
  - Flow diagrams
  - Response structures
  - All code examples with explanations
  - Razor Pages vs Angular examples
  - Testing checklist
  - Troubleshooting guide

- **[Frontend Architecture Diagram](FRONTEND_ARCHITECTURE_DIAGRAM.md)** - System design
  - Complete flow diagrams (ASCII art)
  - Data structure flow
  - Component responsibility matrix
  - Decision points
  - Error handling strategy
  - Security considerations

### ?? Backend Configuration
- **[Backend: Multi-Path Agent Configuration Guide](MULTI_PATH_AGENT_CONFIGURATION_GUIDE.md)** - JSON config reference
- **[Backend: Quick Reference](QUICK_REFERENCE_MULTIPATH.md)** - Cheat sheet

## How to Use With Cursor

### Step 1: Copy the Quick Start
```
1. Open FRONTEND_QUICK_START_FOR_CURSOR.md
2. Copy entire contents
3. Paste into Cursor as context
4. Cursor now understands your architecture
```

### Step 2: Generate Components
Ask Cursor to generate specific components:

**Example 1:**
```
"Generate a React component for the DataCollectionForm that:
- Takes the collectionState as input
- Renders the current field with appropriate input type
- Validates on submit
- Shows progress indicator
- Has error messages
Based on the architecture described in the FRONTEND_QUICK_START_FOR_CURSOR guide."
```

**Example 2:**
```
"Create a service in TypeScript that implements the FieldValidator class
described in FRONTEND_QUICK_START_FOR_CURSOR. Include all validation types:
required, minLength, maxLength, pattern, allowedValues."
```

**Example 3:**
```
"Generate the Razor Page handler methods for data collection based on the
DataCollectionService pattern in FRONTEND_QUICK_START_FOR_CURSOR. Include
error handling and logging."
```

### Step 3: Customize for Your UI Framework
Tell Cursor your framework:
```
"I'm using Bootstrap 5 and Alpine.js. Convert the data collection form
example to use Alpine.js for client-side state management while keeping
Razor Pages for server-side processing."
```

## Document Contents at a Glance

### FRONTEND_QUICK_START_FOR_CURSOR.md
```
? Validation Service (complete, ready to use)
? DataCollectionService (C#, complete)
? Razor Page Handler (complete)
? HTML/Razor Markup (complete)
? CSS Styles (complete)
? Integration instructions
? DI configuration example
~500 lines of production-ready code
```

### FRONTEND_DATA_COLLECTION_GUIDE.md
```
? Overview with flow diagram
? Response structure examples
? Frontend implementation (5 detailed sections)
? Razor Pages specific examples
? ViewModel definitions
? Page Model OnPost handlers
? Page markup (.cshtml)
? Client-side validation
? Testing checklist
? Troubleshooting
~600 lines of documentation + code
```

### FRONTEND_ARCHITECTURE_DIAGRAM.md
```
? Complete system flow (ASCII diagram)
? Data structure flow
? Component responsibility matrix
? Key decision points
? Error handling strategy
? Security considerations
~400 lines of architecture documentation
```

## Implementation Timeline

### Phase 1: Setup (30 minutes)
- [ ] Add DTOs to your project
- [ ] Add DataCollectionService to DI
- [ ] Add methods to page handler

### Phase 2: UI (45 minutes)
- [ ] Update Razor markup
- [ ] Add styles
- [ ] Test form rendering

### Phase 3: Logic (1 hour)
- [ ] Implement page handler logic
- [ ] Connect to existing chat service
- [ ] Test flow end-to-end

### Phase 4: Polish (30 minutes)
- [ ] Add error messages
- [ ] Test all field types
- [ ] Optimize UX

## Common Implementation Questions

**Q: Do I need to use Razor Pages?**
A: No. The architecture works with any frontend framework (React, Angular, Vue, etc.). 
Only the UI rendering differs. The backend is framework-agnostic.

**Q: Can I use this with existing chat components?**
A: Yes. The data collection mode is a state in your existing chat. Just check 
`embeddedData[0].collectionMode` to determine which UI to show.

**Q: How do I persist collected data between page refreshes?**
A: Use the DataCollectionState object stored in your page model, or cache in 
TempData/Session for multi-step scenarios.

**Q: What about mobile responsiveness?**
A: The provided CSS uses Bootstrap 5 which is mobile-first. The input types 
(email, tel, date) adapt automatically to mobile keyboards.

**Q: How do I customize validation messages?**
A: The backend returns field-specific validation rules. You can customize the 
messages by modifying the ValidateFieldValue method in DataCollectionService.

## Validation Rule Reference

| DataType | Validation Fields | Example |
|----------|------------------|---------|
| string | required, minLength, maxLength, pattern, allowedValues | Name (2-100 chars, letters/spaces only) |
| email | required, pattern | john@example.com |
| phone | required, pattern, minLength | (123) 456-7890 |
| date | required, minDate, maxDate | 2024-01-15 (today to +90 days) |
| select | required, allowedValues | ["Morning", "Afternoon", "Evening"] |

## Backend Configuration Reference

Your JSON configuration file should have this structure:

```json
{
  "paths": {
    "appointmentScheduling": {
      "enabled": true,
      "priority": 3,
      "keywords": ["schedule", "appointment", "book"],
      "minKeywordMatches": 1,
      "requiredCollectionFields": [
        {
          "fieldName": "customerName",
          "displayName": "Full Name",
          "prompt": "What is your full name?",
          "dataType": "string",
          "validation": { /* ... */ }
        },
        // ... more fields
      ],
      "followUpQuestions": [
        "Is there anything specific...",
        "Do you have any accessibility..."
      ]
    }
  },
  "fallbackBehavior": {
    "enabled": true,
    "escalationMessage": "..."
  }
}
```

## File Structure in Your Project

```
src/
??? vectorapp.Application/
?   ??? Configuration/
?       ??? Services/
?           ??? DataCollectionService.cs          (Add this)
?
??? vectorapp.Application.Shared/
?   ??? Configuration/
?       ??? Dtos/
?           ??? DataCollectionFieldDto.cs         (Add this)
?           ??? FieldValidationDto.cs             (Add this)
?
??? vectorapp.Web.Host/
    ??? Pages/
        ??? Chat.cshtml                           (Update)
        ??? Chat.cshtml.cs                        (Update)
```

## Testing Your Implementation

### Unit Tests (Validation Service)
```csharp
[Fact]
public void ValidateEmail_InvalidFormat_ReturnsFalse()
{
    var field = new CollectionFieldDto { /* ... */ };
    var result = FieldValidator.Validate("notanemail", field);
    Assert.False(result.IsValid);
}
```

### Integration Tests (Full Flow)
```csharp
[Fact]
public async Task SendAppointmentQuery_StartsDataCollection()
{
    var response = await _service.ExecuteAsync(
        _dataset, 
        "Can you schedule an appointment?");
    
    Assert.IsType<WebChatAgentResponseDto>(response);
    Assert.NotEmpty(response.EmbeddedData);
    Assert.Equal("active", response.EmbeddedData[0]["collectionMode"]);
}
```

### E2E Tests (Selenium/Playwright)
```javascript
// Ask for appointment
await page.fill('input[placeholder="Type your message..."]', 
    'Schedule an appointment');
await page.click('button:has-text("Send")');

// First field appears
await expect(page.locator('text=Question 1 of 6')).toBeVisible();
await expect(page.locator('text=What is your full name')).toBeVisible();

// Submit name
await page.fill('input[type="text"]', 'John Smith');
await page.click('button:has-text("Next")');

// Verify next field
await expect(page.locator('text=Question 2 of 6')).toBeVisible();
```

## Performance Considerations

? **Optimized:**
- Validation happens client-side first (no server calls)
- Progressive collection (one field at a time)
- No data persistence to database until all fields collected
- Session-based state (lightweight)

?? **Future Improvements:**
- Cache collected data for retry scenarios
- Implement timeout for data collection session
- Add analytics tracking for drop-off points
- Optimize field rendering for large forms

## Support Resources

- **Cursor Tips**: Ask Cursor to explain any section in simpler terms
- **Examples**: See FRONTEND_DATA_COLLECTION_GUIDE.md for more examples
- **Architecture**: See FRONTEND_ARCHITECTURE_DIAGRAM.md for system design
- **Troubleshooting**: Search "Issue:" in FRONTEND_DATA_COLLECTION_GUIDE.md

## Next Steps

1. **Read** FRONTEND_QUICK_START_FOR_CURSOR.md
2. **Copy** the code examples
3. **Paste** into your Cursor conversations
4. **Customize** for your specific UI framework
5. **Test** with appointment scheduling query
6. **Deploy** with confidence!

---

**Last Updated**: 2024
**For**: .NET 9 + Razor Pages
**Status**: Production Ready ?

