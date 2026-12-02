# FormDirty Enhancement - Quick Reference Card

## ?? What Was Changed

Two new `.custom.txt` template files have been created for your ASP.NET Zero PowerTools:

| Template File | Location | Purpose |
|---|---|---|
| `MainTemplate.custom.txt` | `AspNetZeroRadTool/FileTemplates/Client/Angular/CreateOrEditComponentTemplate/` | TypeScript Component with FormDirty tracking |
| `MainTemplate.custom.txt` | `AspNetZeroRadTool/FileTemplates/Client/Angular/CreateOrEditComponentHtmlTemplate/` | HTML Template with FormDirty-aware Save button |

## ?? Key Features

? Save button **DISABLED** until form is modified  
? Save button **DISABLED** if validation fails  
? Save button **DISABLED** while saving  
? Prevents accidental saves with no changes  
? Auto-applied to all future generated entities  

## ?? How It Works

### Component (.ts)
```typescript
// New properties
formDirty: boolean = false;
initialFormValue: any = {};

// New method - tracks form changes
onFormValueChange(form: any): void {
    if (form && form.form) {
        this.formDirty = form.form.dirty;
    }
}

// New method - resets on modal open
resetFormDirtyState(): void {
    this.formDirty = false;
    this.initialFormValue = JSON.parse(JSON.stringify(this.{{entity_Name_Here}}));
}

// Updated - reset form state on close
close(): void {
    this.formDirty = false;  // ? Added
    this.modal.hide();
}
```

### Template (.html)
```html
<!-- Form tracks changes -->
<form (ngModelChange)="onFormValueChange({{entity_Name_Here}}Form)">
    <!-- ... form fields ... -->
    
    <!-- Save button: disabled until form is dirty AND valid -->
    <button 
        [disabled]="!form.valid || !formDirty || saving">
        Save
    </button>
</form>
```

## ?? Save Button Conditions

Save button is **ENABLED** when:
- ? Form validation passes (`!form.valid` = false)
- ? Form has been modified by user (`formDirty` = true)  
- ? No save is in progress (`saving` = false)

Save button is **DISABLED** when ANY of these is true:
- ? Form has validation errors
- ? User hasn't changed any fields (pristine form)
- ? Currently processing save request

## ?? Using the Templates

### For New Entities
1. Run ASP.NET Zero PowerTools
2. Create/Generate entity as normal
3. New modals automatically include FormDirty support ?

### For Existing Entities
**Option 1: Regenerate** (Recommended)
- Run PowerTools code generator on entity
- Select "Overwrite" 
- Files updated with FormDirty ?

**Option 2: Manual Update**
- Copy the `.custom.txt` files from examples
- Run code generator
- Manually merge FormDirty changes into existing files

## ?? File Locations

```
AspNetZeroRadTool/
??? FileTemplates/
    ??? Client/
        ??? Angular/
            ??? CreateOrEditComponentTemplate/
            ?   ??? MainTemplate.custom.txt        ? TypeScript
            ?       (formDirty property & methods)
            ??? CreateOrEditComponentHtmlTemplate/
                ??? MainTemplate.custom.txt        ? HTML
                    (form binding & button condition)
```

## ?? Testing the Enhancement

**Create Modal Test:**
1. Click "Create New [Entity]"
2. Save button should be **DISABLED** ?
3. Type in any field
4. Save button should now be **ENABLED** ?
5. Click Save
6. Wait for request to complete
7. Save button becomes **DISABLED** again ?

**Edit Modal Test:**
1. Click "Edit [Entity]"
2. Modal loads with data
3. Save button should be **DISABLED** ?
4. Modify any field
5. Save button should now be **ENABLED** ?

## ?? Tips & Tricks

| Tip | Benefit |
|-----|---------|
| Check browser console for form state | Debug form dirty tracking |
| Angular DevTools extension | Visual form state inspection |
| Set required validators on fields | Validate before allowing save |
| Use (ngModelChange) on specific fields | Track individual field changes |
| Store initialFormValue for comparison | Show "revert changes" option |

## ?? Common Issues

| Issue | Cause | Fix |
|-------|-------|-----|
| Save always disabled | Form not marked dirty | Ensure `ngModel` bindings exist |
| Save always enabled | No validation | Add `required` to form fields |
| Button flickers | Change detection issue | Check OnPush strategy |
| FormDirty not resetting | `resetFormDirtyState()` not called | Verify it's in `show()` method |

## ?? Related Files

- **Documentation:** `FORMDIRTY_ENHANCEMENT_GUIDE.md`
- **Component Template (TS):** `AspNetZeroRadTool/FileTemplates/Client/Angular/CreateOrEditComponentTemplate/MainTemplate.custom.txt`
- **Component Template (HTML):** `AspNetZeroRadTool/FileTemplates/Client/Angular/CreateOrEditComponentHtmlTemplate/MainTemplate.custom.txt`

## ? What's New vs Original

| Feature | Original | Enhanced |
|---------|----------|----------|
| Save Button Condition | `!form.valid` only | `!form.valid AND !formDirty` |
| Tracks Form Changes | No | Yes ? |
| Prevents Empty Saves | No | Yes ? |
| UX Indication | None | Button disabled until change |
| Auto Applied | N/A | To all new entities ? |

## ?? Support

For issues or questions:
1. Check `FORMDIRTY_ENHANCEMENT_GUIDE.md` for detailed docs
2. Review code comments in `.custom.txt` files
3. Verify template file names end with `.custom.txt`
4. Ensure files are in correct PowerTools directories

---

**Version:** 1.0  
**Status:** Production Ready ?  
**Last Updated:** 2025-01-XX  
**Compatibility:** ASP.NET Zero PowerTools + Angular
