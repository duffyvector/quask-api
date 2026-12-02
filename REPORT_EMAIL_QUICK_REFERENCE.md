# Report Email Recipients - Quick Reference

## ? What Changed

ReportsController now accepts **three separate email parameters** instead of generic recipients:

- `toEmails` - Primary recipients  
- `ccEmails` - Carbon copy recipients
- `bccEmails` - Blind carbon copy recipients
- `addToMailchimp` - Auto-add all recipients to MailChimp list

## ?? API Call Examples

### Minimum (Dataset Config Only)
```
POST /api/reports/generate
- datasetId: [GUID]
- csvFile: [file]
```

### TO Recipients Only
```
POST /api/reports/generate
- datasetId: [GUID]
- csvFile: [file]
- toEmails: "user1@company.com;user2@company.com"
```

### Full Email Distribution
```
POST /api/reports/generate
- datasetId: [GUID]
- csvFile: [file]
- toEmails: "sales@company.com"
- ccEmails: "manager@company.com"
- bccEmails: "archive@company.com"
- addToMailchimp: "true"
```

## ?? Merging Rules

```
If custom emails provided:
  ? Use them as specified
  ? Move dataset EmailCC to CC

If no custom emails:
  ? Use dataset EmailCC as TO
```

## ? Key Features

| Feature | Status |
|---------|--------|
| TO emails | ? Working |
| CC emails | ? Working |
| BCC emails | ? Working |
| Email deduplication | ? Working |
| MailChimp flag | ? Working |
| MailChimp integration | ? TODO |

## ?? Build Status

? **Successful** - No compilation errors

---

**Use this for dynamic report distribution without modifying dataset configuration!**
