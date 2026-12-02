# FormDirty Save Button Enhancement for ASP.NET Zero Power Tools

## Overview

This enhancement modifies the ASP.NET Zero Power Tools default Create/Edit Modal templates to support `FormDirty` state tracking. The save button is now **disabled until the form has been modified**, preventing accidental saves and improving user experience.

## What Changed

### 1. **TypeScript Component Changes** (MainTemplate.custom.txt)

#### New Properties Added:
```typescript
/**
 * FormDirty tracking - enables save button only when form has been modified
 */
formDirty: boolean = false;
initialFormValue: any = {};
```

#### New Methods Added:

**`onFormValueChange(form: any): void`**
- Tracks when the form's dirty state changes
- Called automatically when any form field is modified
- Updates the `formDirty` property to enable/disable the save button

**`resetFormDirtyState(): void`**
- Resets the form dirty tracking state
- Called when modal is shown (both for create and edit)
- Stores a copy of initial form values for future comparison if needed

#### Modified Methods:

**`show()` method**
- Now calls `resetFormDirtyState()` after form initialization
- Ensures `formDirty` is false when modal opens (fresh start)

**`close()` method**
- Explicitly resets `formDirty` to false
- Ensures clean state for next modal open

### 2. **HTML Template Changes** (MainTemplate.custom.txt)

#### Form Element Update:
```html
<form #{{entity_Name_Here}}Form="ngForm" novalidate (ngSubmit)="save()" (ngModelChange)="onFormValueChange({{entity_Name_Here}}Form)" autocomplete="off">
```
- Added `(ngModelChange)` event binding to track form modifications
- Calls `onFormValueChange()` whenever any form field changes

#### Save Button Enhancement:
```html
<button 
    type="submit" 
    class="btn btn-primary blue" 
    [disabled]="!{{entity_Name_Here}}Form.form.valid || !formDirty || saving{{Saving_Signal_Read_Here}}" 
    [buttonBusy]="saving{{Saving_Signal_Read_Here}}" 
    [busyText]="l('SavingWithThreeDot')">
    <i class="fa fa-save"></i> <span>{{l("Save")}}</span>
</button>
```

**Save button is now disabled when:**
1. `!{{entity_Name_Here}}Form.form.valid` - Form validation fails
2. `!formDirty` - Form has NOT been modified (NEW)
3. `saving{{Saving_Signal_Read_Here}}` - Save operation is in progress

**Save button is enabled ONLY when:**
- Form is valid ?
- AND Form has been modified by the user ?
- AND No save operation is currently in progress ?

## How to Use

### Step 1: Locate the Template Files

The custom templates are located at:

```
AspNetZeroRadTool/
??? FileTemplates/
?   ??? Client/
?       ??? Angular/
?           ??? CreateOrEditComponentTemplate/
?           ?   ??? MainTemplate.custom.txt (TypeScript Component)
?           ??? CreateOrEditComponentHtmlTemplate/
?               ??? MainTemplate.custom.txt (HTML Template)
```

### Step 2: Code Generator Automatically Uses Custom Templates

The ASP.NET Zero Power Tools automatically detects and uses `.custom.txt` files:
- If `MainTemplate.custom.txt` exists, it's used instead of `MainTemplate.txt`
- If `MainTemplate.custom.txt` doesn't exist, it falls back to `MainTemplate.txt`

### Step 3: Generate New Entities

1. Open ASP.NET Zero Power Tools
2. Navigate to your entity configuration
3. Click "Create/Generate"
4. New Create/Edit modals will automatically include FormDirty functionality

### Step 4: Existing Entities

For existing entities generated before these templates were added:

**Option A: Regenerate the Entity**
- Run the code generator on the entity
- Select "Overwrite" when prompted
- The TypeScript and HTML files will be updated with FormDirty support

**Option B: Manual Update**
- Copy the changes manually to your existing component files
- See "Manual Implementation" section below

## Manual Implementation

If you prefer to update existing components manually without regenerating:

### In Your Component TypeScript File:

1. Add the properties:
```typescript
// FormDirty tracking - enables save button only when form has been modified
formDirty: boolean = false;
initialFormValue: any = {};
```

2. Add the methods:
```typescript
/**
 * Tracks form dirty state when form value changes
 * Called when user modifies any form field
 */
onFormValueChange(form: any): void {
    if (form && form.form) {
        this.formDirty = form.form.dirty;
    }
}

/**
 * Resets form dirty tracking when modal is shown
 * Stores initial form values for comparison
 */
resetFormDirtyState(): void {
    this.formDirty = false;
    // Store a copy of the initial form value for potential future use
    this.initialFormValue = JSON.parse(JSON.stringify(this.{{entity_Name_Here}}));
}
```

3. Update the `show()` method - add after form initialization:
```typescript
this.resetFormDirtyState();
```

4. Update the `close()` method:
```typescript
close(): void {
    {{Active_Set_False_Here}}
    this.formDirty = false;  // Add this line
    this.modal{{Signal_Syntax_Inject_Here}}.hide();
}
```

### In Your Component HTML Template:

1. Update the form element:
```html
<form #{{entity_Name_Here}}Form="ngForm" 
      novalidate 
      (ngSubmit)="save()" 
      (ngModelChange)="onFormValueChange({{entity_Name_Here}}Form)" 
      autocomplete="off">
```

2. Update the save button:
```html
<button 
    type="submit" 
    class="btn btn-primary blue" 
    [disabled]="!{{entity_Name_Here}}Form.form.valid || !formDirty || saving" 
    [buttonBusy]="saving" 
    [busyText]="l('SavingWithThreeDot')">
    <i class="fa fa-save"></i> <span>{{l("Save")}}</span>
</button>
```

## Behavior Examples

### Scenario 1: Create New Entity
1. User clicks "Create New X" ? Modal opens
2. Save button is **DISABLED** (form is clean, no changes)
3. User fills in required fields ? Save button **STILL DISABLED** (form not marked dirty yet)
4. User modifies any field ? Save button **ENABLED** (form is dirty)
5. User clicks Save ? Request sent, button shows "Saving..."
6. After save ? Modal closes, formDirty resets to false

### Scenario 2: Edit Existing Entity
1. User clicks "Edit X" ? Modal opens with existing data
2. Save button is **DISABLED** (no changes made yet)
3. User modifies any field ? Save button **ENABLED**
4. User can now click Save
5. After save ? Modal closes, formDirty resets to false

### Scenario 3: Form Validation Error
1. Modal is open with dirty form
2. User clears a required field
3. Save button becomes **DISABLED** (invalid form)
4. Even if user re-fills the field (form is still dirty), button stays **DISABLED** until field is valid again
5. Once field is valid again ? Save button **ENABLED**

## Technical Details

### Form Dirty State
The `formDirty` property is based on Angular's form `dirty` state:
- `dirty: true` - User has modified at least one form field
- `dirty: false` - Form is pristine (untouched)

### Event Flow
1. User types in a form field ? ngModel detects change
2. `(ngModelChange)` event fires ? `onFormValueChange()` is called
3. `formDirty` is updated based on `form.form.dirty`
4. Angular change detection runs ? Save button `[disabled]` binding updates
5. Button appears enabled/disabled based on conditions

### Browser Form State
Angular automatically tracks form state through `FormGroup.dirty`:
- Adding/modifying text: marks form as dirty
- Selecting dropdowns: marks form as dirty
- Checking checkboxes: marks form as dirty
- Clearing fields: form remains dirty (until reset)

## Benefits

? **Prevents Accidental Saves** - Can't click save without making changes  
? **Better UX** - Visual indication that changes are required  
? **Data Integrity** - No unnecessary API calls for unchanged data  
? **Consistency** - Applies to all generated modals  
? **Non-Breaking** - Existing validation still works  
? **Auto-Generated** - Works with code generator automatically  

## Troubleshooting

### Issue: Save button is always disabled
**Cause:** `ngModelChange` not firing properly
**Solution:** Ensure all form fields have `[(ngModel)]="..."` binding

### Issue: Save button enabled even with validation errors
**Cause:** Form validity check not working
**Solution:** Verify `[disabled]="!{{entity_Name_Here}}Form.form.valid"` is in the template

### Issue: FormDirty resets unexpectedly
**Cause:** Modal is re-showing/re-initializing
**Solution:** Check that `resetFormDirtyState()` is only called in `show()` method

### Issue: Custom template not being used
**Cause:** Filename is incorrect or in wrong location
**Solution:** Verify file is named exactly `MainTemplate.custom.txt` in correct directory

## Future Enhancements

Possible improvements to this implementation:

1. **Dirty Indication** - Visual indicator showing which fields were changed
2. **Unsaved Changes Warning** - Warn user if they close modal with unsaved changes
3. **Change Tracking** - Track which specific fields were modified
4. **Diff Display** - Show before/after values for modified fields
5. **Auto-Save** - Automatically save after X seconds of inactivity

## References

- [Angular FormControl.dirty Documentation](https://angular.io/api/forms/FormControl#dirty)
- [ASP.NET Zero Power Tools Documentation](https://aspnetzero.com/documents/latest/Development/Rad-Tool-Documentation)
- [Angular Forms Guide](https://angular.io/guide/forms)
