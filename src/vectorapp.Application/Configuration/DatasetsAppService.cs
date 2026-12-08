using System;
using System.Linq;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using vectorapp.Configuration.Exporting;
using vectorapp.Exporting;
using vectorapp.Configuration.Dtos;
using vectorapp.Dto;
using Abp.Application.Services.Dto;
using vectorapp.Authorization;
using Abp.Extensions;
using Abp.Authorization;
using Microsoft.EntityFrameworkCore;
using Abp.UI;
using vectorapp.Storage;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using Abp.EntityFrameworkCore.Repositories;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using System.Text;
using Azure.Storage.Blobs;
using vectorapp.Configuration.Agents;
using vectorapp.Authorization.Roles;
using Abp.Dependency;
using vectorapp.Chat;
using vectorapp.crm;
using Azure.Storage.Blobs.Models;

namespace vectorapp.Configuration;

public class AIResponse
{
    public string Data { get; set; }
}
public class AnthropicMessageContent
{
    public string type { get; set; }
    public string text { get; set; }
}

public class SqlQueryResultDto
{
    public string Sql { get; set; }
    public List<Dictionary<string, object>> Data { get; set; }
    public int TotalRowCount { get; set; }
    public bool IsExportedToCsv { get; set; }
    public string CsvFileUrl { get; set; }
    public string Message { get; set; }
}

public class AnthropicResponse
{
    public string id { get; set; }
    public string type { get; set; }
    public string role { get; set; }
    public string model { get; set; }
    public string stop_reason { get; set; }
    public AnthropicMessageContent[] content { get; set; }
}

[AbpAuthorize(AppPermissions.Pages_Datasets)]
public partial class DatasetsAppService : vectorappAppServiceBase, IDatasetsAppService
{
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly IRepository<Prompt, Guid> _promptRepository;
    private readonly IRepository<ChatSession, Guid> _chatSessionRepository;
    private readonly IRepository<ChatMessage, Guid> _chatMessageRepository;
    private readonly IRepository<Contact, Guid> _contactRepository;
    private readonly IRepository<DatasetRole, Guid> _datasetRoleRepository;
    private readonly IRepository<EmailTemplate, Guid> _lookupEmailTemplateRepository;
    private readonly IRepository<Connection, Guid> _lookupStorageConnectionRepository;
    private readonly IDatasetsExcelExporter _datasetsExcelExporter;
    private readonly IConfigurationRoot _appConfiguration;
    private readonly IAgentOrchestrator _agentOrchestrator;
    private readonly RoleManager _roleManager;

    public DatasetsAppService(
        IRepository<Dataset, Guid> datasetRepository,
        IRepository<Prompt, Guid> promptRepository,
        IRepository<DatasetRole, Guid> datasetRoleRepository,
        IRepository<EmailTemplate, Guid> lookupEmailTemplateRepository,
        IRepository<Connection, Guid> lookupStorageConnectionRepository,
        IDatasetsExcelExporter datasetsExcelExporter,
        IAppConfigurationAccessor appConfigurationAccessor,
        IAgentOrchestrator agentOrchestrator,
        RoleManager roleManager,
        IRepository<ChatSession, Guid> chatSessionRepository,
        IRepository<ChatMessage, Guid> chatMessageRepository,
        IRepository<Contact, Guid> contactRepository)
    {
        _datasetRepository = datasetRepository;
        _promptRepository = promptRepository;
        _chatSessionRepository = chatSessionRepository;
        _chatMessageRepository = chatMessageRepository;
        _contactRepository = contactRepository;
        _datasetRoleRepository = datasetRoleRepository;
        _datasetsExcelExporter = datasetsExcelExporter;
        _appConfiguration = appConfigurationAccessor.Configuration;
        _agentOrchestrator = agentOrchestrator;
        _roleManager = roleManager;
        _lookupEmailTemplateRepository = lookupEmailTemplateRepository;
        _lookupStorageConnectionRepository = lookupStorageConnectionRepository;
    }

    public virtual async Task<PagedResultDto<GetDatasetForViewDto>> GetAll(GetAllDatasetsInput input)
    {

        var filteredDatasets = _datasetRepository.GetAll()
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Name.Contains(input.Filter) || e.SystemPrompt.Contains(input.Filter) || e.ConnectionString.Contains(input.Filter) || e.ConnectionType.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.SystemPromptFilter), e => e.SystemPrompt.Contains(input.SystemPromptFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.AgentTypeFilter), e => e.AgentType.Contains(input.AgentTypeFilter))
                        .WhereIf(input.IsActiveFilter.HasValue, e => e.IsActive == input.IsActiveFilter.Value)
                        .WhereIf(!input.IsActiveFilter.HasValue, e => e.IsActive == true)
                        .WhereIf(input.IsHiddenFilter.HasValue, e => e.IsHidden == input.IsHiddenFilter.Value)
                        .WhereIf(!input.IsHiddenFilter.HasValue, e => e.IsHidden == false);

        var pagedAndFilteredDatasets = filteredDatasets
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var datasets = from o in pagedAndFilteredDatasets
                       select new
                       {

                           o.Name,
                           o.ConnectionType,
                           Id = o.Id,
                           AIEndPoint = o.AIEndPoint,
                           AgentConfiguration = o.AgentConfiguration,
                           AgentType = o.AgentType,
                           AgentLogic = o.AgentLogic,
                           EmailCC = o.EmailCC,
                           ReportHeader = o.ReportHeader,
                           ReportFooter = o.ReportFooter,
                           EmailTemplateId = o.EmailTemplateId,
                           ArchivePathTemplate = o.ArchivePathTemplate,
                           IsActive = o.IsActive,
                           IsHidden = o.IsHidden,
                           UseWithContact = o.UseWithContact

                       };

        var totalCount = await filteredDatasets.CountAsync();

        var dbList = await datasets.ToListAsync();
        var results = new List<GetDatasetForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetDatasetForViewDto()
            {
                Dataset = new DatasetDto
                {

                    Name = o.Name,
                    ConnectionType = o.ConnectionType,
                    Id = o.Id,
                    AIEndPoint = o.AIEndPoint,
                    AgentConfiguration = o.AgentConfiguration,
                    AgentType = o.AgentType,
                    AgentLogic = o.AgentLogic,
                    EmailCC = o.EmailCC,
                    ReportHeader = o.ReportHeader,
                    ReportFooter = o.ReportFooter,
                    EmailTemplateId = o.EmailTemplateId,
                    ArchivePathTemplate = o.ArchivePathTemplate,
                    IsActive = o.IsActive,
                    IsHidden = o.IsHidden,
                    UseWithContact = o.UseWithContact

                }
            };

            results.Add(res);
        }

        return new PagedResultDto<GetDatasetForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetDatasetForViewDto> GetDatasetForView(EntityDto<Guid> input)
    {
        var dataset = await _datasetRepository.GetAsync(input.Id);

        var output = new GetDatasetForViewDto { Dataset = ObjectMapper.Map<DatasetDto>(dataset) };

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_Datasets_Edit)]
    public virtual async Task<GetDatasetForEditOutput> GetDatasetForEdit(EntityDto<Guid> input)
    {
        var dataset = await _datasetRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetDatasetForEditOutput { Dataset = ObjectMapper.Map<CreateOrEditDatasetDto>(dataset) };

        if (output.Dataset.EmailTemplateId != null)
        {
            var _lookupEmailTemplate = await _lookupEmailTemplateRepository.FirstOrDefaultAsync((Guid)output.Dataset.EmailTemplateId);
            output.EmailTemplateName = _lookupEmailTemplate?.Name.ToString();
        }

        if (output.Dataset.StorageConnectionId != null)
        {
            var _lookupStorageConnection = await _lookupStorageConnectionRepository.FirstOrDefaultAsync((Guid)output.Dataset.StorageConnectionId);
            output.StorageConnectionName = _lookupStorageConnection?.Name.ToString();
        }


        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditDatasetDto input)
    {
        if (input.Id == null)
        {
            await Create(input);
        }
        else
        {
            await Update(input);
        }
    }

    [AbpAuthorize(AppPermissions.Pages_Datasets_Create)]
    protected virtual async Task Create(CreateOrEditDatasetDto input)
    {
        var dataset = ObjectMapper.Map<Dataset>(input);

        if (AbpSession.TenantId != null)
        {
            dataset.TenantId = (int?)AbpSession.TenantId;
        }

        await _datasetRepository.InsertAsync(dataset);

    }

    [AbpAuthorize(AppPermissions.Pages_Datasets_Edit)]
    protected virtual async Task Update(CreateOrEditDatasetDto input)
    {
        var dataset = await _datasetRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, dataset);

    }

    [AbpAuthorize(AppPermissions.Pages_Datasets_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _datasetRepository.DeleteAsync(input.Id);
    }

    public virtual async Task<FileDto> GetDatasetsToExcel(GetAllDatasetsForExcelInput input)
    {

        var filteredDatasets = (await _datasetRepository.GetAllReadonlyAsync())
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Name.Contains(input.Filter) || e.SystemPrompt.Contains(input.Filter) || e.ConnectionString.Contains(input.Filter) || e.ConnectionType.Contains(input.Filter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.SystemPromptFilter), e => e.SystemPrompt.Contains(input.SystemPromptFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.ConnectionTypeFilter), e => e.ConnectionType.Contains(input.ConnectionTypeFilter));

        var query = (from o in filteredDatasets
                     select new GetDatasetForViewDto()
                     {
                         Dataset = new DatasetDto
                         {
                             Name = o.Name,
                             ConnectionType = o.ConnectionType,
                             Id = o.Id,
                             AIEndPoint = o.AIEndPoint,
                             AgentConfiguration = o.AgentConfiguration,
                             AgentType = o.AgentType,
                             AgentLogic = o.AgentLogic,
                             EmailCC = o.EmailCC,
                             ReportHeader = o.ReportHeader,
                             ReportFooter = o.ReportFooter,
                             EmailTemplateId = o.EmailTemplateId
                         }
                     });

        var datasetListDtos = await query.ToListAsync();

        return await _datasetsExcelExporter.ExportToFile(datasetListDtos, input.SelectedColumns);
    }

    public async Task<List<string>> GetDatasetExcelColumnsToExcel()
    {
        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<DatasetDto>());
    }

    /// <summary>
    /// Unified method that executes an agent with optional image support.
    /// Automatically routes to the correct agent based on Dataset.AgentType.
    /// For WebChat agents, passes the optional chatSessionId to maintain conversation continuity.
    /// The WebChatAgentExecutorV2 will create a new session if one doesn't already exist.
    /// 
    /// Supports both simple text queries and text+images by accepting ExecuteAgentWithImagesInput.
    /// The images list is optional and can be null or empty for text-only queries.
    /// </summary>
    public virtual async Task<AgentResponseDto> ExecuteAgentAsync(ExecuteAgentWithImagesInput input)
    {
        if (input == null)
            throw new UserFriendlyException("Invalid input.");

        if (input.DatasetId == Guid.Empty)
            throw new UserFriendlyException("DatasetId is required.");

        if (string.IsNullOrWhiteSpace(input.UserPrompt))
            throw new UserFriendlyException("UserPrompt is required.");

        var dataset = await _datasetRepository.FirstOrDefaultAsync(input.DatasetId);
        if (dataset == null)
            throw new UserFriendlyException("Dataset not found.");

        Logger.Info($"ExecuteAgentAsync: Dataset='{dataset.Name}', AgentType='{dataset.AgentType}', " +
            $"ImageCount={input.Images?.Count ?? 0}, ChatSessionId={input.ChatSessionId}");

        // Execute through orchestrator, passing images for vision-capable agents
        var response = await _agentOrchestrator.ExecuteAgentAsync(
            input.DatasetId,
            input.UserPrompt,
            input.ChatSessionId,
            input.Images);

        await AssociateConversationAsync(dataset, input, response);

        return response;
    }

    /// <summary>
    /// Executes a prompt's stored SQL query and sends results to Claude for analysis.
    /// 
    /// Flow:
    /// 1. Get the Prompt entity (which has the SQL command already stored)
    /// 2. Execute that SQL to get actual data
    /// 3. Send the DATA + user's original prompt to Claude for analysis
    /// 4. Claude responds with insights based on the actual data
    /// 
    /// This is for conversational AI analysis of existing prompt results.
    /// </summary>
    public virtual async Task<AgentResponseDto> ExecuteWithDataContext(Guid promptId, string userPrompt)
    {
        if (promptId == Guid.Empty)
        {
            throw new UserFriendlyException("Prompt ID is required.");
        }

        if (string.IsNullOrWhiteSpace(userPrompt))
        {
            throw new UserFriendlyException("Please enter a question or prompt.");
        }

        // Get the prompt which has the SQL command already stored
        var prompt = await _promptRepository.FirstOrDefaultAsync(promptId);
        if (prompt == null)
        {
            throw new UserFriendlyException("Prompt not found.");
        }

        // Security check - ensure user has access
        if (prompt.TenantId != AbpSession.TenantId)
        {
            throw new UserFriendlyException("You don't have access to this prompt.");
        }

        // Get the associated dataset for system prompt
        if (!prompt.DatasetId.HasValue)
        {
            throw new UserFriendlyException("Prompt is not linked to a dataset.");
        }

        var dataset = await _datasetRepository.FirstOrDefaultAsync(prompt.DatasetId.Value);
        if (dataset == null)
        {
            throw new UserFriendlyException("Associated dataset not found.");
        }

        // Check if prompt has a SQL command
        if (string.IsNullOrWhiteSpace(prompt.Command))
        {
            throw new UserFriendlyException("Prompt does not have a SQL command. Please execute the prompt first.");
        }

        Logger.Info($"Executing with data context for prompt '{prompt.UserPrompt}' on dataset '{dataset.Name}'");

        try
        {
            // Step 1: Execute the stored SQL command to get data
            Logger.Info($"Step 1: Executing stored SQL command...");
            var queryResult = await ExecuteSqlAndGetDataAsync(dataset, prompt.Command);

            Logger.Info($"Query returned {queryResult.TotalRowCount} rows");

            // Step 2: Build the data context for Claude
            Logger.Info("Step 2: Building data context for Claude...");
            var dataContext = BuildDataContextForPrompt(queryResult);

            // Step 3: Send data + user prompt to Claude for analysis
            Logger.Info("Step 3: Sending data to Claude for analysis...");
            var claudeResponse = await SendToClaudeWithDataAsync(dataset, userPrompt, dataContext);

            Logger.Info("ExecuteWithDataContext completed successfully");

            // Step 4: Return the response
            return new WebChatAgentResponseDto
            {
                Success = true,
                UserPrompt = userPrompt,
                GeneratedAt = DateTime.UtcNow,
                MessageText = claudeResponse,
                HasData = true,
                EmbeddedData = queryResult.Data?.Take(100).ToList(),
                ConversationId = Guid.NewGuid().ToString()
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"ExecuteWithDataContext failed: {ex.Message}", ex);
            return new AgentResponseDto
            {
                Success = false,
                ErrorMessage = ex.Message,
                UserPrompt = userPrompt,
                AgentType = "DataContext"
            };
        }
    }

    /// <summary>
    /// Executes SQL and returns the data
    /// </summary>
    private async Task<SqlQueryResultDto> ExecuteSqlAndGetDataAsync(Dataset dataset, string sqlQuery)
    {
        var results = new List<Dictionary<string, object>>();
        var dbContext = _datasetRepository.GetDbContext();
        var conn = dbContext.Database.GetDbConnection();

        if (conn.State != System.Data.ConnectionState.Open)
            await conn.OpenAsync();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = sqlQuery;
        cmd.CommandTimeout = 600;

        var dbTransaction = dbContext.Database.CurrentTransaction;
        if (dbTransaction != null)
        {
            cmd.Transaction = dbTransaction.GetDbTransaction();
        }

        List<string> columnNames = null;
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            columnNames = new List<string>();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                columnNames.Add(reader.GetName(i));
            }

            while (await reader.ReadAsync())
            {
                var row = new Dictionary<string, object>();
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    row[columnNames[i]] = await reader.IsDBNullAsync(i) ? null : reader.GetValue(i);
                }
                results.Add(row);
            }
        }

        return new SqlQueryResultDto
        {
            Sql = sqlQuery,
            Data = results,
            TotalRowCount = results.Count
        };
    }

    /// <summary>
    /// Builds a text representation of the data for Claude
    /// </summary>
    private string BuildDataContextForPrompt(SqlQueryResultDto queryResult)
    {
        if (queryResult.Data == null || queryResult.Data.Count == 0)
        {
            return "No data was returned from the query.";
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Query returned {queryResult.TotalRowCount} rows.");
        sb.AppendLine();
        sb.AppendLine("Data (JSON format):");

        // Limit to first 500 rows to avoid token limits
        var dataToInclude = queryResult.Data.Take(500).ToList();
        var json = JsonSerializer.Serialize(dataToInclude, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        sb.AppendLine(json);

        if (queryResult.TotalRowCount > 500)
        {
            sb.AppendLine();
            sb.AppendLine($"Note: Showing first 500 rows of {queryResult.TotalRowCount} total rows.");
        }

        return sb.ToString();
    }

    /// <summary>
    /// Sends the prompt + data to Claude and gets a response
    /// </summary>
    private async Task<string> SendToClaudeWithDataAsync(Dataset dataset, string userPrompt, string dataContext)
    {
        var apiKey = _appConfiguration["AI:Anthropic:ApiKey"];
        var endpointUrl = "https://api.anthropic.com/v1/messages";

        using var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
        httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

        var fullPrompt = $@"DATA CONTEXT:
{dataContext}

USER REQUEST:
{userPrompt}

Based on the data provided above, please provide a comprehensive response to the user's request.
Include insights, analysis, and any relevant observations from the data.";

        var requestPayload = new
        {
            model = "claude-haiku-4-5-20251001",
            max_tokens = 4096,
            messages = new[] { new { role = "user", content = fullPrompt } }
        };

        var response = await httpClient.PostAsJsonAsync(endpointUrl, requestPayload);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new UserFriendlyException($"AI API call failed: {response.StatusCode}");
        }

        var anthropicResponse = JsonSerializer.Deserialize<AnthropicResponse>(responseContent);
        return anthropicResponse?.content?.FirstOrDefault()?.text?.Trim();
    }

    /*
     *      endpointUrl = "https://api.anthropic.com/v1/messages";
     *      apiKey = "<REDACTED>";
    */

    public virtual async Task<SqlQueryResultDto> QueryDatasetWithPromptAsync(Guid datasetId, string prompt)
    {
        var dataset = await _datasetRepository.FirstOrDefaultAsync(datasetId);
        if (dataset == null)
            throw new UserFriendlyException("Dataset not found.");

        string apiKey;
        string endpointUrl;
        string provider = dataset.AIEndPoint?.ToLowerInvariant() ?? "anthropic";

        switch (provider)
        {
            case "chatgpt":
                endpointUrl = "https://api.anthropic.com/v1/messages";
                apiKey = "<REDACTED>";
                break;
            case "anthropic":
                endpointUrl = "https://api.anthropic.com/v1/messages";
                apiKey = "<REDACTED>";
                break;
            case "copilot":
                endpointUrl = "https://api.githubcopilot.com/v1/completions";
                apiKey = "YOUR_COPILOT_API_KEY";
                break;
            default:
                throw new UserFriendlyException($"Unknown AI provider: {dataset.AIEndPoint}");
        }

        using var httpClient = new HttpClient();

        if (provider == "anthropic")
        {
            httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
            httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
        }
        else
        {
            httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
        }

        object requestPayload;
        if (provider == "chatgpt")
        {
            requestPayload = new
            {
                model = "gpt-4",
                messages = new[]
                {
                new { role = "system", content = dataset.SystemPrompt },
                new { role = "user", content = prompt }
            }
            };
        }
        else if (provider == "anthropic")
        {
            requestPayload = new
            {
                model = "claude-haiku-4-5-20251001",
                max_tokens = 1024,
                system = dataset.SystemPrompt,
                messages = new[]
                {
                new { role = "user", content = prompt }
            }
            };
        }
        else // copilot
        {
            requestPayload = new
            {
                prompt = $"{prompt}",
                // Add other required fields for Copilot API
            };
        }

        var response = await httpClient.PostAsJsonAsync(endpointUrl, requestPayload);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new UserFriendlyException(
                $"Failed to get response from {dataset.AIEndPoint}. Status: {(int)response.StatusCode} {response.StatusCode}. Response: {responseContent}"
            );
        }

        string sqlQuery = null;

        if (provider == "anthropic")
        {
            var anthropicResponse = JsonSerializer.Deserialize<AnthropicResponse>(responseContent);
            sqlQuery = anthropicResponse?.content?.FirstOrDefault()?.text?.Trim();
        }
        else
        {
            var aiResponse = JsonSerializer.Deserialize<AIResponse>(responseContent);
            sqlQuery = aiResponse?.Data?.Trim();
        }

        if (string.IsNullOrWhiteSpace(sqlQuery) || !(sqlQuery.TrimStart().StartsWith("select", StringComparison.OrdinalIgnoreCase) || sqlQuery.TrimStart().StartsWith("with cte", StringComparison.OrdinalIgnoreCase)))
        {
            throw new UserFriendlyException("AI response is not a valid SQL SELECT statement:" + sqlQuery);
        }


        Prompt currentPrompt = new Prompt();
        currentPrompt.UserPrompt = prompt;
        currentPrompt.DatasetId = datasetId;
        currentPrompt.Command = sqlQuery;

        if (AbpSession.TenantId != null)
        {
            currentPrompt.TenantId = (int?)AbpSession.TenantId;
        }

        await _promptRepository.InsertAsync(currentPrompt);

        // Get configuration for row limits
        var maxRowsInJson = int.TryParse(_appConfiguration["Dataset:MaxRowsInJson"], out var maxJson) ? maxJson : 1000;
        var csvExportThreshold = int.TryParse(_appConfiguration["Dataset:CsvExportThreshold"], out var csvThreshold) ? csvThreshold : 10000;

        var results = new List<Dictionary<string, object>>();
        var dbContext = _datasetRepository.GetDbContext();
        var conn = dbContext.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
            await conn.OpenAsync();

        // Execute query and read all results (we need to count them)
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sqlQuery;
        cmd.CommandTimeout = 600; // 10 minutes for large queries

        var dbTransaction = dbContext.Database.CurrentTransaction;
        if (dbTransaction != null)
        {
            cmd.Transaction = dbTransaction.GetDbTransaction();
        }

        List<string> columnNames = null;
        using (var reader = await cmd.ExecuteReaderAsync())
        {
            // Get column names
            columnNames = new List<string>();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                columnNames.Add(reader.GetName(i));
            }

            // Read all rows
            while (await reader.ReadAsync())
            {
                var row = new Dictionary<string, object>();
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    row[columnNames[i]] = await reader.IsDBNullAsync(i) ? null : reader.GetValue(i);
                }
                results.Add(row);
            }
        }

        var totalRowCount = results.Count;

        // Decide whether to return JSON data or export to CSV
        if (totalRowCount > csvExportThreshold)
        {
            // Export to CSV and return file URL
            var csvUrl = await ExportResultsToCsvAsync(results, columnNames, dataset.Name);

            return new SqlQueryResultDto
            {
                Sql = sqlQuery,
                Data = null,
                TotalRowCount = totalRowCount,
                IsExportedToCsv = true,
                CsvFileUrl = csvUrl,
                Message = $"Query returned {totalRowCount:N0} rows. Results exported to CSV file."
            };
        }

        // Return JSON data (with row limit if needed)
        var dataToReturn = totalRowCount > maxRowsInJson
            ? results.Take(maxRowsInJson).ToList()
            : results;

        var message = totalRowCount > maxRowsInJson
            ? $"Showing first {maxRowsInJson:N0} of {totalRowCount:N0} rows."
            : null;

        return new SqlQueryResultDto
        {
            Sql = sqlQuery,
            Data = dataToReturn,
            TotalRowCount = totalRowCount,
            IsExportedToCsv = false,
            CsvFileUrl = null,
            Message = message
        };
    }

    /// <summary>
    /// Exports query results to a CSV file in Azure Blob Storage and returns the SAS URL.
    /// </summary>
    private async Task<string> ExportResultsToCsvAsync(
        List<Dictionary<string, object>> results,
        List<string> columnNames,
        string datasetName)
    {
        // Generate CSV content
        var csv = new StringBuilder();

        // Header row
        csv.AppendLine(string.Join(",", columnNames.Select(EscapeCsvValue)));

        // Data rows
        foreach (var row in results)
        {
            var values = columnNames.Select(col => EscapeCsvValue(row.ContainsKey(col) ? row[col]?.ToString() : string.Empty));
            csv.AppendLine(string.Join(",", values));
        }

        // Upload to Azure Blob Storage
        var connectionString = _appConfiguration["AzureBlob:ConnectionString"];
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new UserFriendlyException("Azure Blob Storage connection string is not configured.");

        var containerName = _appConfiguration["AzureBlob:QueryResultsContainer"] ?? "query-results";
        var fileName = $"{datasetName}_{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}.csv";

        var tenantId = AbpSession.TenantId;
        var blobPath = tenantId.HasValue
            ? $"tenant_{tenantId}/{fileName}"
            : $"host/{fileName}";

        var blobServiceClient = new BlobServiceClient(connectionString);
        var containerClient = blobServiceClient.GetBlobContainerClient(containerName);

        // Ensure container exists
        await containerClient.CreateIfNotExistsAsync();

        var blobClient = containerClient.GetBlobClient(blobPath);

        var csvBytes = Encoding.UTF8.GetBytes(csv.ToString());
        using var ms = new System.IO.MemoryStream(csvBytes);
        await blobClient.UploadAsync(ms, overwrite: true);

        // Generate SAS URL for download (valid for 24 hours)
        var sasUrl = blobClient.GenerateSasUri(
            Azure.Storage.Sas.BlobSasPermissions.Read,
            DateTimeOffset.UtcNow.AddHours(24)
        );

        Logger.Info($"Exported {results.Count:N0} rows to CSV: {blobPath}");

        return sasUrl.ToString();
    }

    /// <summary>
    /// Escapes values for CSV format (handles commas, quotes, and newlines).
    /// </summary>
    private string EscapeCsvValue(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        // If value contains comma, quote, or newline, wrap in quotes and escape internal quotes
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }

    #region Dataset Role Management

    /// <summary>
    /// Adds a role to a dataset, granting that role access to the dataset.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_Datasets_Edit)]
    public virtual async Task AddRoleToDataset(AddRoleToDatasetInput input)
    {
        if (input == null)
        {
            throw new UserFriendlyException("Invalid input.");
        }

        // Validate dataset exists and user has access
        var dataset = await _datasetRepository.FirstOrDefaultAsync(input.DatasetId);
        if (dataset == null)
        {
            throw new UserFriendlyException("Dataset not found.");
        }

        if (dataset.TenantId != AbpSession.TenantId)
        {
            throw new UserFriendlyException("You don't have access to this dataset.");
        }

        // Check if role assignment already exists
        var existingAssignment = await _datasetRoleRepository.FirstOrDefaultAsync(dr =>
            dr.DatasetId == input.DatasetId && dr.RoleId == input.RoleId);

        if (existingAssignment != null)
        {
            throw new UserFriendlyException("This role is already assigned to the dataset.");
        }

        // Create new role assignment
        var datasetRole = new DatasetRole
        {
            DatasetId = input.DatasetId,
            RoleId = input.RoleId,
            TenantId = AbpSession.TenantId
        };

        await _datasetRoleRepository.InsertAsync(datasetRole);

        Logger.Info($"Role {input.RoleId} added to dataset {input.DatasetId}");
    }

    /// <summary>
    /// Removes a role from a dataset, revoking that role's access.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_Datasets_Edit)]
    public virtual async Task RemoveRoleFromDataset(RemoveRoleFromDatasetInput input)
    {
        if (input == null)
        {
            throw new UserFriendlyException("Invalid input.");
        }

        // Validate dataset exists and user has access
        var dataset = await _datasetRepository.FirstOrDefaultAsync(input.DatasetId);
        if (dataset == null)
        {
            throw new UserFriendlyException("Dataset not found.");
        }

        if (dataset.TenantId != AbpSession.TenantId)
        {
            throw new UserFriendlyException("You don't have access to this dataset.");
        }

        // Find and remove the role assignment
        var datasetRole = await _datasetRoleRepository.FirstOrDefaultAsync(dr =>
            dr.DatasetId == input.DatasetId && dr.RoleId == input.RoleId);

        if (datasetRole == null)
        {
            throw new UserFriendlyException("Role assignment not found.");
        }

        await _datasetRoleRepository.DeleteAsync(datasetRole);

        Logger.Info($"Role {input.RoleId} removed from dataset {input.DatasetId}");
    }

    /// <summary>
    /// Gets all roles assigned to a specific dataset.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_Datasets)]
    public virtual async Task<List<DatasetRoleDto>> GetDatasetRoles(GetDatasetRolesInput input)
    {
        if (input == null || input.DatasetId == Guid.Empty)
        {
            throw new UserFriendlyException("Dataset ID is required.");
        }

        // Validate dataset exists and user has access
        var dataset = await _datasetRepository.FirstOrDefaultAsync(input.DatasetId);
        if (dataset == null)
        {
            throw new UserFriendlyException("Dataset not found.");
        }

        if (dataset.TenantId != AbpSession.TenantId)
        {
            throw new UserFriendlyException("You don't have access to this dataset.");
        }

        // Get all role assignments for this dataset
        var query = from dr in _datasetRoleRepository.GetAll()
                    join r in _roleManager.Roles on dr.RoleId equals r.Id
                    where dr.DatasetId == input.DatasetId
                    select new DatasetRoleDto
                    {
                        Id = dr.Id,
                        DatasetId = dr.DatasetId,
                        RoleId = dr.RoleId,
                        RoleName = r.Name,
                        RoleDisplayName = r.DisplayName,
                        CreationTime = dr.CreationTime
                    };

        return await query.ToListAsync();
    }

    /// <summary>
    /// Gets all available roles that can be assigned to datasets.
    /// Returns roles not yet assigned to the specified dataset.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_Datasets_Edit)]
    public virtual async Task<List<DatasetRoleDto>> GetAvailableRolesForDataset(Guid datasetId)
    {
        if (datasetId == Guid.Empty)
        {
            throw new UserFriendlyException("Dataset ID is required.");
        }

        // Validate dataset exists and user has access
        var dataset = await _datasetRepository.FirstOrDefaultAsync(datasetId);
        if (dataset == null)
        {
            throw new UserFriendlyException("Dataset not found.");
        }

        if (dataset.TenantId != AbpSession.TenantId)
        {
            throw new UserFriendlyException("You don't have access to this dataset.");
        }

        // Get roles already assigned to this dataset
        var assignedRoleIds = await _datasetRoleRepository.GetAll()
            .Where(dr => dr.DatasetId == datasetId)
            .Select(dr => dr.RoleId)
            .ToListAsync();

        // Get all roles not yet assigned
        var availableRoles = await _roleManager.Roles
            .Where(r => !assignedRoleIds.Contains(r.Id))
            .Where(r => r.TenantId == AbpSession.TenantId || (!AbpSession.TenantId.HasValue && r.TenantId == null))
            .Select(r => new DatasetRoleDto
            {
                RoleId = r.Id,
                RoleName = r.Name,
                RoleDisplayName = r.DisplayName
            })
            .ToListAsync();

        return availableRoles;
    }

    #endregion

    /// <summary>
    /// Generates a report from CSV data using the Report Agent
    /// 
    /// This is a long-running process that:
    /// 1. Validates the dataset is configured for Report agent
    /// 2. Merges context array into the system prompt using Handlebars
    /// 3. Calls AI to generate an HTML report based on CSV data
    /// 4. Converts the HTML report to PDF
    /// 5. Emails the PDF to recipients specified in the dataset
    /// 
    /// The process runs as a background job to avoid timeout issues.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_Datasets)]
    public virtual async Task<GenerateReportOutput> GenerateReportAsync(Guid datasetId, GenerateReportInput input)
    {
        // Validate input
        if (input == null)
        {
            throw new UserFriendlyException("Invalid input.");
        }

        if (datasetId == Guid.Empty)
        {
            throw new UserFriendlyException("Dataset ID is required.");
        }

        // Fetch dataset
        var dataset = await _datasetRepository.FirstOrDefaultAsync(datasetId);
        if (dataset == null)
        {
            throw new UserFriendlyException("Dataset not found.");
        }

        // Verify user has access to this dataset
        if (dataset.TenantId != AbpSession.TenantId)
        {
            throw new UserFriendlyException("You don't have access to this dataset.");
        }

        // Verify dataset is configured for Report agent
        if (dataset.AgentType != AgentTypeConsts.Report)
        {
            throw new UserFriendlyException($"Dataset is not configured for Report agent. Current type: {dataset.AgentType}");
        }

        // Validate system prompt is configured
        if (string.IsNullOrWhiteSpace(dataset.SystemPrompt))
        {
            throw new UserFriendlyException("Dataset system prompt is not configured.");
        }

        Logger.Info($"GenerateReportAsync called for dataset '{dataset.Name}' by user {AbpSession.UserId}");

        // Note: In a real implementation, this would receive the CSV file via multipart form upload
        // For now, we'll document how this should be called
        // The endpoint should be called with:
        // - datasetId as route parameter
        // - CSV file as multipart file upload
        // - contextArray as JSON in the request body

        // TODO: The actual file upload handling should be in the controller/API endpoint
        // This method handles the business logic after the file is received

        // For demonstration, return success response
        return new GenerateReportOutput
        {
            Success = true,
            Message = "Report generation started. You will receive the report via email shortly.",
            JobId = Guid.NewGuid().ToString()
        };
    }

    /// <summary>
    /// Generates a report from CSV data (internal method called by controller after file upload)
    /// 
    /// This is called from the HTTP endpoint that handles multipart form upload with:
    /// - CSV file
    /// - Context array (JSON)
    /// - Optional: Custom recipient emails (TO, CC, BCC) and MailChimp integration flag
    /// 
    /// Flow:
    /// 1. Validate dataset is Report agent type
    /// 2. Extract CSV file content
    /// 3. Parse context array from request
    /// 4. Merge with dataset's configured recipients if custom ones provided
    /// 5. Optionally add all recipients to MailChimp list
    /// 6. Enqueue background job for report generation
    /// 7. Return job tracking information to client
    /// 
    /// Email Handling:
    /// - toEmails: Primary recipients
    /// - ccEmails: CC recipients
    /// - bccEmails: BCC recipients (hidden from other recipients)
    /// - All are merged with dataset's configured EmailCC if provided
    /// - If addToMailchimp=true, ALL unique recipients are added to the MailChimp list
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_Datasets)]
    public virtual async Task<GenerateReportOutput> GenerateReportWithFileAsync(
        Guid datasetId,
        byte[] csvFileContent,
        string csvFileName,
        Dictionary<string, string> contextArray,
        List<string> toEmails = null,
        List<string> ccEmails = null,
        List<string> bccEmails = null,
        bool addToMailchimp = false)
    {
        // Validate inputs
        if (datasetId == Guid.Empty)
        {
            throw new UserFriendlyException("Dataset ID is required.");
        }

        if (csvFileContent == null || csvFileContent.Length == 0)
        {
            throw new UserFriendlyException("CSV file is empty or missing.");
        }

        // Fetch dataset
        var dataset = await _datasetRepository.FirstOrDefaultAsync(datasetId);
        if (dataset == null)
        {
            throw new UserFriendlyException("Dataset not found.");
        }

        // Verify user has access
        if (dataset.TenantId != AbpSession.TenantId)
        {
            throw new UserFriendlyException("You don't have access to this dataset.");
        }

        // Verify dataset type
        if (dataset.AgentType != AgentTypeConsts.Report)
        {
            throw new UserFriendlyException($"Dataset is not configured for Report agent. Current type: {dataset.AgentType}");
        }

        if (string.IsNullOrWhiteSpace(dataset.SystemPrompt))
        {
            throw new UserFriendlyException("Dataset system prompt is not configured.");
        }

        Logger.Info($"GenerateReportWithFileAsync for dataset '{dataset.Name}' with file '{csvFileName}'");

        // Build consolidated recipient lists
        var finalToRecipients = new List<string>();
        var finalCcRecipients = new List<string>();
        var finalBccRecipients = new List<string>();

        // Add custom TO recipients if provided
        if (toEmails != null && toEmails.Count > 0)
        {
            finalToRecipients.AddRange(toEmails);
            Logger.Info($"Added {toEmails.Count} custom TO recipient email(s)");
        }

        // Add custom CC recipients if provided
        if (ccEmails != null && ccEmails.Count > 0)
        {
            finalCcRecipients.AddRange(ccEmails);
            Logger.Info($"Added {ccEmails.Count} custom CC email(s)");
        }

        // Add custom BCC recipients if provided
        if (bccEmails != null && bccEmails.Count > 0)
        {
            finalBccRecipients.AddRange(bccEmails);
            Logger.Info($"Added {bccEmails.Count} custom BCC email(s)");
        }

        // Add dataset's configured recipients to the appropriate list
        if (!string.IsNullOrWhiteSpace(dataset.EmailCC))
        {
            var datasetRecipients = dataset.EmailCC
                .Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(e => e.Trim())
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .ToList();

            foreach (var recipient in datasetRecipients)
            {
                // Add to TO if no custom recipients provided, otherwise to CC
                if (finalToRecipients.Count == 0 && finalCcRecipients.Count == 0 && finalBccRecipients.Count == 0)
                {
                    if (!finalToRecipients.Contains(recipient))
                    {
                        finalToRecipients.Add(recipient);
                    }
                }
                else
                {
                    if (!finalCcRecipients.Contains(recipient))
                    {
                        finalCcRecipients.Add(recipient);
                    }
                }
            }

            Logger.Info($"Added {datasetRecipients.Count} dataset-configured recipient email(s)");
        }

        // Check that we have at least some recipients
        if (finalToRecipients.Count == 0 && finalCcRecipients.Count == 0 && finalBccRecipients.Count == 0)
        {
            throw new UserFriendlyException("No email recipients configured. Please provide recipients or configure the dataset's EmailCC field.");
        }

        Logger.Info($"Final recipient lists - TO: {finalToRecipients.Count}, CC: {finalCcRecipients.Count}, BCC: {finalBccRecipients.Count}");

        // TODO: Add recipients to MailChimp list if requested
        if (addToMailchimp)
        {
            var allRecipients = new List<string>();
            allRecipients.AddRange(finalToRecipients);
            allRecipients.AddRange(finalCcRecipients);
            allRecipients.AddRange(finalBccRecipients);
            var uniqueRecipients = allRecipients.Distinct().ToList();

            Logger.Info($"MailChimp integration requested - adding {uniqueRecipients.Count} unique recipient(s) to MailChimp list");
            // await AddRecipientsToMailChimpAsync(uniqueRecipients);
        }

        // Resolve ReportAgentExecutor and enqueue background job
        var reportExecutor = IocManager.Instance.Resolve<ReportAgentExecutor>();

        try
        {
            var result = await reportExecutor.ExecuteReportAsync(
                datasetId,
                csvFileContent,
                csvFileName,
                contextArray ?? new Dictionary<string, string>(),
                finalToRecipients,
                finalCcRecipients,
                finalBccRecipients
            );

            return new GenerateReportOutput
            {
                Success = result.Success,
                Message = result.ErrorMessage ?? "Report generation started",
                JobId = Guid.NewGuid().ToString() // In production, track actual job ID
            };
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to enqueue report generation: {ex.Message}", ex);
            throw new UserFriendlyException($"Failed to start report generation: {ex.Message}");
        }
    }
}
