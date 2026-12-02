using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Abp.AspNetCore.Mvc.Authorization;
using Abp.Authorization;
using Abp.UI;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using vectorapp.Authorization;
using vectorapp.Configuration;
using vectorapp.Configuration.Dtos;
using vectorapp.Web.Controllers;

namespace vectorapp.Web.Host.Controllers;

/// <summary>
/// API Controller for Report Generation
/// 
/// Handles:
/// - CSV file uploads with context data
/// - Report generation with AI-based processing
/// - Background job management
/// 
/// Usage:
/// POST /api/reports/generate
/// Content-Type: multipart/form-data
/// 
/// Body:
/// - datasetId: {datasetId} (required)
/// - csvFile: {file} (required)
/// - contextArray: {JSON object} (optional)
/// 
/// Example contextArray JSON:
/// {
///   "ProjectName": "Q4 Sales Report",
///   "Year": "2024",
///   "Department": "Sales",
///   "ReportDate": "2024-06-23"
/// }
/// </summary>
[ApiController]
[Route("api/[controller]")]
[AbpMvcAuthorize(AppPermissions.Pages_Datasets)]
public class ReportsController : vectorappControllerBase
{
    private readonly IDatasetsAppService _datasetsAppService;

    public ReportsController(IDatasetsAppService datasetsAppService)
    {
        _datasetsAppService = datasetsAppService;
    }

    /// <summary>
    /// Generates a report from CSV data with context variables
    /// 
    /// POST /api/reports/generate
    /// Content-Type: multipart/form-data
    /// 
    /// Parameters:
    /// - datasetId: GUID of the Report agent dataset (required)
    /// - csvFile: CSV file upload (required)
    /// - contextArrayJson: JSON string with context variables (optional)
    ///   Example: {"Region":"Northeast","Year":"2024","Department":"Sales"}
    /// - toEmails: Comma or semicolon-separated TO email addresses to receive the report (optional)
    ///   Example: "user1@company.com;user2@company.com"
    /// - ccEmails: Comma or semicolon-separated CC email addresses (optional)
    ///   Example: "manager@company.com"
    /// - bccEmails: Comma or semicolon-separated BCC email addresses (optional)
    ///   Example: "archive@company.com"
    /// - addToMailchimp: Boolean flag to add all recipients (TO, CC, BCC) to MailChimp list (default: false)
    ///   Example: "true"
    /// - Additional form fields are also treated as context variables
    ///   Example: Region=Northeast, Year=2024 (becomes Region, Year in context)
    /// 
    /// Returns:
    /// {
    ///   "success": true,
    ///   "message": "Report generation started. You will receive the report via email shortly.",
    ///   "jobId": "550e8400-e29b-41d4-a716-446655440000"
    /// }
    /// 
    /// Example Usage:
    /// var formData = new FormData();
    /// formData.append('datasetId', '550e8400-e29b-41d4-a716-446655440000');
    /// formData.append('csvFile', csvFileInput.files[0]);
    /// formData.append('toEmails', 'user1@company.com;user2@company.com');
    /// formData.append('ccEmails', 'manager@company.com');
    /// formData.append('bccEmails', 'archive@company.com');
    /// formData.append('addToMailchimp', 'true');
    /// formData.append('contextArrayJson', JSON.stringify({
    ///   "Region": "Northeast",
    ///   "Year": "2024",
    ///   "Department": "Sales"
    /// }));
    /// 
    /// fetch('/api/reports/generate', {
    ///   method: 'POST',
    ///   body: formData
    /// });
    /// </summary>
    [HttpPost]
    [Route("generate")]
    [DisableRequestSizeLimit] // Allow large CSV uploads
    public async Task<IActionResult> GenerateReport(
        [FromForm] Guid datasetId,
        IFormFile csvFile,
        [FromForm] string contextArrayJson = null,
        [FromForm] string toEmails = null,
        [FromForm] string ccEmails = null,
        [FromForm] string bccEmails = null,
        [FromForm] bool addToMailchimp = false)
    {
        try
        {
            // Validate input
            if (datasetId == Guid.Empty)
            {
                throw new UserFriendlyException("DatasetId is required.");
            }

            if (csvFile == null || csvFile.Length == 0)
            {
                throw new UserFriendlyException("CSV file is required.");
            }

            // Validate file type
            if (!csvFile.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException("Only CSV files are allowed.");
            }

            Logger.Info($"GenerateReport: datasetId={datasetId}, fileName={csvFile.FileName}, fileSize={csvFile.Length}");

            // Read CSV file bytes
            byte[] csvData;
            using (var memoryStream = new MemoryStream())
            {
                await csvFile.CopyToAsync(memoryStream);
                csvData = memoryStream.ToArray();
            }

            if (csvData.Length == 0)
            {
                throw new UserFriendlyException("CSV file is empty.");
            }

            // Extract context from form data and contextArrayJson parameter
            var contextArray = ExtractContextFromFormData(contextArrayJson);

            Logger.Info($"GenerateReport: Extracted {contextArray.Count} context variables");

            // Parse recipient emails (TO, CC, BCC)
            var toRecipients = ParseEmailList(toEmails);
            var ccRecipients = ParseEmailList(ccEmails);
            var bccRecipients = ParseEmailList(bccEmails);

            // Combine all recipients for MailChimp
            var allRecipients = new List<string>();
            allRecipients.AddRange(toRecipients);
            allRecipients.AddRange(ccRecipients);
            allRecipients.AddRange(bccRecipients);

            Logger.Info($"GenerateReport: TO={toRecipients.Count}, CC={ccRecipients.Count}, BCC={bccRecipients.Count} recipient(s), addToMailchimp={addToMailchimp}, Total unique={allRecipients.Distinct().Count()}");

            // Call the application service to generate the report
            var result = await _datasetsAppService.GenerateReportWithFileAsync(
                datasetId,
                csvData,
                csvFile.FileName,
                contextArray,
                toRecipients,
                ccRecipients,
                bccRecipients,
                addToMailchimp
            );

            Logger.Info($"GenerateReport: Report generation job queued successfully. JobId={result.JobId}");

            return Ok(result);
        }
        catch (UserFriendlyException uex)
        {
            Logger.Warn($"GenerateReport: User-friendly error: {uex.Message}");
            return BadRequest(new
            {
                success = false,
                message = uex.Message
            });
        }
        catch (Exception ex)
        {
            Logger.Error($"GenerateReport: Unexpected error: {ex.Message}", ex);
            return StatusCode(500, new
            {
                success = false,
                message = "An unexpected error occurred while processing your report.",
                error = ex.Message
            });
        }
    }

    /// <summary>
    /// Parses a comma or semicolon-separated list of email addresses into a List
    /// </summary>
    private List<string> ParseEmailList(string emailString)
    {
        if (string.IsNullOrWhiteSpace(emailString))
        {
            return new List<string>();
        }

        return emailString
            .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(e => e.Trim())
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .ToList();
    }

    /// <summary>
    /// Extracts context variables from both explicit contextArrayJson parameter and form fields.
    /// 
    /// Handles Multiple contextArrayJson Fields:
    /// When the same form field (contextArrayJson) is sent multiple times, this method:
    /// 1. Collects ALL contextArrayJson values from form fields
    /// 2. Parses each as JSON
    /// 3. Merges them into a single context dictionary (later values override earlier ones)
    /// 4. Then adds any other form fields as additional context variables
    /// 
    /// Priority:
    /// 1. Parse contextArrayJson parameter (if provided as method parameter)
    /// 2. Parse ALL contextArrayJson form fields (if present in form)
    /// 3. Add any additional form fields as context variables
    /// 4. Later values override earlier ones if same key
    /// 
    /// Examples:
    /// - Multiple form fields:
    ///   contextArrayJson={"Region":"Northeast"}
    ///   contextArrayJson={"Year":"2024"}
    ///   Result: {"Region":"Northeast","Year":"2024"}
    /// 
    /// - Form field Region=Northeast ? context["Region"] = "Northeast"
    /// - Form field metadata={"name":"value"} ? context["metadata.name"] = "value"
    /// </summary>
    private Dictionary<string, string> ExtractContextFromFormData(string contextArrayJson = null)
    {
        var contextArray = new Dictionary<string, string>();

        // Step 1: Parse contextArrayJson parameter if provided (from method parameter)
        if (!string.IsNullOrWhiteSpace(contextArrayJson))
        {
            try
            {
                Logger.Info($"Parsing contextArrayJson parameter");
                var jsonContext = ParseComplexContextJson(contextArrayJson);
                foreach (var kvp in jsonContext)
                {
                    contextArray[kvp.Key] = kvp.Value;
                    Logger.Debug($"Added context variable '{kvp.Key}' = '{kvp.Value}' from contextArrayJson parameter");
                }
                Logger.Info($"Parsed contextArrayJson parameter into {jsonContext.Count} context variables");
            }
            catch (Exception ex)
            {
                Logger.Warn($"Failed to parse contextArrayJson parameter: {ex.Message}");
            }
        }

        // Step 2: Extract ALL contextArrayJson form fields (handles multiple fields with same name)
        if (Request?.Form != null && Request.Form.ContainsKey("contextArrayJson"))
        {
            var contextArrayJsonValues = Request.Form["contextArrayJson"];
            Logger.Info($"Found {contextArrayJsonValues.Count} contextArrayJson form field(s)");

            foreach (var jsonValue in contextArrayJsonValues)
            {
                if (string.IsNullOrWhiteSpace(jsonValue))
                    continue;

                try
                {
                    Logger.Debug($"Parsing contextArrayJson form field: {jsonValue}");
                    var jsonContext = ParseComplexContextJson(jsonValue);
                    foreach (var kvp in jsonContext)
                    {
                        contextArray[kvp.Key] = kvp.Value;
                        Logger.Debug($"Added context variable '{kvp.Key}' = '{kvp.Value}' from contextArrayJson form field");
                    }
                    Logger.Info($"Parsed contextArrayJson form field into {jsonContext.Count} context variables");
                }
                catch (Exception ex)
                {
                    Logger.Warn($"Failed to parse contextArrayJson form field '{jsonValue}': {ex.Message}");
                }
            }
        }

        // Step 3: Extract additional context from other form fields (these override contextArrayJson)
        if (Request?.Form != null)
        {
            // Fields to skip (reserved names)
            var skipFields = new[] { "datasetid", "csvfile", "contextarrayjson" };

            foreach (var field in Request.Form)
            {
                var fieldName = field.Key.ToLower();

                // Skip reserved fields
                if (skipFields.Contains(fieldName))
                    continue;

                // Process ALL values for this field (handles multiple fields with same name)
                foreach (var value in field.Value)
                {
                    if (string.IsNullOrWhiteSpace(value))
                        continue;

                    // Check if this field contains JSON
                    if (value.TrimStart().StartsWith("{") || value.TrimStart().StartsWith("["))
                    {
                        try
                        {
                            // Try to parse as JSON and flatten it
                            var flattenedJson = ParseComplexContextJson(value);
                            foreach (var kvp in flattenedJson)
                            {
                                contextArray[kvp.Key] = kvp.Value;
                                Logger.Debug($"Added context variable '{kvp.Key}' = '{kvp.Value}' from form field JSON");
                            }
                            Logger.Debug($"Parsed form field '{field.Key}' JSON into {flattenedJson.Count} context variables");
                        }
                        catch (Exception ex)
                        {
                            // Not valid JSON, treat as plain string
                            Logger.Debug($"Form field '{field.Key}' looks like JSON but failed to parse ({ex.Message}), treating as plain string");
                            contextArray[field.Key] = value;
                        }
                    }
                    else
                    {
                        // Add as plain string context variable
                        contextArray[field.Key] = value;
                        Logger.Debug($"Added context variable '{field.Key}' = '{value}' from form field");
                    }
                }
            }
        }

        // Step 4: Add GeneratedDate as context variable
        if (!contextArray.ContainsKey("GeneratedDate"))
        {
            contextArray["GeneratedDate"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            Logger.Debug($"Added auto-generated 'GeneratedDate' = '{contextArray["GeneratedDate"]}'");
        }

        Logger.Info($"ExtractContextFromFormData: Final context has {contextArray.Count} total variables");
        return contextArray;
    }

    /// <summary>
    /// Parses complex context JSON supporting multiple formats:
    /// - Simple flat objects: {"Year":"2025","Month":"June"}
    /// - Nested objects: {"Period":{"Start":"Jan","End":"May"},"Store":"ABC"}
    /// - Arrays of objects: [{"Year":"2026"},{"Year":"2025"}]
    /// 
    /// All formats are flattened to Dictionary&lt;string, string&gt;
    /// with dot-notation for nested values
    /// </summary>
    private Dictionary<string, string> ParseComplexContextJson(string jsonString)
    {
        var result = new Dictionary<string, string>();

        using var doc = System.Text.Json.JsonDocument.Parse(jsonString);
        var root = doc.RootElement;

        // Handle array of objects
        if (root.ValueKind == System.Text.Json.JsonValueKind.Array)
        {
            int index = 0;
            foreach (var element in root.EnumerateArray())
            {
                if (element.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    FlattenJsonElement(element, result, prefix: "");
                }
                index++;
            }
        }
        // Handle object
        else if (root.ValueKind == System.Text.Json.JsonValueKind.Object)
        {
            FlattenJsonElement(root, result, prefix: "");
        }

        return result;
    }

    /// <summary>
    /// Recursively flattens a JsonElement into a flat Dictionary
    /// Nested properties use dot notation: Period.Start, Period.End
    /// </summary>
    private void FlattenJsonElement(
        System.Text.Json.JsonElement element,
        Dictionary<string, string> result,
        string prefix)
    {
        foreach (var property in element.EnumerateObject())
        {
            string key = string.IsNullOrEmpty(prefix) ? property.Name : $"{prefix}.{property.Name}";

            if (property.Value.ValueKind == System.Text.Json.JsonValueKind.Object)
            {
                // Recursively flatten nested objects
                FlattenJsonElement(property.Value, result, key);
            }
            else if (property.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                // For arrays, concatenate values
                var arrayValues = new List<string>();
                foreach (var item in property.Value.EnumerateArray())
                {
                    arrayValues.Add(item.ToString());
                }
                result[key] = string.Join(", ", arrayValues);
            }
            else
            {
                // Simple value
                result[key] = property.Value.GetString() ?? string.Empty;
            }
        }
    }

    /// <summary>
    /// Generates a report from CSV content provided as a string (JSON body)
    /// 
    /// POST /api/reports/generate-from-string
    /// Content-Type: application/json
    /// 
    /// Body (JSON):
    /// {
    ///   "datasetId": "550e8400-e29b-41d4-a716-446655440000",
    ///   "csvContent": "Name,Amount,Date\nJohn,1000,2024-01-01\nJane,2000,2024-01-02",
    ///   "contextArray": {
    ///     "Year": "2024",
    ///     "Department": "Sales",
    ///     "ReportDate": "2024-06-30"
    ///   },
    ///   "toEmails": "user1@company.com;user2@company.com",
    ///   "ccEmails": "manager@company.com",
    ///   "bccEmails": "archive@company.com",
    ///   "addToMailchimp": false
    /// }
    /// 
    /// Returns:
    /// {
    ///   "success": true,
    ///   "message": "Report generation started. You will receive the report via email shortly.",
    ///   "jobId": "550e8400-e29b-41d4-a716-446655440000"
    /// }
    /// 
    /// Example Usage (C#):
    /// var request = new
    /// {
    ///     datasetId = Guid.Parse("550e8400-e29b-41d4-a716-446655440000"),
    ///     csvContent = "Name,Amount\nJohn,1000\nJane,2000",
    ///     contextArray = new { Year = "2024", Department = "Sales" },
    ///     toEmails = "user1@company.com;user2@company.com",
    ///     ccEmails = "manager@company.com",
    ///     addToMailchimp = true
    /// };
    /// 
    /// var json = JsonSerializer.Serialize(request);
    /// var content = new StringContent(json, Encoding.UTF8, "application/json");
    /// var response = await httpClient.PostAsync("/api/reports/generate-from-string", content);
    /// 
    /// Example Usage (JavaScript/Fetch):
    /// const request = {
    ///   datasetId: "550e8400-e29b-41d4-a716-446655440000",
    ///   csvContent: "Name,Amount\nJohn,1000\nJane,2000",
    ///   contextArray: { Year: "2024", Department: "Sales" },
    ///   toEmails: "user1@company.com;user2@company.com",
    ///   ccEmails: "manager@company.com",
    ///   addToMailchimp: true
    /// };
    /// 
    /// fetch('/api/reports/generate-from-string', {
    ///   method: 'POST',
    ///   headers: { 'Content-Type': 'application/json' },
    ///   body: JSON.stringify(request)
    /// })
    /// .then(r => r.json())
    /// .then(data => console.log('Job ID:', data.jobId));
    /// </summary>
    [HttpPost]
    [Route("generate-from-string")]
    public async Task<IActionResult> GenerateReportFromString([FromBody] GenerateReportFromStringRequest request)
    {
        try
        {
            // Validate input
            if (request == null)
            {
                throw new UserFriendlyException("Request body is required.");
            }

            if (request.DatasetId == Guid.Empty)
            {
                throw new UserFriendlyException("DatasetId is required.");
            }

            if (string.IsNullOrWhiteSpace(request.CsvContent))
            {
                throw new UserFriendlyException("CSV content is required.");
            }

            Logger.Info($"GenerateReportFromString: datasetId={request.DatasetId}, csvContentLength={request.CsvContent.Length}");

            // Convert CSV string to bytes
            var csvData = System.Text.Encoding.UTF8.GetBytes(request.CsvContent);

            if (csvData.Length == 0)
            {
                throw new UserFriendlyException("CSV content cannot be empty.");
            }

            // Use provided context or empty dictionary
            var contextArray = request.ContextArray ?? new Dictionary<string, string>();

            Logger.Info($"GenerateReportFromString: Context has {contextArray.Count} variables");

            // Parse recipient emails (TO, CC, BCC)
            var toRecipients = ParseEmailList(request.ToEmails);
            var ccRecipients = ParseEmailList(request.CcEmails);
            var bccRecipients = ParseEmailList(request.BccEmails);

            // Combine all recipients for MailChimp
            var allRecipients = new List<string>();
            allRecipients.AddRange(toRecipients);
            allRecipients.AddRange(ccRecipients);
            allRecipients.AddRange(bccRecipients);

            Logger.Info($"GenerateReportFromString: TO={toRecipients.Count}, CC={ccRecipients.Count}, BCC={bccRecipients.Count} recipient(s), addToMailchimp={request.AddToMailchimp}");

            // Add GeneratedDate if not present
            if (!contextArray.ContainsKey("GeneratedDate"))
            {
                contextArray["GeneratedDate"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            }

            // Call the application service to generate the report
            var result = await _datasetsAppService.GenerateReportWithFileAsync(
                request.DatasetId,
                csvData,
                "report.csv", // Generic filename since it's from string
                contextArray,
                toRecipients,
                ccRecipients,
                bccRecipients,
                request.AddToMailchimp
            );

            Logger.Info($"GenerateReportFromString: Report generation job queued successfully. JobId={result.JobId}");

            return Ok(result);
        }
        catch (UserFriendlyException uex)
        {
            Logger.Warn($"GenerateReportFromString: User-friendly error: {uex.Message}");
            return BadRequest(new
            {
                success = false,
                message = uex.Message
            });
        }
        catch (Exception ex)
        {
            Logger.Error($"GenerateReportFromString: Unexpected error: {ex.Message}", ex);
            return StatusCode(500, new
            {
                success = false,
                message = "An unexpected error occurred while processing your report.",
                error = ex.Message
            });
        }
    }

    /// <summary>
    /// Gets the status of a report generation job
    /// 
    /// GET /api/reports/status/{jobId}
    /// </summary>
    [HttpGet]
    [Route("status/{jobId}")]
    public IActionResult GetReportStatus(string jobId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(jobId))
            {
                return BadRequest(new { message = "JobId is required." });
            }

            Logger.Info($"GetReportStatus: jobId={jobId}");

            // TODO: Implement job status tracking
            // This would require storing job information when enqueuing
            // and allowing retrieval by job ID

            return Ok(new
            {
                jobId = jobId,
                status = "queued", // queued, processing, completed, failed
                message = "Report is being generated",
                progress = 0 // 0-100%
            });
        }
        catch (Exception ex)
        {
            Logger.Error($"GetReportStatus: Error: {ex.Message}", ex);
            return StatusCode(500, new { message = "An error occurred.", error = ex.Message });
        }
    }

    /// <summary>
    /// Tracks report opens from HTML views
    /// Called by JavaScript in the generated HTML report
    /// 
    /// POST /api/reports/track-open
    /// 
    /// Body:
    /// {
    ///   "reportName": "Q4 Sales Report",
    ///   "openedAt": "2024-06-30T12:34:56Z",
    ///   "userAgent": "Mozilla/5.0..."
    /// }
    /// 
    /// This endpoint does NOT require authorization to allow 
    /// anonymous tracking from public SAS URLs
    /// </summary>
    [HttpPost]
    [Route("track-open")]
    [AllowAnonymous] // Allow tracking from public SAS URLs
    public async Task<IActionResult> TrackReportOpen([FromBody] ReportOpenTrackingData trackingData)
    {
        try
        {
            if (trackingData == null)
            {
                return BadRequest(new { message = "Tracking data is required." });
            }

            Logger.Info($"Report Open Tracked: '{trackingData.reportName}' at {trackingData.openedAt}");

            // TODO: Implement tracking storage
            // Store in database: ReportOpenTracking table
            // Fields: ReportName, OpenedAt, UserAgent, IpAddress, CreatedAt

            // For now, just log it
            return Ok(new
            {
                success = true,
                message = "Report open tracked successfully"
            });
        }
        catch (Exception ex)
        {
            Logger.Warn($"TrackReportOpen: Error: {ex.Message}");
            // Don't fail if tracking fails - it should be fire-and-forget
            return Ok(new
            {
                success = false,
                message = "Tracking failed but report view was successful"
            });
        }
    }
}

/// <summary>
/// DTO for report open tracking data from JavaScript
/// </summary>
public class ReportOpenTrackingData
{
    public string reportName { get; set; }
    public string openedAt { get; set; }
    public string userAgent { get; set; }
}

/// <summary>
/// Request DTO for generating a report from CSV content (string input)
/// 
/// Used by POST /api/reports/generate-from-string
/// 
/// Properties:
/// - DatasetId: GUID of the Report agent dataset (required)
/// - CsvContent: CSV content as a string (required)
///   Example: "Name,Amount,Date\nJohn,1000,2024-01-01\nJane,2000,2024-01-02"
/// - ContextArray: Dictionary of context variables (optional)
///   Used for template variable substitution in reports
///   Example: { "Year": "2024", "Department": "Sales" }
/// - ToEmails: Semicolon or comma-separated TO email addresses (optional)
///   Example: "user1@company.com;user2@company.com"
/// - CcEmails: Semicolon or comma-separated CC email addresses (optional)
///   Example: "manager@company.com"
/// - BccEmails: Semicolon or comma-separated BCC email addresses (optional)
///   Example: "archive@company.com"
/// - AddToMailchimp: Boolean flag to add all recipients to MailChimp list (default: false)
///   Example: true
/// </summary>
public class GenerateReportFromStringRequest
{
    /// <summary>
    /// GUID of the Report agent dataset
    /// </summary>
    public Guid DatasetId { get; set; }

    /// <summary>
    /// CSV content as a string
    /// Example: "Name,Amount,Date\nJohn,1000,2024-01-01\nJane,2000,2024-01-02"
    /// </summary>
    public string CsvContent { get; set; }

    /// <summary>
    /// Context variables for template substitution
    /// Example: { "Year": "2024", "Department": "Sales", "Region": "Northeast" }
    /// </summary>
    public Dictionary<string, string> ContextArray { get; set; }

    /// <summary>
    /// Semicolon or comma-separated TO email addresses
    /// Example: "user1@company.com;user2@company.com"
    /// </summary>
    public string ToEmails { get; set; }

    /// <summary>
    /// Semicolon or comma-separated CC email addresses
    /// Example: "manager@company.com"
    /// </summary>
    public string CcEmails { get; set; }

    /// <summary>
    /// Semicolon or comma-separated BCC email addresses
    /// Example: "archive@company.com"
    /// </summary>
    public string BccEmails { get; set; }

    /// <summary>
    /// Flag to add all recipients to MailChimp mailing list
    /// Default: false
    /// </summary>
    public bool AddToMailchimp { get; set; } = false;
}
