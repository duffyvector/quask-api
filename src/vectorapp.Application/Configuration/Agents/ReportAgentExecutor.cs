using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using System.Threading;
using Abp.BackgroundJobs;
using Abp.Dependency;
using Abp.Domain.Repositories;
using Abp.Net.Mail;
using Abp.UI;
using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using Microsoft.Extensions.Configuration;
using vectorapp.Configuration.Connections;
using vectorapp.Configuration.Dtos;
using vectorapp.Storage;

namespace vectorapp.Configuration.Agents;

/// <summary>
/// Report Agent Executor
/// Processes CSV data with context and generates HTML reports using AI, converts to PDF, and emails the result
/// </summary>
public class ReportAgentExecutor : vectorappAppServiceBase, IAgentExecutor
{
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly IRepository<EmailTemplate, Guid> _emailTemplateRepository;
    private readonly IRepository<Connection, Guid> _connectionRepository;
    private readonly IConfigurationRoot _appConfiguration;
    private readonly IBackgroundJobManager _backgroundJobManager;

    public ReportAgentExecutor(
        IRepository<Dataset, Guid> datasetRepository,
        IRepository<EmailTemplate, Guid> emailTemplateRepository,
        IRepository<Connection, Guid> connectionRepository,
        IAppConfigurationAccessor appConfigurationAccessor,
        IBackgroundJobManager backgroundJobManager)
    {
        _datasetRepository = datasetRepository;
        _emailTemplateRepository = emailTemplateRepository;
        _connectionRepository = connectionRepository;
        _appConfiguration = appConfigurationAccessor.Configuration;
        _backgroundJobManager = backgroundJobManager;
    }

    public bool CanExecute(string agentType)
    {
        return agentType == AgentTypeConsts.Report;
    }

    /// <summary>
    /// Public entry point - enqueues a background job for report generation
    /// The chatSessionId and images parameters are ignored for Report agents (not applicable)
    /// </summary>
    public async Task<AgentResponseDto> ExecuteAsync(Dataset dataset, string userPrompt, Guid? chatSessionId = null, List<ImageInputDto> images = null)
    {
        // Validate dataset
        if (dataset == null || dataset.AgentType != AgentTypeConsts.Report)
        {
            throw new UserFriendlyException("Invalid dataset or dataset is not configured for Report agent.");
        }

        Logger.Info($"Report Agent ExecuteAsync queuing background job for dataset '{dataset.Name}'");

        // For now, return immediate response indicating job was queued
        // In production, you'd track the job and allow the user to check status
        return new AgentResponseDto
        {
            Success = true,
            UserPrompt = userPrompt,
            AgentType = AgentTypeConsts.Report
        };
    }

    /// <summary>
    /// Executes report generation with CSV data and context
    /// This is called from the endpoint that receives the CSV file and context array
    /// </summary>
    public async Task<AgentResponseDto> ExecuteReportAsync(
        Guid datasetId,
        byte[] csvData,
        string csvFileName,
        Dictionary<string, string> contextArray,
        List<string> toEmails = null,
        List<string> ccEmails = null,
        List<string> bccEmails = null)
    {
        // Validate dataset
        var dataset = await _datasetRepository.FirstOrDefaultAsync(datasetId);
        if (dataset == null)
        {
            throw new UserFriendlyException("Dataset not found.");
        }

        if (dataset.AgentType != AgentTypeConsts.Report)
        {
            throw new UserFriendlyException("Dataset is not configured for Report agent.");
        }

        Logger.Info($"Report Agent ExecuteReportAsync for dataset '{dataset.Name}'");
        Logger.Info($"Email recipients - TO: {toEmails?.Count ?? 0}, CC: {ccEmails?.Count ?? 0}, BCC: {bccEmails?.Count ?? 0}");

        // Enqueue background job for report generation
        var jobId = await _backgroundJobManager.EnqueueAsync<ReportGenerationJob, ReportGenerationJobArgs>(
            new ReportGenerationJobArgs
            {
                DatasetId = datasetId,
                CsvData = csvData,
                CsvFileName = csvFileName,
                ContextArray = contextArray ?? new Dictionary<string, string>(),
                TenantId = AbpSession.TenantId,
                ToEmails = toEmails ?? new List<string>(),
                CcEmails = ccEmails ?? new List<string>(),
                BccEmails = bccEmails ?? new List<string>()
            }
        );

        Logger.Info($"Report generation job enqueued with ID: {jobId}");

        return new AgentResponseDto
        {
            Success = true,
            UserPrompt = $"Report for {csvFileName}",
            AgentType = AgentTypeConsts.Report
        };
    }

    /// <summary>
    /// Executes the actual report generation (called from background job)
    /// </summary>
    public async Task<string> GenerateReportAsync(
        Dataset dataset,
        byte[] csvData,
        Dictionary<string, string> contextArray,
        List<string> toEmails = null,
        List<string> ccEmails = null,
        List<string> bccEmails = null)
    {
        try
        {
            Logger.Info($"Starting report generation for dataset '{dataset.Name}'");
            Logger.Info($"Email recipients - TO: {toEmails?.Count ?? 0}, CC: {ccEmails?.Count ?? 0}, BCC: {bccEmails?.Count ?? 0}");

            // Step 1: Parse CSV data
            Logger.Info("Step 1: Parsing CSV data...");
            var csvContent = System.Text.Encoding.UTF8.GetString(csvData);
            var csvRecords = ParseCsvData(csvContent);

            if (csvRecords == null || csvRecords.Count == 0)
            {
                throw new UserFriendlyException("CSV file contains no data.");
            }

            Logger.Info($"Parsed {csvRecords.Count} records from CSV");

            if (!contextArray.ContainsKey("GeneratedDate"))
            {
                contextArray["GeneratedDate"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                Logger.Debug($"Added auto-generated 'GeneratedDate' = '{contextArray["GeneratedDate"]}'");
            }

            if (!contextArray.ContainsKey("Year"))
            {
                contextArray["Year"] = DateTime.Now.ToString("yyyy");
                Logger.Debug($"Added auto-generated 'GeneratedDate' = '{contextArray["Year"]}'");
            }

            // Step 2: Merge context into system prompt using Handlebars
            Logger.Info("Step 2: Merging context into system prompt...");
            var mergedSystemPrompt = MergeContextIntoPrompt(dataset.SystemPrompt, contextArray);

            Logger.Info($"System prompt merged with {contextArray?.Count ?? 0} context variables");

            // Step 3: Prepare data context for AI
            Logger.Info("Step 3: Preparing data context for AI...");
            var dataContext = BuildDataContext(csvRecords, contextArray);

            // Step 4: Call AI to generate HTML report
            Logger.Info("Step 4: Calling AI to generate HTML report...");
            var htmlReport = await GenerateHtmlReportAsync(mergedSystemPrompt, dataContext, dataset);
            //            var htmlReport = "Test";

            if (string.IsNullOrWhiteSpace(htmlReport))
            {
                throw new UserFriendlyException("AI returned empty HTML report.");
            }

            Logger.Info("HTML report generated successfully");

            // Step 5: Wrap report with header and footer
            Logger.Info("Step 5: Wrapping report with header and footer...");
            var wrappedHtmlReport = WrapReportWithHeaderAndFooter(htmlReport, dataset, contextArray);

            // Step 5b: Convert HTML to PDF (kept for future use but not called)
            Logger.Info("Step 5b: Skipping PDF conversion (feature disabled)...");

            // Step 5c: Upload HTML to blob storage for archival
            Logger.Info("Step 5c: Uploading HTML to blob storage with archive structure...");
            var htmlDownloadUrl = await UploadHtmlToBlobStorageAsync(wrappedHtmlReport, dataset, contextArray);
            Logger.Info($"HTML archived in blob storage. URL: {htmlDownloadUrl}");

            // Step 6: Email the HTML report
            Logger.Info("Step 6: Emailing report with HTML link...");
            await EmailReportAsync(dataset, null, htmlDownloadUrl, contextArray, toEmails, ccEmails, bccEmails);

            Logger.Info("Report generation completed successfully");

            return htmlReport;
        }
        catch (Exception ex)
        {
            Logger.Error($"Report generation failed: {ex.Message}", ex);
            throw;
        }
    }

    /// <summary>
    /// Parses CSV content and returns list of dictionaries
    /// </summary>
    private List<Dictionary<string, object>> ParseCsvData(string csvContent)
    {
        var records = new List<Dictionary<string, object>>();

        if (string.IsNullOrWhiteSpace(csvContent))
        {
            return records;
        }

        var lines = csvContent.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

        if (lines.Length < 2)
        {
            return records; // No data rows
        }

        // Parse header
        var headers = ParseCsvLine(lines[0]);

        // Parse data rows
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
            {
                continue;
            }

            var values = ParseCsvLine(lines[i]);
            var record = new Dictionary<string, object>();

            for (int j = 0; j < headers.Count; j++)
            {
                record[headers[j]] = j < values.Count ? values[j] : string.Empty;
            }

            records.Add(record);
        }

        return records;
    }

    /// <summary>
    /// Parses a single CSV line, handling quoted values
    /// </summary>
    private List<string> ParseCsvLine(string line)
    {
        var values = new List<string>();
        var currentValue = new System.Text.StringBuilder();
        var inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    // Escaped quote
                    currentValue.Append('"');
                    i++; // Skip next quote
                }
                else
                {
                    // Toggle quotes
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                // End of field
                values.Add(currentValue.ToString().Trim());
                currentValue.Clear();
            }
            else
            {
                currentValue.Append(c);
            }
        }

        // Add last value
        values.Add(currentValue.ToString().Trim());

        return values;
    }

    /// <summary>
    /// Merges context array into system prompt using simple string interpolation
    /// Replaces {{variable}} placeholders with values from context array
    /// Supports both {{key}} and {{ key }} formats
    /// </summary>
    private string MergeContextIntoPrompt(string template, Dictionary<string, string> context)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            return template;
        }

        if (context == null || context.Count == 0)
        {
            return template;
        }

        try
        {
            var result = template;
            foreach (var kvp in context)
            {
                // Replace {{variable}} with value (no spaces)
                var pattern1 = $"{{{{{kvp.Key}}}}}";
                if (result.Contains(pattern1))
                {
                    result = result.Replace(pattern1, kvp.Value ?? string.Empty);
                    Logger.Debug($"Replaced template variable {kvp.Key}");
                }

                // Also try {{ variable }} format (with spaces)
                var pattern2 = $"{{{{ {kvp.Key} }}}}";
                if (result.Contains(pattern2))
                {
                    result = result.Replace(pattern2, kvp.Value ?? string.Empty);
                    Logger.Debug($"Replaced template variable {kvp.Key} (with spaces)");
                }
            }
            return result;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Template variable substitution failed: {ex.Message}. Using original template.");
            return template;
        }
    }

    /// <summary>
    /// Builds data context string from CSV records only, optimized for token efficiency
    /// Context variables are NOT included here - they're handled by C# substitution
    /// This prevents Claude from seeing raw values and keeps variable substitution centralized in C#
    /// 
    /// Optimization: For large datasets, summarize instead of including every row
    /// </summary>
    private string BuildDataContext(List<Dictionary<string, object>> csvRecords, Dictionary<string, string> contextArray)
    {
        var sb = new System.Text.StringBuilder();

        sb.AppendLine("=== CSV DATA ===");
        sb.AppendLine($"Total Records: {csvRecords.Count}");
        sb.AppendLine();

        // If dataset is very large (>500 rows), provide summary + sample instead of full data
        // This prevents token explosion while preserving context
        if (csvRecords.Count > 500)
        {
            Logger.Info($"Large dataset ({csvRecords.Count} rows) - providing summary + sample instead of full data for token efficiency");

            // Show first 10 records as sample
            sb.AppendLine("SAMPLE (First 10 records):");
            var json = JsonSerializer.Serialize(csvRecords.Take(10).ToList(), new JsonSerializerOptions
            {
                WriteIndented = false  // Compact for token efficiency
            });
            sb.AppendLine(json);

            // Show last 5 records to show variation
            sb.AppendLine("\nSAMPLE (Last 5 records):");
            json = JsonSerializer.Serialize(csvRecords.TakeLast(5).ToList(), new JsonSerializerOptions
            {
                WriteIndented = false
            });
            sb.AppendLine(json);

            sb.AppendLine($"\n... ({csvRecords.Count - 15} more records not shown)");
            sb.AppendLine("\nNote: Full dataset provided for aggregation but samples shown above for context");
        }
        else
        {
            // Convert to JSON for AI (full dataset if reasonably sized)
            var json = JsonSerializer.Serialize(csvRecords, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            sb.AppendLine(json);
        }

        sb.AppendLine("=== END CSV DATA ===");

        return sb.ToString();
    }

    /// <summary>
    /// Escapes header/footer text for safe use in CSS @page rule content property
    /// Removes special characters and ensures text is CSS-safe
    /// </summary>
    private string EscapeForCss(string text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        // Remove or escape problematic characters
        return System.Text.RegularExpressions.Regex.Replace(text, @"[""'\r\n]", " ")
            .Replace("\\", "\\\\")
            .Trim();
    }

    /// <summary>
    /// Calls AI to generate HTML report with integrated headers and footers
    /// Uses AIModel from Dataset configuration
    /// 
    /// Important: Variable substitution is handled by C#, not by Claude:
    /// - Claude receives template variables like {{Region}}, {{Store}} in the prompt
    /// - Claude outputs the template variables as-is
    /// - C# substitutes the actual values after Claude generates the HTML
    /// 
    /// Pass headers/footers to Claude for clean integration:
    /// - Claude handles all styling and layout
    /// - Avoids CSS conflicts between AI output and wrapper code
    /// - Results in professional, properly formatted PDFs
    /// </summary>
    private async Task<string> GenerateHtmlReportAsync(string systemPrompt, string dataContext, Dataset dataset)
    {
        var apiKey = _appConfiguration["AI:Anthropic:ApiKey"];
        var endpointUrl = "https://api.anthropic.com/v1/messages";

        using var httpClient = new HttpClient();
        // Set infinite timeout on the client; enforce deadline via CancellationToken instead
        // so large Claude responses (complex reports) are never cut off by the socket-level timeout.
        httpClient.Timeout = Timeout.InfiniteTimeSpan;
        httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
        httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

        // Build header/footer prompt section for first/last page only
        var headerFooterPrompt = string.Empty;
        if (!string.IsNullOrWhiteSpace(dataset.ReportHeader) || !string.IsNullOrWhiteSpace(dataset.ReportFooter))
        {
            headerFooterPrompt = "\n\nHEADER AND FOOTER REQUIREMENTS - CRITICAL:\n";
            headerFooterPrompt += "IMPORTANT: Use standard CSS selectors, NOT @page pseudo-classes.\n";
            headerFooterPrompt += "You MUST create EXACTLY TWO separate elements:\n";
            headerFooterPrompt += "1. A <header id=\"page-header\"> element that ONLY appears on the FIRST PAGE\n";
            headerFooterPrompt += "2. A <footer id=\"page-footer\"> element that ONLY appears on the LAST PAGE\n\n";

            headerFooterPrompt += "HEADER ELEMENT (First Page Only):\n";
            headerFooterPrompt += "- Create <header id=\"page-header\"> element at the very start of <body>\n";
            headerFooterPrompt += "- Style it with margin: 0; padding: 20px; border-bottom: 1px solid #000;\n";
            headerFooterPrompt += "- Add page-break-after: always; to force a page break after the header\n";

            if (!string.IsNullOrWhiteSpace(dataset.ReportHeader))
            {
                headerFooterPrompt += $"- Insert this EXACT HTML inside the header element:\n{dataset.ReportHeader}\n";
            }

            headerFooterPrompt += "\nFOOTER ELEMENT (Last Page Only):\n";
            headerFooterPrompt += "- Create <footer id=\"page-footer\"> element at the VERY END of <body>, after ALL main content\n";
            headerFooterPrompt += "- Style it with margin: 0; padding: 20px; border-top: 1px solid #000; text-align: center;\n";
            headerFooterPrompt += "- Add page-break-before: always; to force a page break before the footer\n";

            if (!string.IsNullOrWhiteSpace(dataset.ReportFooter))
            {
                headerFooterPrompt += $"- Insert this EXACT HTML inside the footer element:\n{dataset.ReportFooter}\n";
            }

            headerFooterPrompt += "\nIMPORTANT CSS STRUCTURE:\n";
            headerFooterPrompt += "- Do NOT use @page :first, @page :last, or @page :not() rules\n";
            headerFooterPrompt += "- These pseudo-classes don't work reliably in PDF converters\n";
            headerFooterPrompt += "- Instead, place the footer at the end of the body content\n";
            headerFooterPrompt += "- Use page-break-after: always on header and page-break-before: always on footer\n";
            headerFooterPrompt += "- The footer will automatically appear on the last page because it's at the end\n";
        }

        var fullPrompt = $@"You are an HTML report generator. Generate a professional HTML report document optimized for PDF printing with proper page breaks and pagination.

{systemPrompt}

CSV DATA TO INCLUDE IN REPORT:
{dataContext}

{headerFooterPrompt}

REQUIRED HTML STRUCTURE:
<!DOCTYPE html>
<html>
  <head>
    <title>Report Title</title>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <style>
      /* ALL CSS HERE - multi-line, NOT minified */
    </style>
  </head>
  <body>
    <!-- HEADER FIRST (appears on page 1) -->
    <header id=""page-header"">
      <!-- Header content with logo and company info -->
    </header>
    
    <!-- MAIN CONTENT (pages 2+) -->
    <main id=""report-content"">
      <!-- All report content, tables, sections here -->
    </main>
    
    <!-- FOOTER LAST (appears on final page only) -->
    <footer id=""page-footer"">
      <!-- Footer content with copyright and date -->
    </footer>
  </body>
</html>

CRITICAL CSS REQUIREMENTS:
- Set box-sizing: border-box on ALL elements using universal selector (asterisk)
- Set margin: 0 and padding: 0 on html and body elements
- Header (id=""page-header"") must have page-break-after: always
- Footer (id=""page-footer"") must have page-break-before: always
- Main content (id=""report-content"") should have padding: 20px and box-sizing: border-box
- Do NOT use at-page pseudo-classes (at-page :first, at-page :last, at-page :not())
- These pseudo-classes do not work reliably in PDF converters like Puppeteer
- The page breaks created by page-break-after and page-break-before ensure proper placement
- Header appears on page 1, content on pages 2-N, footer on the final page
- Use page-break-inside: avoid on important sections to prevent breaking them across pages

OUTPUT REQUIREMENTS:
- Start with <!DOCTYPE html>
- End with </html>
- Include <header> element first if header content provided (will ONLY show on page 1)
- Include <main> element with all report content 
- Include <footer> element last if footer content provided (will ONLY show on last page)
- Do NOT create extra divs or containers - use semantic HTML
- All styling in <style> tag in <head>
- Include template variables like {{{{Variable}}}} as-is - C# will replace them
- NO explanations, NO code blocks, ONLY the complete HTML document
- Include Google Analytics tracking script in <head> if configured
";
        var modelName = !string.IsNullOrWhiteSpace(dataset.AIModel)
            ? dataset.AIModel
            : "claude-haiku-4-5-20251001";

        // Calculate available tokens for output
        // Rough estimate: 1 token ≈ 4 characters
        var promptTokenEstimate = (int)Math.Ceiling(fullPrompt.Length / 4.0);

        // For Claude models:
        // - claude-3-5-sonnet: 200k context window, reserve output for HTML
        // - claude-3-opus: 200k context window, reserve output for HTML  
        // - claude-3-haiku: 200k context window, reserve output for HTML
        // We need enough tokens for:
        // - Prompt (we estimated)
        // - HTML output (large HTML can be 50-100k tokens)
        // Strategy: Reserve 90k tokens for output, use rest for prompt
        var contextWindow = 200000;  // All Claude 3.x models
        var reservedForOutput = 90000;  // Conservative - allow large HTML reports
        var maxOutputTokens = Math.Min(reservedForOutput, contextWindow - promptTokenEstimate - 1000);

        // Ensure minimum output (at least 8k for HTML structure)
        maxOutputTokens = Math.Max(8000, maxOutputTokens);

        Logger.Info($"Token calculation: Prompt≈{promptTokenEstimate}, Reserved Output={reservedForOutput}, Final max_tokens={maxOutputTokens}");

        var requestPayload = new
        {
            model = modelName,
            max_tokens = maxOutputTokens,  // Dynamic based on prompt size
            messages = new[] { new { role = "user", content = fullPrompt } }
        };

        Logger.Info($"Calling AI with model: {modelName}, max_tokens: {maxOutputTokens}");
        if (!string.IsNullOrWhiteSpace(headerFooterPrompt))
        {
            Logger.Info("Including header/footer formatting requirements in AI prompt");
        }

        var response = await httpClient.PostAsJsonAsync(endpointUrl, requestPayload, new CancellationTokenSource(TimeSpan.FromMinutes(30)).Token);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new UserFriendlyException($"AI API call failed: {response.StatusCode} - {responseContent}");
        }

        var anthropicResponse = JsonSerializer.Deserialize<AnthropicApiResponse>(responseContent);

        // Handle case where content array might have multiple items or null elements
        // Combine all text content from all content blocks
        var htmlResult = string.Empty;

        if (anthropicResponse?.content != null && anthropicResponse.content.Length > 0)
        {
            var textBlocks = anthropicResponse.content
                .Where(c => c != null && !string.IsNullOrWhiteSpace(c.text))
                .Select(c => c.text)
                .ToList();

            if (textBlocks.Count > 0)
            {
                // Join multiple content blocks if present (rare but possible for long responses)
                htmlResult = string.Join("\n", textBlocks);

                if (textBlocks.Count > 1)
                {
                    Logger.Info($"AI response contained {textBlocks.Count} content blocks - combined into single output");
                }
            }
        }

        if (string.IsNullOrWhiteSpace(htmlResult))
        {
            Logger.Error("AI response content is empty or contains no text blocks");
            throw new UserFriendlyException("AI returned empty HTML report. Response may have been truncated or invalid.");
        }

        // Check for signs of truncation
        var truncationIndicators = new[]
        {
            !htmlResult.Contains("</html>"),
            !htmlResult.Contains("</body>"),
            htmlResult.EndsWith("..."),
            htmlResult.EndsWith("--"),
            htmlResult.Length > 99999  // Very large suggests truncation risk
        };

        if (truncationIndicators.Any(x => x))
        {
            Logger.Warn($"HTML report may be truncated - missing closing tags or ends abruptly");
            Logger.Warn($"HTML size: {htmlResult.Length} bytes");
            Logger.Warn($"Missing </html>: {!htmlResult.Contains("</html>")}, Missing </body>: {!htmlResult.Contains("</body>")}");

            // Add closing tags if missing to try to salvage the report
            if (!htmlResult.Contains("</body>"))
            {
                htmlResult += "\n</body>";
                Logger.Info("Added missing </body> tag");
            }
            if (!htmlResult.Contains("</html>"))
            {
                htmlResult += "\n</html>";
                Logger.Info("Added missing </html> tag");
            }
        }

        Logger.Info($"AI generated HTML report ({htmlResult.Length} bytes)");
        Logger.Info("HTML contains template variables - C# will substitute actual values");

        return htmlResult;
    }

    /// <summary>
    /// Injects Google Analytics and custom tracking into the generated HTML
    /// </summary>
    private string InjectTrackingCode(string htmlContent, Dataset dataset)
    {
        try
        {
            Logger.Info("Injecting tracking code into HTML...");

            // Don't track if disabled or no configuration
            if (string.IsNullOrWhiteSpace(dataset.AIModel) || htmlContent.Contains("<!-- TRACKING_DISABLED -->"))
            {
                Logger.Info("Tracking disabled or no configuration found");
                return htmlContent;
            }

            var trackingScript = @"
<!-- Report Tracking Code -->
<script>
(function() {
  // Track page view
  var trackingData = {
    reportName: document.title,
    openedAt: new Date().toISOString(),
    userAgent: navigator.userAgent
  };
  
  // Send tracking event (implement your own endpoint)
  if (window.fetch) {
    fetch('/api/reports/track-open', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(trackingData)
    }).catch(function(e) { 
      console.log('Tracking failed (expected)', e); 
    });
  }
  
  // Store in localStorage for reference
  var reportKey = 'report_' + document.title;
  var opens = parseInt(localStorage.getItem(reportKey) || '0') + 1;
  localStorage.setItem(reportKey, opens);
  console.log('Report opened ' + opens + ' times');
})();
</script>";

            // Inject before closing </head> tag
            if (htmlContent.Contains("</head>"))
            {
                htmlContent = htmlContent.Replace("</head>", trackingScript + "\n</head>");
                Logger.Info("Tracking code injected successfully");
            }

            return htmlContent;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Failed to inject tracking code: {ex.Message}. Returning original HTML.");
            return htmlContent;
        }
    }

    /// <summary>
    /// Performs final variable substitution on the AI-generated HTML
    /// 
    /// This is the PRIMARY location where all variable substitution happens:
    /// - Claude outputs template variables like {{Region}}, {{Store}} as-is
    /// - This method replaces them with actual values from the context array
    /// - Ensures consistent variable substitution across the entire document
    /// 
    /// Key points:
    /// 1. Claude's HTML includes headers/footers with proper CSS
    /// 2. Headers/footers may also contain template variables that need substitution
    /// 3. All {{variable}} placeholders are replaced with actual values
    /// 4. This happens after PDF styling is complete, ensuring consistency
    /// </summary>
    private string WrapReportWithHeaderAndFooter(string htmlReport, Dataset dataset, Dictionary<string, string> contextArray)
    {
        try
        {
            Logger.Info("Performing final variable substitution on generated HTML...");

            var result = htmlReport;

            // Merge context variables into the HTML
            if (contextArray != null && contextArray.Count > 0)
            {
                Logger.Info($"Substituting {contextArray.Count} context variables into HTML...");

                foreach (var kvp in contextArray)
                {
                    // Replace {{variable}} with value (no spaces)
                    var pattern1 = $"{{{{{kvp.Key}}}}}";
                    var count1 = 0;
                    while (result.Contains(pattern1))
                    {
                        result = result.Replace(pattern1, kvp.Value ?? string.Empty, StringComparison.Ordinal);
                        count1++;
                    }

                    // Also try {{ variable }} format (with spaces)
                    var pattern2 = $"{{{{ {kvp.Key} }}}}";
                    var count2 = 0;
                    while (result.Contains(pattern2))
                    {
                        result = result.Replace(pattern2, kvp.Value ?? string.Empty, StringComparison.Ordinal);
                        count2++;
                    }

                    if (count1 > 0 || count2 > 0)
                    {
                        Logger.Info($"Substituted '{kvp.Key}' = '{kvp.Value}' ({count1 + count2} occurrences)");
                    }
                }

                Logger.Info($"Variable substitution complete");
            }

            Logger.Info("No context variables to substitute");

            // Inject tracking code into HTML
            Logger.Info("Injecting tracking code...");
            result = InjectTrackingCode(result, dataset);

            return result;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Error during variable substitution: {ex.Message}. Using original report.");
            return htmlReport;
        }
    }

    /// <summary>
    /// Converts HTML to PDF using PuppeteerSharp
    /// PuppeteerSharp is a headless Chrome/Chromium library that reliably converts HTML to PDF
    /// 
    /// Key settings for print-ready headers/footers:
    /// - PrintBackground: true (renders header/footer backgrounds)
    /// - Scale: 1.0 (consistent scaling)
    /// - DisplayHeaderFooter: false (we use CSS @page rules instead)
    /// 
    /// This method:
    /// 1. Launches a headless browser instance
    /// 2. Navigates to a data URL containing the HTML
    /// 3. Generates a PDF with proper formatting and margins
    /// 4. Returns the PDF bytes
    /// </summary>
    private async Task<byte[]> ConvertHtmlToPdfAsync(string htmlContent)
    {
        try
        {
            Logger.Info("Converting HTML to PDF using PuppeteerSharp...");

            // Encode HTML to Base64 for data URL
            var htmlBytes = System.Text.Encoding.UTF8.GetBytes(htmlContent);
            var base64Html = Convert.ToBase64String(htmlBytes);
            var dataUrl = $"data:text/html;base64,{base64Html}";

            Logger.Info($"HTML encoded to data URL ({htmlBytes.Length} bytes)");

            // Fetch and launch browser
            var browserFetcher = new PuppeteerSharp.BrowserFetcher();
            await browserFetcher.DownloadAsync();

            var browser = await PuppeteerSharp.Puppeteer.LaunchAsync(new PuppeteerSharp.LaunchOptions
            {
                Headless = true,
                Args = new[] { "--no-sandbox", "--disable-setuid-sandbox" }
            });

            try
            {
                using (var page = await browser.NewPageAsync())
                {
                    // Set viewport for consistent sizing
                    await page.SetViewportAsync(new PuppeteerSharp.ViewPortOptions
                    {
                        Width = 1200,
                        Height = 1600
                    });

                    Logger.Info("Navigating to HTML content...");

                    // Navigate to the HTML content with longer timeout for large reports
                    await page.GoToAsync(dataUrl, new PuppeteerSharp.NavigationOptions
                    {
                        WaitUntil = new[] { PuppeteerSharp.WaitUntilNavigation.Networkidle0 },
                        Timeout = 60000 // 60 second timeout for large reports
                    });

                    Logger.Info("Generating PDF with PrintBackground enabled and optimized settings...");

                    // Generate PDF with proper settings for headers/footers
                    // The HTML's CSS handles header/footer positioning and page breaks
                    var pdfOptions = new PuppeteerSharp.PdfOptions
                    {
                        PrintBackground = true,     // CRITICAL: renders background colors, images, and CSS @page rules
                        Scale = 1m,                  // Consistent scaling (1.0 = 96 DPI)
                        DisplayHeaderFooter = false  // We use CSS @page rules instead of Puppeteer's built-in
                    };

                    var pdfBytes = await page.PdfDataAsync(pdfOptions);

                    Logger.Info($"PDF generated successfully ({pdfBytes.Length} bytes) with CSS-based headers/footers");

                    if (pdfBytes.Length == 0)
                    {
                        throw new UserFriendlyException("PDF generation resulted in empty file");
                    }

                    return pdfBytes;
                }
            }
            finally
            {
                await browser.CloseAsync();
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"PDF conversion failed: {ex.Message}", ex);
            throw new UserFriendlyException("Failed to convert HTML to PDF.");
        }
    }

    /// <summary>
    /// Emails the report with HTML download link
    /// Loads EmailTemplate from database and merges context variables into subject and body
    /// HTML is uploaded to Azure Blob Storage and a SAS URL is sent via email
    /// Note: PDF support is available via ConvertHtmlToPdfAsync and UploadPdfToBlobStorageAsync but not currently used
    /// </summary>
    private async Task<bool> EmailReportAsync(
        Dataset dataset,
        byte[] pdfData,
        string htmlDownloadUrl,
        Dictionary<string, string> contextArray,
        List<string> toEmails = null,
        List<string> ccEmails = null,
        List<string> bccEmails = null)
    {
        try
        {
            Logger.Info("Preparing to send report email with HTML link...");

            // Load EmailTemplate if configured
            string emailSubject = "Your Report";
            string emailBody = "<p>Please see the report below.</p>";
            EmailTemplate emailTemplate = null;

            if (dataset.EmailTemplateId.HasValue)
            {
                emailTemplate = await _emailTemplateRepository.FirstOrDefaultAsync(dataset.EmailTemplateId.Value);
                if (emailTemplate != null)
                {
                    emailSubject = emailTemplate.Subject;
                    // Use HTML field, fall back to JSON if HTML not available
                    emailBody = emailTemplate.Html;

                    var htmlBody = emailBody.Replace("\r\n", "<br />").Replace("\n", "<br />").Replace("\r", "<br />");
                    emailBody = $"<p>{htmlBody}</p>";

                    Logger.Info($"Loaded email template: {emailTemplate.Name}");
                }
                else
                {
                    Logger.Warn($"Email template not found for ID: {dataset.EmailTemplateId}");
                }
            }
            else
            {
                Logger.Warn("No email template configured for dataset. Using defaults.");
            }

            // Merge context variables into subject and body
            if (contextArray != null && contextArray.Count > 0)
            {
                Logger.Info($"Merging {contextArray.Count} context variables into email subject and body...");

                foreach (var kvp in contextArray)
                {
                    // Replace {{variable}} format (no spaces)
                    var pattern1 = $"{{{{{kvp.Key}}}}}";
                    emailSubject = emailSubject.Replace(pattern1, kvp.Value ?? string.Empty);
                    emailBody = emailBody.Replace(pattern1, kvp.Value ?? string.Empty);

                    // Replace {{ variable }} format (with spaces)
                    var pattern2 = $"{{{{ {kvp.Key} }}}}";
                    emailSubject = emailSubject.Replace(pattern2, kvp.Value ?? string.Empty);
                    emailBody = emailBody.Replace(pattern2, kvp.Value ?? string.Empty);
                }

                Logger.Info("Context variables merged into email subject and body");
            }

            // Build consolidated recipient list (don't mix TO, CC, BCC - send to all as TO)
            var finalRecipients = new List<string>();

            // Add all recipients (TO, CC, BCC) to the main recipient list
            if (toEmails != null && toEmails.Count > 0)
            {
                finalRecipients.AddRange(toEmails);
                Logger.Info($"Added {toEmails.Count} TO recipient(s)");
            }

            if (ccEmails != null && ccEmails.Count > 0)
            {
                finalRecipients.AddRange(ccEmails);
                Logger.Info($"Added {ccEmails.Count} CC recipient(s)");
            }

            if (bccEmails != null && bccEmails.Count > 0)
            {
                finalRecipients.AddRange(bccEmails);
                Logger.Info($"Added {bccEmails.Count} BCC recipient(s)");
            }

            // Add template's configured recipients if no custom recipients provided
            if (finalRecipients.Count == 0 && emailTemplate != null && !string.IsNullOrWhiteSpace(emailTemplate.Cc))
            {
                var templateRecipients = emailTemplate.Cc.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(e => e.Trim())
                    .ToList();
                finalRecipients.AddRange(templateRecipients);
                Logger.Info($"Added {templateRecipients.Count} template-configured recipient(s)");
            }

            // Remove duplicates
            finalRecipients = finalRecipients.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            // Check that we have at least some recipients
            if (finalRecipients.Count == 0)
            {
                Logger.Warn("No email recipients configured in template or request");
                return false;
            }

            Logger.Info($"Final recipient list: {string.Join(", ", finalRecipients)}");

            /**
            var pdfFileName = !string.IsNullOrWhiteSpace(dataset.ReportFilename)
                ? $"{dataset.ReportFilename}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.pdf"
                : $"Report_{DateTime.UtcNow:yyyyMMdd_HHmms}.pdf";

            if (contextArray != null && contextArray.Count > 0)
            {
                foreach (var kvp in contextArray)
                {
                    pdfFileName = pdfFileName.Replace($"{{{{{kvp.Key}}}}}", kvp.Value ?? string.Empty);
                    pdfFileName = pdfFileName.Replace($"{{{{ {kvp.Key} }}}}", kvp.Value ?? string.Empty);
                }
            }
            **/
            // Note: PDF generation and upload disabled - pdfData parameter ignored
            // To re-enable PDF: Uncomment ConvertHtmlToPdfAsync and UploadPdfToBlobStorageAsync calls in GenerateReportAsync
            Logger.Info("HTML download URL ready for email distribution");

            // Add download link to email body (HTML only)
            var downloadLinksHtml = $@"
<hr />
<p><strong>Download Report:</strong></p>
<table style=""border-collapse: collapse; width: 100%;"">
  <tr>
    <td style=""padding: 10px; text-align: center; border: 1px solid #ddd;"">
      <a href=""{htmlDownloadUrl}"" style=""background-color: #28a745; color: white; padding: 12px 24px; text-decoration: none; border-radius: 5px; display: inline-block; font-weight: bold;"">🌐 Open Report</a>
      <p style=""margin-top: 8px; font-size: 12px; color: #666;"">View in browser</p>
    </td>
  </tr>
</table>
<p><small>Link expires in 30 days.</small></p>";

            emailBody += downloadLinksHtml;

            // Send email with link (no attachment)
            return await SendEmailWithLinkAsync(
                finalRecipients,
                emailSubject,
                emailBody
            );
        }
        catch (Exception ex)
        {
            Logger.Error($"Email sending failed: {ex.Message}", ex);
            throw new UserFriendlyException("Failed to email report.");
        }
    }

    /// <summary>
    /// Uploads HTML to Azure Blob Storage with dynamic archive path template and returns a SAS URL with 7-day expiry
    /// 
    /// Uses StorageConnectionId from Dataset to get Azure Blob Storage credentials, allowing flexible per-dataset 
    /// storage configurations. Falls back to appsettings if StorageConnectionId is not configured.
    /// 
    /// Archive Path Template (from Dataset.ArchivePathTemplate):
    /// - Supports context variable substitution: {{variableName}}
    /// - Default if not configured: "aireports/{{franchiseNumber}}/{{reportName}}/{{year}}/{{month}}"
    /// 
    /// Filename Format: {reportName}-{franchiseNumber}-{year}-{month}.html
    /// 
    /// Examples:
    /// Template: "aireports/{{franchiseNumber}}/{{reportName}}/{{year}}/{{month}}"
    /// Context: {franchiseNumber: "F001", reportName: "SalesReport", year: "2025", month: "06"}
    /// Result Path: /aireports/F001/SalesReport/2025/06/SalesReport-F001-2025-06.html
    /// 
    /// Custom Template: "reports/{{year}}/{{quarter}}/{{franchiseNumber}}/{{reportName}}"
    /// Context: {franchiseNumber: "F001", reportName: "Sales", year: "2025", quarter: "Q2"}
    /// Result Path: /reports/2025/Q2/F001/Sales-F001-2025-Q2.html
    /// </summary>
    private async Task<string> UploadHtmlToBlobStorageAsync(string htmlContent, Dataset dataset, Dictionary<string, string> contextArray = null)
    {
        try
        {
            Logger.Info("Uploading HTML to blob storage with dynamic archive path...");

            // Get Azure Blob Storage credentials
            string accountName;
            string accountKey;
            string containerName = "aireports";

            // If StorageConnectionId is configured, use it
            if (dataset.StorageConnectionId.HasValue)
            {
                Logger.Info($"Using StorageConnectionId: {dataset.StorageConnectionId}");

                var storageConnection = await _connectionRepository.FirstOrDefaultAsync(dataset.StorageConnectionId.Value);
                if (storageConnection == null)
                {
                    Logger.Error($"Storage connection not found: {dataset.StorageConnectionId}");
                    throw new UserFriendlyException($"Storage connection not found for ID: {dataset.StorageConnectionId}");
                }

                if (storageConnection.ConnectionType != "AzureBlobStorage")
                {
                    Logger.Error($"Invalid connection type. Expected 'AzureBlob', got: {storageConnection.ConnectionType}");
                    throw new UserFriendlyException($"Invalid storage connection type: {storageConnection.ConnectionType}");
                }

                // Parse Azure Blob Storage configuration from Connection JSON
                var blobConfig = ParseAzureBlobStorageConfiguration(storageConnection.Configuration);
                accountName = blobConfig.AccountName;
                accountKey = blobConfig.AccountKey;
                containerName = blobConfig.ContainerName ?? "aireports";

                Logger.Info($"Loaded storage config from connection: {storageConnection.Name}");
            }
            else
            {
                // Fall back to appsettings if StorageConnectionId is not configured
                Logger.Info("StorageConnectionId not configured, using appsettings");

                accountName = _appConfiguration["AzureBlob:AccountName"];
                accountKey = _appConfiguration["AzureBlob:AccountKey"];

                if (string.IsNullOrWhiteSpace(accountName) || string.IsNullOrWhiteSpace(accountKey))
                {
                    Logger.Error("Azure Blob Storage not configured in StorageConnectionId or appsettings");
                    throw new UserFriendlyException("Blob storage is not configured.");
                }
            }

            // Initialize context array with defaults if needed
            if (contextArray == null)
            {
                contextArray = new Dictionary<string, string>();
            }

            // Add auto-generated date variables if not provided
            var now = DateTime.UtcNow;
            if (!contextArray.ContainsKey("Year"))
                contextArray["Year"] = now.Year.ToString();
            if (!contextArray.ContainsKey("Month"))
                contextArray["Month"] = now.Month.ToString("D2");
            if (!contextArray.ContainsKey("ReportName"))
                contextArray["ReportName"] = dataset.Name;


            // Get archive path template or use default
            var archivePathTemplate = !string.IsNullOrWhiteSpace(dataset.ArchivePathTemplate)
                ? dataset.ArchivePathTemplate
                : "";
            var filename = SubstituteContextVariables(dataset.ReportFilename, contextArray);

            // Build archive folder path using template substitution
            var blobPath = SubstituteContextVariables(archivePathTemplate, contextArray);

            var htmlFileName = SubstituteContextVariables(filename, contextArray) + ".html";

            // Full blob path including filename
            var fullBlobPath = $"{blobPath}/{htmlFileName}";

            Logger.Info($"Archive path template: {archivePathTemplate}");
            Logger.Info($"Substituted path: {blobPath}");
            Logger.Info($"Filename: {htmlFileName}");
            Logger.Info($"Account: {accountName}, Container: {containerName}");
            Logger.Info($"Full blob path: {fullBlobPath}");

            // Create blob container client with diagnostic logging
            Logger.Info($"Creating blob container client for: https://{accountName}.blob.core.windows.net/{containerName}");
            Logger.Info($"Account key length: {accountKey?.Length ?? 0} characters");

            var containerClient = new BlobContainerClient(
                new Uri($"https://{accountName}.blob.core.windows.net/{containerName}"),
                new Azure.Storage.StorageSharedKeyCredential(accountName, accountKey)
            );

            // Ensure container exists
            Logger.Info("Ensuring container exists...");
            try
            {
                await containerClient.CreateIfNotExistsAsync();
                Logger.Info("Container ready");
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to access/create container: {ex.Message}", ex);
                throw new UserFriendlyException($"Failed to access blob storage container: {ex.Message}");
            }

            // Get blob client with full path
            var blobClient = containerClient.GetBlobClient(fullBlobPath);

            // Upload HTML with proper content type so it displays inline instead of downloading
            Logger.Info($"Uploading HTML blob: {fullBlobPath}");
            var htmlBytes = System.Text.Encoding.UTF8.GetBytes(htmlContent);
            Logger.Info($"HTML content size: {htmlBytes.Length} bytes");

            // Upload and set content type
            try
            {
                await blobClient.UploadAsync(new System.IO.MemoryStream(htmlBytes), overwrite: true);
                Logger.Info("Blob uploaded successfully");
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to upload blob: {ex.Message}", ex);
                throw new UserFriendlyException($"Failed to upload HTML to blob storage: {ex.Message}");
            }

            // Set the Content-Type header to text/html so the file displays inline instead of downloading
            try
            {
                await blobClient.SetHttpHeadersAsync(new Azure.Storage.Blobs.Models.BlobHttpHeaders
                {
                    ContentType = "text/html",
                    CacheControl = "public, max-age=31536000" // Cache for 1 year (immutable archive)
                });
                Logger.Info("Content-Type header set successfully");
            }
            catch (Exception ex)
            {
                Logger.Warn($"Failed to set content type: {ex.Message}");
            }

            Logger.Info($"HTML blob uploaded successfully to archive: {fullBlobPath}");

            // Generate SAS URL with 30-day expiry for email delivery
            Logger.Info("Generating SAS URL...");
            Uri sasUri;
            try
            {
                sasUri = blobClient.GenerateSasUri(
                    BlobSasPermissions.Read,
                    DateTimeOffset.UtcNow.AddDays(30)
                );
                Logger.Info($"SAS URL generated successfully");
                Logger.Info($"SAS URL: {sasUri}");
            }
            catch (Exception ex)
            {
                Logger.Error($"Failed to generate SAS URL: {ex.Message}", ex);
                throw new UserFriendlyException($"Failed to generate download link: {ex.Message}");
            }

            Logger.Info($"Archive structure: /{fullBlobPath}");

            return sasUri.ToString();
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to upload HTML to blob storage: {ex.Message}", ex);
            throw new UserFriendlyException("Failed to upload HTML to storage.");
        }
    }

    /// <summary>
    /// Parses Azure Blob Storage configuration from Connection JSON
    /// Expected format: AzureBlobStorageConnectionConfig JSON
    /// Account key must be used as-is (already in correct base64 format)
    /// </summary>
    private AzureBlobStorageConnectionConfig ParseAzureBlobStorageConfiguration(string configJson)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(configJson))
            {
                throw new UserFriendlyException("Storage connection configuration is empty.");
            }

            var config = JsonSerializer.Deserialize<AzureBlobStorageConnectionConfig>(configJson);

            if (config == null)
            {
                throw new UserFriendlyException("Failed to parse storage connection configuration.");
            }

            // Validate required fields
            var errors = config.Validate();
            if (errors.Count > 0)
            {
                Logger.Error($"Storage configuration validation errors: {string.Join(", ", errors)}");
                throw new UserFriendlyException($"Storage configuration invalid: {string.Join(", ", errors)}");
            }

            // Trim whitespace from account key in case it was stored with extra spaces
            config.AccountKey = config.AccountKey?.Trim();

            Logger.Debug($"Loaded storage config - Account: {config.AccountName}, Key length: {config.AccountKey?.Length ?? 0}");

            return config;
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to parse Azure Blob Storage configuration: {ex.Message}", ex);
            throw new UserFriendlyException("Failed to parse storage connection configuration.");
        }
    }

    /// <summary>
    /// Substitutes context variables in a template string.
    /// Replaces {{variableName}} with values from contextArray.
    /// Supports both {{key}} and {{ key }} formats.
    /// </summary>
    private string SubstituteContextVariables(string template, Dictionary<string, string> contextArray)
    {
        if (string.IsNullOrWhiteSpace(template) || contextArray == null || contextArray.Count == 0)
        {
            return template;
        }

        try
        {
            var result = template;
            foreach (var kvp in contextArray)
            {
                // Replace {{variable}} with value (no spaces)
                var pattern1 = $"{{{{{kvp.Key}}}}}";
                if (result.Contains(pattern1))
                {
                    result = result.Replace(pattern1, kvp.Value ?? string.Empty);
                    Logger.Debug($"Substituted path variable {kvp.Key} = {kvp.Value}");
                }

                // Also try {{ variable }} format (with spaces)
                var pattern2 = $"{{{{ {kvp.Key} }}}}";
                if (result.Contains(pattern2))
                {
                    result = result.Replace(pattern2, kvp.Value ?? string.Empty);
                    Logger.Debug($"Substituted path variable {kvp.Key} (with spaces) = {kvp.Value}");
                }
            }
            return result;
        }
        catch (Exception ex)
        {
            Logger.Warn($"Template variable substitution failed: {ex.Message}. Using original template.");
            return template;
        }
    }

    /// <summary>
    /// Uploads PDF to Azure Blob Storage and returns a SAS URL with 7-day expiry
    /// Uses StorageConnectionId from Dataset if configured, otherwise falls back to appsettings
    /// </summary>
    private async Task<string> UploadPdfToBlobStorageAsync(byte[] pdfData, string fileName, Dataset dataset = null)
    {
        try
        {
            Logger.Info($"Uploading PDF to blob storage: {fileName}");

            // Get Azure Blob Storage credentials
            string accountName;
            string accountKey;
            string containerName = "reports";

            // If Dataset and StorageConnectionId is configured, use it
            if (dataset?.StorageConnectionId.HasValue == true)
            {
                Logger.Info($"Using StorageConnectionId: {dataset.StorageConnectionId}");

                var storageConnection = await _connectionRepository.FirstOrDefaultAsync(dataset.StorageConnectionId.Value);
                if (storageConnection == null)
                {
                    Logger.Error($"Storage connection not found: {dataset.StorageConnectionId}");
                    throw new UserFriendlyException($"Storage connection not found for ID: {dataset.StorageConnectionId}");
                }

                if (storageConnection.ConnectionType != "AzureBlobStorage")
                {
                    Logger.Error($"Invalid connection type. Expected 'AzureBlob', got: {storageConnection.ConnectionType}");
                    throw new UserFriendlyException($"Invalid storage connection type: {storageConnection.ConnectionType}");
                }

                // Parse Azure Blob Storage configuration from Connection JSON
                var blobConfig = ParseAzureBlobStorageConfiguration(storageConnection.Configuration);
                accountName = blobConfig.AccountName;
                accountKey = blobConfig.AccountKey;
                containerName = blobConfig.ContainerName ?? "reports";

                Logger.Info($"Loaded storage config from connection: {storageConnection.Name}");
            }
            else
            {
                // Fall back to appsettings
                Logger.Info("StorageConnectionId not configured, using appsettings");

                accountName = _appConfiguration["AzureBlob:AccountName"];
                accountKey = _appConfiguration["AzureBlob:AccountKey"];

                if (string.IsNullOrWhiteSpace(accountName) || string.IsNullOrWhiteSpace(accountKey))
                {
                    Logger.Error("Azure Blob Storage not configured in StorageConnectionId or appsettings");
                    throw new UserFriendlyException("Blob storage is not configured.");
                }
            }

            // Create blob container client
            var containerClient = new BlobContainerClient(
                new Uri($"https://{accountName}.blob.core.windows.net/{containerName}"),
                new Azure.Storage.StorageSharedKeyCredential(accountName, accountKey)
            );

            // Ensure container exists
            await containerClient.CreateIfNotExistsAsync();

            // Get blob client
            var blobClient = containerClient.GetBlobClient(fileName);

            // Upload PDF
            Logger.Info($"Uploading blob: {fileName}");
            await blobClient.UploadAsync(
                new System.IO.MemoryStream(pdfData),
                overwrite: true
            );

            Logger.Info($"Blob uploaded successfully: {fileName}");

            // Generate SAS URL with 7-day expiry
            var sasUri = blobClient.GenerateSasUri(
                BlobSasPermissions.Read,
                DateTimeOffset.UtcNow.AddDays(7)
            );

            Logger.Info($"SAS URL generated with 7-day expiry");

            return sasUri.ToString();
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to upload PDF to blob storage: {ex.Message}", ex);
            throw new UserFriendlyException("Failed to upload report to storage.");
        }
    }

    /// <summary>
    /// Sends email with download link using Mandrill API
    /// Mandrill is more reliable than SMTP for transactional emails
    /// </summary>
    private async Task<bool> SendEmailWithLinkAsync(
        List<string> recipients,
        string subject,
        string body)
    {
        try
        {
            Logger.Info($"Sending email with download link via Mandrill API...");

            // Get Mandrill API key from configuration
            var mandrillApiKey = _appConfiguration["Email:Mandrill:ApiKey"];
            if (string.IsNullOrWhiteSpace(mandrillApiKey))
            {
                Logger.Error("Mandrill API key not configured in Email:Mandrill:ApiKey");
                return false;
            }

            // Get from address configuration
            var fromAddress = _appConfiguration["Email:DefaultFromAddress"];
            var fromName = _appConfiguration["Email:DefaultFromDisplayName"] ?? "Report System";

            if (string.IsNullOrWhiteSpace(fromAddress))
            {
                Logger.Error("From address not configured in Email:DefaultFromAddress");
                return false;
            }

            // Build recipient list for Mandrill
            var toList = recipients.Select(email => new
            {
                email = email,
                type = "to"
            }).ToList();

            // Create Mandrill API request
            var mandrillRequest = new
            {
                key = mandrillApiKey,
                message = new
                {
                    html = body,
                    subject = subject,
                    from_email = fromAddress,
                    from_name = fromName,
                    to = toList,
                    track_opens = true,
                    track_clicks = true,
                    auto_text = true,
                    preserve_recipients = false
                }
            };

            Logger.Info($"Sending via Mandrill API to {recipients.Count} recipient(s)");

            // Send via Mandrill API
            using (var httpClient = new HttpClient())
            {
                var json = JsonSerializer.Serialize(mandrillRequest);
                var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

                var response = await httpClient.PostAsync(
                    "https://mandrillapp.com/api/1.0/messages/send",
                    content
                );

                var responseContent = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    Logger.Error($"Mandrill API error ({response.StatusCode}): {responseContent}");
                    return false;
                }

                Logger.Info($"Email sent successfully via Mandrill API to {recipients.Count} recipient(s)");
                return true;
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Email sending via Mandrill API failed: {ex.Message}", ex);
            throw;
        }
    }
}

