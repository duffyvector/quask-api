# ? Quick Reference: Context Array JSON Format

## TL;DR - Copy-Paste Ready Examples

### Simple Example

**JSON String to send:**
```json
{"Year":"2025","Month":"June","Department":"Sales"}
```

**In your Dataset:**

**SystemPrompt:**
```
Generate a {{Month}} {{Year}} report for {{Department}}.
```

**Result:**
```
"Generate a June 2025 report for Sales."
```

---

## The Key Rules

### 1. Format
```json
{"Key1":"Value1","Key2":"Value2"}
```

### 2. Use in Templates
```
{{Key1}} ? Value1
{{Key2}} ? Value2
```

### 3. Case Matters
```
? {{year}}   (wrong case)
? {{Year}}   (correct)
```

### 4. All Strings
```
? {"Year":"2025"}
? {"Year":2025}
```

---

## Quick Examples

### Annual Report
```json
{"Year":"2025","ReportType":"Annual"}
```

### Quarterly Report
```json
{"Department":"Sales","Quarter":"Q2","Year":"2025"}
```

### Customer Report
```json
{"CustomerName":"Acme Corp","Manager":"John Smith","Period":"June 2025"}
```

### Multi-Variable Report
```json
{"Year":"2025","Month":"June","Department":"Sales","Region":"North","Manager":"Smith"}
```

---

## In Swagger

**ContextArrayJson field:**
```
{"Year":"2025","Month":"June"}
```

**Result in templates:**
- `{{Year}}` ? 2025
- `{{Month}}` ? June
- `{{Year}}_{{Month}}` ? 2025_June

---

## Common Mistakes

| Wrong | Right |
|-------|-------|
| `{Year:2025}` | `{"Year":"2025"}` |
| `{{year}}` (if key is Year) | `{{Year}}` |
| Missing quotes | All values quoted |
| `{"Year":"2025",}` | `{"Year":"2025"}` |

---

## Verify Your JSON

1. Copy your JSON string
2. Go to https://jsonlint.com/
3. Paste and validate
4. Copy back if valid

---

## Variables Must Match

**Dataset has:**
```
SystemPrompt: "Report for {{Department}}"
```

**Send:**
```json
{"Department":"Sales"}
```

**NOT:**
```json
{"Dept":"Sales"}
```

---

**Ready to send!** ?
