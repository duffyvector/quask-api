using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using Abp.UI;
using Microsoft.Extensions.Configuration;
using vectorapp.Configuration.Dtos;
using vectorapp.Storage;

namespace vectorapp.Configuration.Agents;

public class DashboardAgentExecutor : vectorappAppServiceBase, IAgentExecutor
{
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly IConfigurationRoot _appConfiguration;

    public DashboardAgentExecutor(
        IRepository<Dataset, Guid> datasetRepository,
        IAppConfigurationAccessor appConfigurationAccessor)
    {
        _datasetRepository = datasetRepository;
        _appConfiguration = appConfigurationAccessor.Configuration;
    }

    public bool CanExecute(string agentType)
    {
        return agentType == AgentTypeConsts.Dashboard;
    }

    /// <summary>
    /// Executes the agent. The chatSessionId and images parameters are ignored for Dashboard agents.
    /// </summary>
    public async Task<AgentResponseDto> ExecuteAsync(Dataset dataset, string userPrompt, Guid? chatSessionId = null, List<ImageInputDto> images = null)
    {
        return await ExecuteInternalAsync(dataset, userPrompt, null);
    }

    /// <summary>
    /// Builds a dashboard using the same pipeline, but includes executed SQL + row data from a prior SqlQuery run.
    /// </summary>
    public async Task<AgentResponseDto> ExecuteWithSqlContextAsync(
        Dataset dataset,
        string userPrompt,
        SqlQueryAgentResponseDto sqlContext)
    {
        if (sqlContext == null)
        {
            throw new UserFriendlyException("SQL context is required.");
        }

        return await ExecuteInternalAsync(dataset, userPrompt, sqlContext);
    }

    private async Task<AgentResponseDto> ExecuteInternalAsync(
        Dataset dataset,
        string userPrompt,
        SqlQueryAgentResponseDto sqlContext)
    {
        try
        {
            Logger.Info($"Starting dashboard generation for prompt: {userPrompt}");

            var dataAppendix = BuildSqlDataContextAppendix(sqlContext);

            // Step 1: Generate Dashboard Plan
            Logger.Info("Step 1: Generating dashboard plan...");
            var plan = await GenerateDashboardPlanAsync(dataset, userPrompt, dataAppendix);

            if (plan == null)
            {
                throw new UserFriendlyException("Dashboard plan generation returned null.");
            }

            if (string.IsNullOrEmpty(plan.DashboardName))
            {
                plan.DashboardName = "Custom Dashboard"; // Fallback name
            }

            // Step 2: Convert plan components to DTOs (no SQL generation needed)
            Logger.Info($"Step 2: Preparing {plan.Components?.Count ?? 0} dashboard components...");
            var components = plan.Components.Select(c => new DashboardComponentDto
            {
                Type = c.Type,
                Title = c.Title,
                Position = new GridPosition
                {
                    Row = c.Position.Row,
                    Column = c.Position.Column,
                    Width = c.Position.Width
                },
                Configuration = new Dictionary<string, object>()
            }).ToList();

            // Step 3: Generate self-contained HTML with embedded data
            Logger.Info("Step 3: Generating self-contained dashboard HTML with embedded data...");
            var htmlContent = await GenerateDashboardHtmlAsync(plan, components, dataset, dataAppendix, sqlContext);

            if (string.IsNullOrWhiteSpace(htmlContent))
            {
                throw new UserFriendlyException("Dashboard HTML generation returned empty content.");
            }

            // Step 4: Create dashboard ID for storage
            var dashboardId = Guid.NewGuid();
            var previewUrl = $"/app/main/configuration/dashboard/preview"; // Angular route
            string dataEndpoint = null; // No longer needed - data is embedded

            Logger.Info($"Dashboard generated successfully: {plan.DashboardName}");

            return new DashboardAgentResponseDto
            {
                Success = true,
                DashboardId = dashboardId,
                DashboardName = plan.DashboardName,
                HtmlContent = htmlContent,
                PreviewUrl = previewUrl,
                Components = components,
                DataEndpoint = dataEndpoint,
                UserPrompt = userPrompt
            };
        }
        catch (UserFriendlyException uex)
        {
            Logger.Warn($"User-friendly error in dashboard generation: {uex.Message}");
            return new DashboardAgentResponseDto
            {
                Success = false,
                ErrorMessage = uex.Message,
                UserPrompt = userPrompt
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"Dashboard Agent failed: {ex.Message}", ex);
            return new DashboardAgentResponseDto
            {
                Success = false,
                ErrorMessage = $"Dashboard generation failed: {ex.Message}",
                UserPrompt = userPrompt
            };
        }
    }

    private static string BuildSqlDataContextAppendix(SqlQueryAgentResponseDto sql)
    {
        if (sql == null)
        {
            return string.Empty;
        }

        var sb = new System.Text.StringBuilder();
        sb.AppendLine();
        sb.AppendLine("=== EXECUTED USER QUERY RESULT (authoritative; use for KPIs and charts) ===");
        sb.AppendLine($"SQL executed:");
        sb.AppendLine(sql.Sql);
        sb.AppendLine();
        sb.AppendLine($"Total rows: {sql.TotalRowCount:N0}");

        // If data was exported to CSV (too large for JSON)
        if (sql.IsExportedToCsv && !string.IsNullOrEmpty(sql.CsvFileUrl))
        {
            sb.AppendLine();
            sb.AppendLine($"?? IMPORTANT: Dataset is large ({sql.TotalRowCount:N0} rows) and was exported to CSV.");
            sb.AppendLine($"CSV File URL: {sql.CsvFileUrl}");
            sb.AppendLine();
            sb.AppendLine("NOTE: The CSV file is available for download but cannot be directly embedded in this prompt.");
            sb.AppendLine("Base your dashboard design on the SQL query structure and the known row count.");
            sb.AppendLine("The dashboard should fetch data via the API endpoint when it loads.");
        }
        else if (sql.Data != null && sql.Data.Count > 0)
        {
            // Include sample data for smaller result sets
            var maxRows = 500;
            var rows = sql.Data.Count > maxRows
                ? sql.Data.Take(maxRows).ToList()
                : sql.Data;

            var json = JsonSerializer.Serialize(rows, new JsonSerializerOptions
            {
                WriteIndented = false,
                MaxDepth = 10
            });

            sb.AppendLine();
            sb.AppendLine($"Dataset JSON (showing {rows.Count} of {sql.TotalRowCount} rows; column names match the result set):");
            sb.AppendLine(json);

            if (sql.Data.Count > maxRows)
            {
                sb.AppendLine();
                sb.AppendLine($"NOTE: Only showing first {maxRows} rows out of {sql.TotalRowCount:N0} total rows.");
            }
        }
        else
        {
            sb.AppendLine();
            sb.AppendLine("No data rows returned from the query.");
        }

        sb.AppendLine("=== END QUERY RESULT ===");
        sb.AppendLine();

        return sb.ToString();
    }

    private async Task<DashboardPlan> GenerateDashboardPlanAsync(Dataset dataset, string userPrompt, string dataAppendix)
    {
        var planningPrompt = $@"You are a Business Intelligence Dashboard Architect.

User Request: ""{userPrompt}""

Data Context:
{dataAppendix}

Your task:
1. Analyze the provided data (see above) to identify key metrics and KPIs
2. Determine appropriate visualizations (kpi-card, bar-chart, line-chart, pie-chart, table)
3. Suggest dashboard layout using a 12-column grid system
4. Define what data each component will display based on the ACTUAL data provided

IMPORTANT NOTES:
- The data is ALREADY provided above - use it to design the dashboard
- Look at the column names and values to determine what visualizations make sense
- For KPI cards: identify single aggregated values (totals, averages, counts)
- For charts: identify groupable fields (categories, regions, dates) and measurable values
- For tables: identify the most important columns to display

Respond in JSON format:
{{
  ""dashboardName"": ""...(descriptive name based on the data)..."",
  ""description"": ""...(brief description)..."",
  ""components"": [
    {{
      ""type"": ""kpi-card"",
      ""title"": ""Total Revenue"",
      ""dataRequirements"": ""Aggregate: SUM of 'Subtotal' column"",
      ""position"": {{""row"": 0, ""column"": 0, ""width"": 3}}
    }},
    {{
      ""type"": ""bar-chart"",
      ""title"": ""Revenue by Region"",
      ""dataRequirements"": ""Group by: 'Region' column, Measure: SUM of 'Subtotal' column"",
      ""position"": {{""row"": 1, ""column"": 0, ""width"": 6}}
    }},
    {{
      ""type"": ""table"",
      ""title"": ""Top 10 Stores"",
      ""dataRequirements"": ""Display: StoreName, Region, Subtotal columns, Sort by Subtotal DESC, Limit 10"",
      ""position"": {{""row"": 2, ""column"": 0, ""width"": 12}}
    }}
  ]
}}";

        try
        {
            var response = await CallClaudeAsync(dataset.AIEndPoint, planningPrompt);

            // Log the raw AI response for debugging
            Logger.Info($"Dashboard Plan AI Response (first 500 chars): {(response?.Length > 500 ? response.Substring(0, 500) : response)}");

            if (string.IsNullOrWhiteSpace(response))
            {
                throw new UserFriendlyException("AI returned empty response for dashboard plan.");
            }

            // Try to clean up the response (remove markdown code blocks if present)
            var cleanedResponse = response.Trim();
            if (cleanedResponse.StartsWith("```json"))
            {
                cleanedResponse = cleanedResponse.Substring(7); // Remove ```json
            }
            if (cleanedResponse.StartsWith("```"))
            {
                cleanedResponse = cleanedResponse.Substring(3); // Remove ```
            }
            if (cleanedResponse.EndsWith("```"))
            {
                cleanedResponse = cleanedResponse.Substring(0, cleanedResponse.Length - 3); // Remove trailing ```
            }
            cleanedResponse = cleanedResponse.Trim();

            var plan = JsonSerializer.Deserialize<DashboardPlan>(cleanedResponse, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                AllowTrailingCommas = true
            });

            if (plan == null)
            {
                throw new UserFriendlyException("Failed to deserialize dashboard plan from AI response.");
            }

            if (plan.Components == null || plan.Components.Count == 0)
            {
                Logger.Warn($"AI returned a plan with no components. Full response: {response}");
                throw new UserFriendlyException("AI generated a dashboard plan with no components. Please try rephrasing your request.");
            }

            Logger.Info($"Dashboard plan generated successfully with {plan.Components.Count} components.");
            return plan;
        }
        catch (JsonException jsonEx)
        {
            Logger.Error($"JSON deserialization error in GenerateDashboardPlanAsync: {jsonEx.Message}");
            throw new UserFriendlyException($"Failed to parse AI response as JSON. The AI may have returned invalid JSON format. Error: {jsonEx.Message}");
        }
        catch (UserFriendlyException)
        {
            throw; // Re-throw user-friendly exceptions as-is
        }
        catch (Exception ex)
        {
            Logger.Error($"Error in GenerateDashboardPlanAsync: {ex.Message}", ex);
            throw new UserFriendlyException($"Failed to generate dashboard plan: {ex.Message}");
        }
    }

    private async Task<string> GenerateDashboardHtmlAsync(
        DashboardPlan plan,
        List<DashboardComponentDto> components,
        Dataset dataset,
        string dataAppendix,
        SqlQueryAgentResponseDto sqlContext)
    {
        var componentsJson = JsonSerializer.Serialize(components);

        // Prepare embedded data - either full dataset or CSV info
        string embeddedDataScript;
        if (sqlContext != null && sqlContext.IsExportedToCsv && !string.IsNullOrEmpty(sqlContext.CsvFileUrl))
        {
            // Large dataset - provide CSV download link
            embeddedDataScript = $@"
    const dashboardData = {{
        isLargeDataset: true,
        totalRows: {sqlContext.TotalRowCount},
        csvFileUrl: '{sqlContext.CsvFileUrl}',
        sql: `{sqlContext.Sql?.Replace("`", "\\`")}`,
        message: 'Dataset is too large to embed. Download CSV or use aggregations.'
    }};";
        }
        else if (sqlContext != null && sqlContext.Data != null && sqlContext.Data.Count > 0)
        {
            // Small/medium dataset - embed the actual data
            var dataJson = JsonSerializer.Serialize(sqlContext.Data, new JsonSerializerOptions
            {
                WriteIndented = false
            });

            embeddedDataScript = $@"
    const dashboardData = {{
        isLargeDataset: false,
        totalRows: {sqlContext.TotalRowCount},
        data: {dataJson},
        sql: `{sqlContext.Sql?.Replace("`", "\\`")}`,
        message: 'Data embedded successfully'
    }};";
        }
        else
        {
            // No data available
            embeddedDataScript = @"
    const dashboardData = {
        isLargeDataset: false,
        totalRows: 0,
        data: [],
        message: 'No data available'
    };";
        }

        var htmlPrompt = $@"Generate a complete, self-contained HTML dashboard page.

Dashboard Name: {plan.DashboardName}
Description: {plan.Description}

**CRITICAL: The data is provided below and MUST be embedded in the dashboard.**
**DO NOT generate code to fetch from APIs. The dashboard must work standalone.**

Data Context:
{dataAppendix}

Components to create:
{componentsJson}

REQUIREMENTS:
1. **Data Handling:**
   - Use the embedded dashboardData object (provided in JavaScript)
   - Calculate KPIs directly from dashboardData.data array
   - Create charts from dashboardData.data array
   - NO API calls, NO external data fetching
   - If dashboardData.isLargeDataset === true, show a ""Download CSV"" button with the csvFileUrl

2. **Layout:**
   - Use Bootstrap 5 CDN for responsive layout (12-column grid)
   - Follow the component positions specified

3. **Visualizations:**
   - Use Chart.js 4.x CDN for charts
   - For KPI cards: Calculate from data (e.g., SUM, AVG, COUNT)
   - For bar charts: Group data by specified field, aggregate values
   - For line charts: Sort by date/time field, plot trend
   - For pie charts: Calculate percentages from grouped data
   - For tables: Display rows with sortable columns

4. **Styling:**
   - Dark mode support with toggle button
   - Modern, professional design
   - Proper spacing and typography
   - Responsive design

5. **JavaScript Structure:**
   - All data processing happens in JavaScript
   - Use functional programming for aggregations
   - Handle null/undefined values gracefully
   - Format numbers with commas and 2 decimal places

EXAMPLE DATA PROCESSING:
```javascript
// KPI: Total Revenue
const totalRevenue = dashboardData.data
    .reduce((sum, row) => sum + (parseFloat(row.Subtotal) || 0), 0);

// Bar Chart: Revenue by Region
const revenueByRegion = Object.entries(
    dashboardData.data.reduce((acc, row) => {{
        const region = row.Region || 'Unknown';
        acc[region] = (acc[region] || 0) + (parseFloat(row.Subtotal) || 0);
        return acc;
    }}, {{}})
).map(([region, total]) => ({{ region, total }}));
```

Generate the complete HTML document with:
- <!DOCTYPE html> declaration
- All CDN links (Bootstrap 5, Chart.js, Font Awesome)
- Embedded dashboardData object
- All dashboard components rendered
- All styles inline or in <style> tag
- All JavaScript inline in <script> tag

Return ONLY the HTML document. No explanations, no markdown code blocks.";

        var html = await CallClaudeAsync(dataset.AIEndPoint, htmlPrompt);

        // Inject the embedded data script into the HTML
        if (!string.IsNullOrWhiteSpace(html))
        {
            // Find the closing </head> tag and inject the data script before it
            var headCloseIndex = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
            if (headCloseIndex > 0)
            {
                html = html.Insert(headCloseIndex, $@"
<script>
    // Embedded dashboard data - generated from SQL query results
    {embeddedDataScript}
</script>
");
            }
            else
            {
                // If no </head> found, inject at the start of <body>
                var bodyOpenIndex = html.IndexOf("<body", StringComparison.OrdinalIgnoreCase);
                if (bodyOpenIndex > 0)
                {
                    var bodyCloseIndex = html.IndexOf(">", bodyOpenIndex);
                    if (bodyCloseIndex > 0)
                    {
                        html = html.Insert(bodyCloseIndex + 1, $@"
<script>
    // Embedded dashboard data
    {embeddedDataScript}
</script>
");
                    }
                }
            }
        }

        return html;
    }

    private async Task<string> CallClaudeAsync(string provider, string prompt)
    {
        var apiKey = _appConfiguration["AI:Anthropic:ApiKey"];
        var endpointUrl = "https://api.anthropic.com/v1/messages";

        using var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
        httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

        var requestPayload = new
        {
            model = "claude-haiku-4-5-20251001",
            max_tokens = 4096,
            messages = new[] { new { role = "user", content = prompt } }
        };

        var response = await httpClient.PostAsJsonAsync(endpointUrl, requestPayload);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new UserFriendlyException($"AI API call failed: {response.StatusCode}");
        }

        var anthropicResponse = JsonSerializer.Deserialize<AnthropicApiResponse>(responseContent);
        return anthropicResponse?.content?.FirstOrDefault()?.text?.Trim();
    }
}

// Helper classes
public class DashboardPlan
{
    public string DashboardName { get; set; }
    public string Description { get; set; }
    public List<DashboardPlanComponent> Components { get; set; }
}

public class DashboardPlanComponent
{
    public string Type { get; set; }
    public string Title { get; set; }
    public string DataRequirements { get; set; }
    public PlanPosition Position { get; set; }
}

public class PlanPosition
{
    public int Row { get; set; }
    public int Column { get; set; }
    public int Width { get; set; }
}

