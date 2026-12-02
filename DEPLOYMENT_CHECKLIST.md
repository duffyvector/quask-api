# ? Implementation Checklist: HTML Archive Storage

## Pre-Deployment (Complete)

### Code Changes
- [x] Modified `src/vectorapp.Application/Configuration/Agents/ReportAgentExecutor.cs`
- [x] Redesigned `UploadHtmlToBlobStorageAsync` method
- [x] Updated method signature to accept contextArray
- [x] Updated method call in `GenerateReportAsync`
- [x] Changed container from "reports" to "aireports"
- [x] Implemented hierarchical folder structure
- [x] Added professional filename formatting
- [x] Added cache control headers (1-year immutable)

### Build & Compilation
- [x] Build successful
- [x] No compilation errors
- [x] No warnings
- [x] All dependencies intact

### Documentation Created
- [x] HTML_ARCHIVE_BLOB_STORAGE_IMPLEMENTATION.md (comprehensive guide)
- [x] HTML_ARCHIVE_QUICK_REFERENCE.md (quick lookup)
- [x] ARCHIVE_STORAGE_COMPLETE.md (summary)
- [x] This checklist

---

## Deployment (In Progress)

### Application Setup
- [ ] Restart application
  ```bash
  Ctrl+C
  dotnet run
  ```
- [ ] Verify no startup errors
- [ ] Check logs for normal startup message

### Configuration Verification
- [ ] Verify Azure Blob Storage connection string in appsettings.json
- [ ] Verify AzureBlob:AccountName configured
- [ ] Verify AzureBlob:AccountKey configured
- [ ] Verify Mandrill API key for email
- [ ] Verify Report dataset exists
- [ ] Verify Report dataset has EmailCC configured

### Container Setup (Automatic)
- [ ] Verify "aireports" container will be auto-created on first use
- [ ] Understand it will be created with private access

---

## Testing Phase

### Smoke Test (Basic Functionality)
- [ ] Create/find a Report dataset
- [ ] Set AgentType = "Report"
- [ ] Set ReportFilename = "SalesReport"
- [ ] Set EmailCC = your-email@example.com
- [ ] Open Swagger UI at localhost:21021/swagger

### Generate Test Report
- [ ] Call POST /api/reports/generate in Swagger
- [ ] Required: datasetId (GUID)
- [ ] Required: csvFile (any CSV)
- [ ] Context with franchiseNumber: "F001"
- [ ] Context with reportName: "SalesReport"
- [ ] Get successful response (200)
- [ ] Note the response confirms job queued

### Verify Azure Portal
- [ ] Go to Azure Portal
- [ ] Navigate to Storage Account
- [ ] Find "aireports" container (should exist now)
- [ ] Browse folder structure:
  ```
  aireports/
    ??? F001/
        ??? SalesReport/
            ??? 2025/
                ??? 06/
                    ??? SalesReport-F001-2025-06.html
  ```

### Verify Email Delivery
- [ ] Check email inbox (may take 30-60 seconds)
- [ ] Email received
- [ ] Subject matches expected format
- [ ] Email has two buttons: PDF and HTML
- [ ] HTML button link works
- [ ] HTML displays in browser

### Verify Archive Content
- [ ] Open HTML file from email link
- [ ] Content displays correctly
- [ ] Formatting is good
- [ ] No errors in browser console

### Verify SAS Token & Expiry
- [ ] Copy HTML link from email
- [ ] Note "se=" parameter (expiry date)
- [ ] Should be 7 days from now
- [ ] Link works until expiration

---

## Logging Verification

### Expected Log Messages
Search application logs for these indicators:

- [ ] "Step 5c: Uploading HTML to blob storage with archive structure..."
- [ ] "Archive path: aireports/F001/SalesReport/2025/06"
- [ ] "Filename: SalesReport-F001-2025-06.html"
- [ ] "HTML blob uploaded successfully to archive:"
- [ ] "Archive structure: /aireports/F001/SalesReport/2025/06/..."

---

## Edge Case Testing

### Test 1: Missing franchiseNumber
- [ ] Generate report WITHOUT franchiseNumber context
- [ ] Should use "default" folder
- [ ] Path: `/aireports/default/SalesReport/2025/06/...`
- [ ] Should NOT error

### Test 2: Missing reportName Context
- [ ] Generate report WITHOUT reportName context
- [ ] Should use dataset.ReportFilename
- [ ] Should NOT error

### Test 3: Different Franchises
- [ ] Generate report for F001
- [ ] Generate report for F002
- [ ] Verify separate folders created
- [ ] Verify no collision

### Test 4: Different Report Types
- [ ] Generate SalesReport
- [ ] Generate QuarterlyAnalysis
- [ ] Verify different folders created
- [ ] Verify hierarchy maintained

### Test 5: Multiple Same-Month Reports
- [ ] Generate same report twice in same month
- [ ] Second upload should overwrite first
- [ ] Only one file per month per report per franchise

---

## Performance Checks

### Upload Performance
- [ ] Time from HTML generation to upload: <5 seconds
- [ ] No timeout errors
- [ ] Check logs for performance metrics

### Email Delivery
- [ ] Email arrives within 1-2 minutes
- [ ] Subject is correct
- [ ] Both links work
- [ ] No broken links

### SAS URL Generation
- [ ] URL generates successfully
- [ ] URL is valid and clickable
- [ ] URL includes all required parameters
- [ ] Link works from browser

---

## Security Verification

### Access Control
- [ ] aireports container is PRIVATE (not public)
- [ ] Requires authentication for direct access
- [ ] SAS tokens provide temporary access
- [ ] SAS tokens have Read-only permission

### Token Security
- [ ] Token includes signature
- [ ] Token includes expiration (7 days)
- [ ] Token cannot be modified
- [ ] Token is HTTPS (not HTTP)

### Data Protection
- [ ] Cache-Control set to immutable (1 year)
- [ ] Content-Type is text/html (safe for display)
- [ ] No sensitive data in URLs
- [ ] Archive is resilient (protected by Azure)

---

## Documentation Verification

### Guides Created
- [ ] HTML_ARCHIVE_BLOB_STORAGE_IMPLEMENTATION.md exists
- [ ] HTML_ARCHIVE_QUICK_REFERENCE.md exists
- [ ] ARCHIVE_STORAGE_COMPLETE.md exists
- [ ] Folder structure documented
- [ ] Filename format documented
- [ ] API usage examples provided
- [ ] Azure CLI examples provided

### Examples Work
- [ ] Try examples from quick reference
- [ ] Examples match actual behavior
- [ ] No outdated information

---

## Monitoring & Maintenance

### Set Up Monitoring
- [ ] Monitor Azure Storage upload failures
- [ ] Monitor SAS URL generation failures
- [ ] Monitor email delivery failures
- [ ] Set up alerts for quota warnings

### Maintenance Tasks
- [ ] Document monthly report volume
- [ ] Check storage costs monthly
- [ ] Review for any failed uploads
- [ ] Consider retention policies:
  - How long keep 1-month-old reports?
  - How long keep 1-year-old reports?
  - Archive very old reports?

---

## Final Verification

### Build
- [x] ? Successful (already done)

### Functionality
- [ ] ? Archive structure working
- [ ] ? Filenames follow pattern
- [ ] ? Email includes links
- [ ] ? HTML displays in browser
- [ ] ? SAS tokens valid

### Documentation
- [ ] ? All guides created
- [ ] ? Examples provided
- [ ] ? Clear instructions

### Security
- [ ] ? Private container
- [ ] ? SAS tokens time-limited
- [ ] ? Read-only access
- [ ] ? HTTPS links

---

## Sign-Off Checklist

When all above are complete:

- [ ] Code changes reviewed and tested
- [ ] Build successful
- [ ] Test report generated successfully
- [ ] Archive structure verified in Azure Portal
- [ ] Email received and links work
- [ ] Documentation complete
- [ ] No security issues
- [ ] Performance acceptable
- [ ] Ready for production

---

## Rollback Plan (If Needed)

If something goes wrong:

1. Stop application
2. Revert changes to ReportAgentExecutor.cs
3. Change container from "aireports" back to "reports"
4. Rebuild and restart
5. Reports will go to old flat structure

**Current setup is backward compatible** - no database changes needed.

---

## Support Contacts

For issues:
1. Check logs for error messages
2. Review guides in ARCHIVE_STORAGE_COMPLETE.md
3. Verify Azure credentials in appsettings.json
4. Check Azure Portal for storage issues
5. Verify Mandrill API key for email issues

---

## Success Indicators

? You'll know it's working when:

1. Report generates without errors
2. HTML archived in `/aireports/{franchise}/{report}/{year}/{month}/`
3. Filename is `{report}-{franchise}-{year}-{month}.html`
4. Email arrives with PDF and HTML links
5. HTML link works and opens in browser
6. Link expires in 7 days
7. Azure Portal shows folder hierarchy

---

## Next Phase (Optional)

After this is working, consider:
- [ ] Implement retention policies (delete old archives)
- [ ] Set up cost tracking
- [ ] Implement usage analytics
- [ ] Add report search functionality
- [ ] Create archive recovery procedures
- [ ] Add lifecycle policies for archival tiers

---

**Implementation Status: ? READY FOR TESTING**

Start with "Deployment" section when ready to test!
