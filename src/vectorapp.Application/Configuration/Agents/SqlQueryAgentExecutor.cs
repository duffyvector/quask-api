using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
using Abp.EntityFrameworkCore.Repositories;
using Abp.UI;
using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using vectorapp.Configuration.Dtos;
using vectorapp.Storage;

namespace vectorapp.Configuration.Agents;

public class SqlQueryAgentExecutor : vectorappAppServiceBase, IAgentExecutor
{
    private readonly IRepository<Prompt, Guid> _promptRepository;
    private readonly IRepository<Dataset, Guid> _datasetRepository;
    private readonly IConfigurationRoot _appConfiguration;

    public SqlQueryAgentExecutor(
        IRepository<Prompt, Guid> promptRepository,
        IRepository<Dataset, Guid> datasetRepository,
        IAppConfigurationAccessor appConfigurationAccessor)
    {
        _promptRepository = promptRepository;
        _datasetRepository = datasetRepository;
        _appConfiguration = appConfigurationAccessor.Configuration;
    }

    public bool CanExecute(string agentType)
    {
        return agentType == AgentTypeConsts.SqlQuery;
    }

    /// <summary>
    /// Executes the agent. The chatSessionId and images parameters are ignored for SQL Query agents.
    /// </summary>
    public async Task<AgentResponseDto> ExecuteAsync(Dataset dataset, string userPrompt, Guid? chatSessionId = null, List<ImageInputDto> images = null)
    {
        return await ExecuteCoreAsync(dataset, userPrompt, persistPrompt: true);
    }

    /// <summary>
    /// Runs SQL generation + execution without inserting a new <see cref="Prompt"/> row
    /// (used by Custom Dashboard, which is already tied to an existing prompt).
    /// </summary>
    public async Task<AgentResponseDto> ExecuteWithoutPersistingPromptAsync(Dataset dataset, string userPrompt)
    {
        return await ExecuteCoreAsync(dataset, userPrompt, persistPrompt: false);
    }

    private async Task<AgentResponseDto> ExecuteCoreAsync(Dataset dataset, string userPrompt, bool persistPrompt)
    {
        try
        {
            var sqlQuery = await GenerateSqlQueryAsync(dataset, userPrompt);

            if (persistPrompt)
            {
                await LogPromptAsync(dataset.Id, userPrompt, sqlQuery);
            }

            var queryResult = await ExecuteSqlQueryAsync(dataset, sqlQuery);

            return new SqlQueryAgentResponseDto
            {
                Success = true,
                Sql = queryResult.Sql,
                Data = queryResult.Data,
                TotalRowCount = queryResult.TotalRowCount,
                IsExportedToCsv = queryResult.IsExportedToCsv,
                CsvFileUrl = queryResult.CsvFileUrl,
                Message = queryResult.Message,
                UserPrompt = userPrompt
            };
        }
        catch (Exception ex)
        {
            Logger.Error("SQL Query Agent failed", ex);
            return new SqlQueryAgentResponseDto
            {
                Success = false,
                ErrorMessage = ex.Message,
                UserPrompt = userPrompt
            };
        }
    }

    private async Task<string> GenerateSqlQueryAsync(Dataset dataset, string prompt)
    {
        string apiKey;
        string endpointUrl;
        string provider = dataset.AIEndPoint?.ToLowerInvariant() ?? "anthropic";

        // Configure endpoint based on provider
        switch (provider)
        {
            case "anthropic":
                endpointUrl = "https://api.anthropic.com/v1/messages";
                apiKey = _appConfiguration["AI:Anthropic:ApiKey"];
                break;
            case "chatgpt":
            case "openai":
                endpointUrl = "https://api.openai.com/v1/chat/completions";
                apiKey = _appConfiguration["AI:OpenAI:ApiKey"];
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
        if (provider == "anthropic")
        {
            requestPayload = new
            {
                model = "claude-haiku-4-5-20251001",
                max_tokens = 1024,
                system = dataset.SystemPrompt,
                messages = new[] { new { role = "user", content = prompt } }
            };
        }
        else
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

        var response = await httpClient.PostAsJsonAsync(endpointUrl, requestPayload);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new UserFriendlyException(
                $"Failed to get response from {dataset.AIEndPoint}. Status: {response.StatusCode}");
        }

        string sqlQuery = null;

        if (provider == "anthropic")
        {
            var anthropicResponse = JsonSerializer.Deserialize<AnthropicApiResponse>(responseContent);
            sqlQuery = anthropicResponse?.content?.FirstOrDefault()?.text?.Trim();
        }
        else
        {
            var aiResponse = JsonSerializer.Deserialize<OpenAiApiResponse>(responseContent);
            sqlQuery = aiResponse?.choices?.FirstOrDefault()?.message?.content?.Trim();
        }

        if (string.IsNullOrWhiteSpace(sqlQuery) ||
            !(sqlQuery.TrimStart().StartsWith("select", StringComparison.OrdinalIgnoreCase) ||
              sqlQuery.TrimStart().StartsWith("with", StringComparison.OrdinalIgnoreCase)))
        {
            throw new UserFriendlyException("AI response is not a valid SQL SELECT statement: " + sqlQuery);
        }

        return sqlQuery;
    }

    private async Task LogPromptAsync(Guid datasetId, string userPrompt, string sqlQuery)
    {
        var prompt = new Prompt
        {
            UserPrompt = userPrompt,
            DatasetId = datasetId,
            Command = sqlQuery,
            TenantId = AbpSession.TenantId
        };

        await _promptRepository.InsertAsync(prompt);
    }

    private async Task<SqlQueryResultDto> ExecuteSqlQueryAsync(Dataset dataset, string sqlQuery)
    {
        var maxRowsInJson = int.TryParse(_appConfiguration["Dataset:MaxRowsInJson"], out var maxJson) ? maxJson : 1000;
        var csvExportThreshold = int.TryParse(_appConfiguration["Dataset:CsvExportThreshold"], out var csvThreshold) ? csvThreshold : 10000;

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

        var totalRowCount = results.Count;

        // Export to CSV if threshold exceeded
        if (totalRowCount > csvExportThreshold)
        {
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

        // Return JSON data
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

    private async Task<string> ExportResultsToCsvAsync(
        List<Dictionary<string, object>> results,
        List<string> columnNames,
        string datasetName)
    {
        var csv = new StringBuilder();
        csv.AppendLine(string.Join(",", columnNames.Select(EscapeCsvValue)));

        foreach (var row in results)
        {
            var values = columnNames.Select(col => EscapeCsvValue(row.ContainsKey(col) ? row[col]?.ToString() : string.Empty));
            csv.AppendLine(string.Join(",", values));
        }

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
        await containerClient.CreateIfNotExistsAsync();

        var blobClient = containerClient.GetBlobClient(blobPath);
        var csvBytes = Encoding.UTF8.GetBytes(csv.ToString());

        using var ms = new System.IO.MemoryStream(csvBytes);
        await blobClient.UploadAsync(ms, overwrite: true);

        var sasUrl = blobClient.GenerateSasUri(
            Azure.Storage.Sas.BlobSasPermissions.Read,
            DateTimeOffset.UtcNow.AddHours(24)
        );

        Logger.Info($"Exported {results.Count:N0} rows to CSV: {blobPath}");
        return sasUrl.ToString();
    }

    private string EscapeCsvValue(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}

