using vectorapp.Configuration;

using System;
using System.Linq;
using System.Linq.Dynamic.Core;
using Abp.Linq.Extensions;
using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Domain.Repositories;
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
using Azure.Storage.Blobs;
using Azure.Storage;
using System.IO;
using MiniExcelLibs;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Abp.Domain.Uow;
using System.Transactions;
using Abp.EntityFrameworkCore;
using vectorapp.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Data.Common;

namespace vectorapp.Configuration;

[AbpAuthorize(AppPermissions.Pages_ImportJobs)]
public class ImportJobsAppService : vectorappAppServiceBase, IImportJobsAppService
{
    private readonly IRepository<ImportJob, Guid> _importJobRepository;
    private readonly IRepository<ImportTemplate, Guid> _lookup_importTemplateRepository;
    private readonly IRepository<TemplateColumnDefinition, Guid> _templateColumnDefinitionRepository;
    private readonly IRepository<ImportError, Guid> _importErrorRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IDbContextProvider<vectorappDbContext> _dbContextProvider;
    readonly IConfigurationRoot _appConfiguration;

    public ImportJobsAppService(
        IRepository<ImportJob, Guid> importJobRepository,
        IRepository<ImportTemplate, Guid> lookup_importTemplateRepository,
        IRepository<TemplateColumnDefinition, Guid> templateColumnDefinitionRepository,
        IRepository<ImportError, Guid> importErrorRepository,
        IUnitOfWorkManager unitOfWorkManager,
        IDbContextProvider<vectorappDbContext> dbContextProvider,
        IAppConfigurationAccessor appConfigurationAccessor)
    {
        _importJobRepository = importJobRepository;
        _lookup_importTemplateRepository = lookup_importTemplateRepository;
        _templateColumnDefinitionRepository = templateColumnDefinitionRepository;
        _importErrorRepository = importErrorRepository;
        _unitOfWorkManager = unitOfWorkManager;
        _dbContextProvider = dbContextProvider;
        _appConfiguration = appConfigurationAccessor.Configuration;
    }

    public virtual async Task<PagedResultDto<GetImportJobForViewDto>> GetAll(GetAllImportJobsInput input)
    {

        var filteredImportJobs = _importJobRepository.GetAll()
                        .Include(e => e.ImportTemplateFk)
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Filename.Contains(input.Filter) || e.FileType.Contains(input.Filter) || e.TargetTableName.Contains(input.Filter) || e.ImpportStrategy.Contains(input.Filter) || e.Status.Contains(input.Filter) || e.ErrorMessage.Contains(input.Filter) || e.Period.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.FilenameFilter), e => e.Filename.Contains(input.FilenameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.FileTypeFilter), e => e.FileType.Contains(input.FileTypeFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.TargetTableNameFilter), e => e.TargetTableName.Contains(input.TargetTableNameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ImpportStrategyFilter), e => e.ImpportStrategy.Contains(input.ImpportStrategyFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.StatusFilter), e => e.Status.Contains(input.StatusFilter))
                        .WhereIf(input.MinTotalRowsFilter != null, e => e.TotalRows >= input.MinTotalRowsFilter)
                        .WhereIf(input.MaxTotalRowsFilter != null, e => e.TotalRows <= input.MaxTotalRowsFilter)
                        .WhereIf(input.MinInsertedRowsFilter != null, e => e.InsertedRows >= input.MinInsertedRowsFilter)
                        .WhereIf(input.MaxInsertedRowsFilter != null, e => e.InsertedRows <= input.MaxInsertedRowsFilter)
                        .WhereIf(input.MinUpdatedRowsFilter != null, e => e.UpdatedRows >= input.MinUpdatedRowsFilter)
                        .WhereIf(input.MaxUpdatedRowsFilter != null, e => e.UpdatedRows <= input.MaxUpdatedRowsFilter)
                        .WhereIf(input.MinFailedRowsFilter != null, e => e.FailedRows >= input.MinFailedRowsFilter)
                        .WhereIf(input.MaxFailedRowsFilter != null, e => e.FailedRows <= input.MaxFailedRowsFilter)
                        .WhereIf(input.MinStartedDateFilter != null, e => e.StartedDate >= input.MinStartedDateFilter)
                        .WhereIf(input.MaxStartedDateFilter != null, e => e.StartedDate <= input.MaxStartedDateFilter)
                        .WhereIf(input.MinCompletedDateFilter != null, e => e.CompletedDate >= input.MinCompletedDateFilter)
                        .WhereIf(input.MaxCompletedDateFilter != null, e => e.CompletedDate <= input.MaxCompletedDateFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.ErrorMessageFilter), e => e.ErrorMessage.Contains(input.ErrorMessageFilter))
                        .WhereIf(input.MinVersionNumberFilter != null, e => e.VersionNumber >= input.MinVersionNumberFilter)
                        .WhereIf(input.MaxVersionNumberFilter != null, e => e.VersionNumber <= input.MaxVersionNumberFilter)
                        .WhereIf(!string.IsNullOrWhiteSpace(input.PeriodFilter), e => e.Period.Contains(input.PeriodFilter))
                        .WhereIf(input.ImportTemplateIdFilter != null, e => e.ImportTemplateId == input.ImportTemplateIdFilter);

        var pagedAndFilteredImportJobs = filteredImportJobs
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var importJobs = from o in pagedAndFilteredImportJobs
                         join o1 in _lookup_importTemplateRepository.GetAll() on o.ImportTemplateId equals o1.Id into j1
                         from s1 in j1.DefaultIfEmpty()

                         select new
                         {

                             o.Filename,
                             o.FileType,
                             o.TargetTableName,
                             o.ImpportStrategy,
                             o.Status,
                             o.TotalRows,
                             o.InsertedRows,
                             o.UpdatedRows,
                             o.FailedRows,
                             o.StartedDate,
                             o.CompletedDate,
                             o.ErrorMessage,
                             o.VersionNumber,
                             o.Period,
                             Id = o.Id,
                             ImportTemplateName = s1 == null || s1.Name == null ? "" : s1.Name.ToString()
                         };

        var totalCount = await filteredImportJobs.CountAsync();

        var dbList = await importJobs.ToListAsync();
        var results = new List<GetImportJobForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetImportJobForViewDto()
            {
                ImportJob = new ImportJobDto
                {

                    Filename = o.Filename,
                    FileType = o.FileType,
                    TargetTableName = o.TargetTableName,
                    ImpportStrategy = o.ImpportStrategy,
                    Status = o.Status,
                    TotalRows = o.TotalRows,
                    InsertedRows = o.InsertedRows,
                    UpdatedRows = o.UpdatedRows,
                    FailedRows = o.FailedRows,
                    StartedDate = o.StartedDate,
                    CompletedDate = o.CompletedDate,
                    ErrorMessage = o.ErrorMessage,
                    VersionNumber = o.VersionNumber,
                    Period = o.Period,
                    Id = o.Id,
                },
                ImportTemplateName = o.ImportTemplateName
            };

            results.Add(res);
        }

        return new PagedResultDto<GetImportJobForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetImportJobForViewDto> GetImportJobForView(EntityDto<Guid> input)
    {
        var importJob = await _importJobRepository.GetAsync(input.Id);

        var output = new GetImportJobForViewDto { ImportJob = ObjectMapper.Map<ImportJobDto>(importJob) };

        if (output.ImportJob.ImportTemplateId != null)
        {
            var _lookupImportTemplate = await _lookup_importTemplateRepository.FirstOrDefaultAsync((Guid)output.ImportJob.ImportTemplateId);
            output.ImportTemplateName = _lookupImportTemplate?.Name.ToString();
        }

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_ImportJobs_Edit)]
    public virtual async Task<GetImportJobForEditOutput> GetImportJobForEdit(EntityDto<Guid> input)
    {
        var importJob = await _importJobRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetImportJobForEditOutput { ImportJob = ObjectMapper.Map<CreateOrEditImportJobDto>(importJob) };

        if (output.ImportJob.ImportTemplateId != null)
        {
            var _lookupImportTemplate = await _lookup_importTemplateRepository.FirstOrDefaultAsync((Guid)output.ImportJob.ImportTemplateId);
            output.ImportTemplateName = _lookupImportTemplate?.Name.ToString();
        }

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditImportJobDto input)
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

    [AbpAuthorize(AppPermissions.Pages_ImportJobs_Create)]
    protected virtual async Task Create(CreateOrEditImportJobDto input)
    {
        var importJob = ObjectMapper.Map<ImportJob>(input);

        if (AbpSession.TenantId != null)
        {
            importJob.TenantId = (int?)AbpSession.TenantId;
        }

        await _importJobRepository.InsertAsync(importJob);

    }

    [AbpAuthorize(AppPermissions.Pages_ImportJobs_Edit)]
    protected virtual async Task Update(CreateOrEditImportJobDto input)
    {
        var importJob = await _importJobRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, importJob);

    }

    [AbpAuthorize(AppPermissions.Pages_ImportJobs_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _importJobRepository.DeleteAsync(input.Id);
    }

    [AbpAuthorize(AppPermissions.Pages_ImportJobs)]
    public async Task<PagedResultDto<ImportJobImportTemplateLookupTableDto>> GetAllImportTemplateForLookupTable(GetAllForLookupTableInput input)
    {
        var query = _lookup_importTemplateRepository.GetAll().WhereIf(
               !string.IsNullOrWhiteSpace(input.Filter),
              e => e.Name != null && e.Name.Contains(input.Filter)
           );

        var totalCount = await query.CountAsync();

        var importTemplateList = await query
            .PageBy(input)
            .ToListAsync();

        var lookupTableDtoList = new List<ImportJobImportTemplateLookupTableDto>();
        foreach (var importTemplate in importTemplateList)
        {
            lookupTableDtoList.Add(new ImportJobImportTemplateLookupTableDto
            {
                Id = importTemplate.Id.ToString(),
                DisplayName = importTemplate.Name.ToString()
            });
        }

        return new PagedResultDto<ImportJobImportTemplateLookupTableDto>(
            totalCount,
            lookupTableDtoList
        );
    }

    /// <summary>
    /// Executes the import job by downloading CSV from Azure Blob and inserting data in batches.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_ImportJobs_Edit)]
    public virtual async Task ExecuteImportJobAsync(Guid importJobId)
    {
        var importJob = await _importJobRepository.GetAsync(importJobId);
        if (importJob == null)
            throw new UserFriendlyException("Import job not found.");

        if (importJob.ImportTemplateId == null)
            throw new UserFriendlyException("Import job has no associated template.");

        var importTemplate = await _lookup_importTemplateRepository.GetAsync((Guid)importJob.ImportTemplateId);
        if (importTemplate == null)
            throw new UserFriendlyException("Import template not found.");

        // Get column definitions
        var columnDefinitions = await _templateColumnDefinitionRepository.GetAll()
            .Where(c => c.ImportTemplateId == importTemplate.Id)
            .OrderBy(c => c.ColumnOrder)
            .ToListAsync();

        if (columnDefinitions.Count == 0)
            throw new UserFriendlyException("No column definitions found for this template.");

        // Update job status
        importJob.Status = "Processing";
        importJob.StartedDate = DateTime.UtcNow;
        await _importJobRepository.UpdateAsync(importJob);
        await CurrentUnitOfWork.SaveChangesAsync();

        try
        {
            // Get Azure Blob Storage configuration
            var accountName = _appConfiguration["AzureBlob:AccountName"];
            var accountKey = _appConfiguration["AzureBlob:AccountKey"];
            var containerName = _appConfiguration["AzureBlob:ImportContainer"] ?? "import-jobs";

            if (string.IsNullOrWhiteSpace(accountName) || string.IsNullOrWhiteSpace(accountKey))
                throw new UserFriendlyException("Azure Blob Storage configuration is incomplete.");

            // Construct blob path
            var blobPath = $"import-jobs/{importTemplate.Id}/{importJobId}_{importJob.Filename}";

            var tableName = importJob.TargetTableName;

            // Get the current DbContext connection
            var dbContext = _dbContextProvider.GetDbContext();
            var conn = dbContext.Database.GetDbConnection() as SqlConnection;

            if (conn == null)
                throw new UserFriendlyException("Unable to get SQL Server connection from DbContext.");

            // Get the current transaction if one exists
            var currentTransaction = dbContext.Database.CurrentTransaction;

            // Ensure connection is open
            var wasConnectionClosed = conn.State != System.Data.ConnectionState.Open;
            if (wasConnectionClosed)
            {
                await conn.OpenAsync();
            }

            try
            {
                Logger.Info($"=== IMPORT JOB STARTING ===");
                Logger.Info($"Job ID: {importJobId}");
                Logger.Info($"Table: [{tableName}]");
                Logger.Info($"Blob Path: {blobPath}");

                long insertedRows = 0;
                long updatedRows = 0;
                long failedRows = 0;

                // Step 1: Download CSV from Azure Blob
                Logger.Info("Downloading CSV from Azure Blob Storage...");
                var csvContent = await DownloadBlobAsStringAsync(accountName, accountKey, blobPath);
                Logger.Info($"Downloaded {csvContent.Length} bytes");

                // Step 2: Parse CSV
                Logger.Info("Parsing CSV content...");
                var rows = ParseCsvContent(csvContent, columnDefinitions);
                Logger.Info($"Parsed {rows.Count} data rows");

                if (rows.Count == 0)
                {
                    importJob.Status = "Completed";
                    importJob.CompletedDate = DateTime.UtcNow;
                    importJob.TotalRows = 0;
                    await _importJobRepository.UpdateAsync(importJob);
                    await CurrentUnitOfWork.SaveChangesAsync();
                    return;
                }

                // Step 3: Execute based on strategy
                if (importJob.ImpportStrategy == "Insert" || importJob.ImpportStrategy == "Append")
                {
                    var result = await ExecuteInsertBatchesAsync(conn, currentTransaction, tableName, rows, columnDefinitions);
                    insertedRows = result.SuccessCount;
                    failedRows = result.FailedCount;
                }
                else if (importJob.ImpportStrategy == "Update")
                {
                    var result = await ExecuteUpdateBatchesAsync(conn, currentTransaction, tableName, rows, columnDefinitions);
                    updatedRows = result.SuccessCount;
                    failedRows = result.FailedCount;
                }

                // Update job statistics
                importJob.InsertedRows = insertedRows;
                importJob.UpdatedRows = updatedRows;
                importJob.FailedRows = failedRows;
                importJob.TotalRows = insertedRows + updatedRows + failedRows;
                importJob.Status = failedRows > 0 && (insertedRows + updatedRows) == 0 ? "Failed" : "Completed";
                importJob.CompletedDate = DateTime.UtcNow;
                await _importJobRepository.UpdateAsync(importJob);

                Logger.Info($"✓ Import job completed");
                Logger.Info($"  Inserted: {insertedRows}");
                Logger.Info($"  Updated: {updatedRows}");
                Logger.Info($"  Failed: {failedRows}");
                Logger.Info($"=== IMPORT JOB COMPLETED ===");
            }
            finally
            {
                // Don't close the connection if it was already open (managed by DbContext)
                if (wasConnectionClosed && conn.State == System.Data.ConnectionState.Open)
                {
                    conn.Close();
                }
            }

            // Save changes
            await CurrentUnitOfWork.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            importJob.Status = "Failed";
            importJob.ErrorMessage = ex.Message;
            importJob.CompletedDate = DateTime.UtcNow;
            await _importJobRepository.UpdateAsync(importJob);
            await CurrentUnitOfWork.SaveChangesAsync();
            Logger.Error($"Import job failed: {ex.Message}", ex);
            throw new UserFriendlyException($"Import job failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Downloads a blob file from Azure Storage as a string.
    /// </summary>
    private async Task<string> DownloadBlobAsStringAsync(
        string accountName,
        string accountKey,
        string blobPath)
    {
        try
        {
            var blobUri = new Uri($"https://{accountName}.blob.core.windows.net/{blobPath}");
            var credential = new Azure.Storage.StorageSharedKeyCredential(accountName, accountKey);
            var blobClient = new Azure.Storage.Blobs.BlobClient(blobUri, credential);

            Logger.Info($"Downloading blob: {blobPath}");

            var download = await blobClient.DownloadAsync();

            using (var reader = new System.IO.StreamReader(download.Value.Content, System.Text.Encoding.UTF8))
            {
                var content = await reader.ReadToEndAsync();
                Logger.Info($"Downloaded {content.Length} bytes");
                return content;
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to download blob: {ex.Message}");
            throw new UserFriendlyException($"Cannot download file from Azure: {ex.Message}");
        }
    }

    /// <summary>
    /// Parses CSV content into a list of row dictionaries.
    /// </summary>
    private List<Dictionary<string, object>> ParseCsvContent(
        string csvContent,
        List<TemplateColumnDefinition> columnDefinitions)
    {
        var rows = new List<Dictionary<string, object>>();

        try
        {
            // Split by lines (handle Windows, Unix, and Mac line endings)
            var lines = csvContent.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

            if (lines.Length < 2)
            {
                Logger.Warn("CSV has no data rows (header only or empty)");
                return rows;
            }

            // Parse header
            var headerLine = lines[0].Trim();
            var headers = ParseCsvLine(headerLine);

            Logger.Info($"CSV Headers ({headers.Count}): {string.Join(", ", headers.Take(5))}...");

            // Create mapping from CSV column index to column definition
            var columnMapping = new Dictionary<int, TemplateColumnDefinition>();
            for (int i = 0; i < headers.Count; i++)
            {
                var headerName = headers[i].Trim();
                var colDef = columnDefinitions.FirstOrDefault(c =>
                    c.TargetColumnName.Equals(headerName, StringComparison.OrdinalIgnoreCase));

                if (colDef != null)
                {
                    columnMapping[i] = colDef;
                    Logger.Info($"  Mapped column [{i}] '{headerName}' to [{colDef.TargetColumnName}]");
                }
            }

            if (columnMapping.Count == 0)
            {
                throw new UserFriendlyException("No columns matched between CSV headers and template definitions");
            }

            // Parse data rows
            int skippedRows = 0;
            for (int lineNumber = 1; lineNumber < lines.Length; lineNumber++)
            {
                var line = lines[lineNumber].Trim();

                // Skip empty lines
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                try
                {
                    var values = ParseCsvLine(line);
                    var row = new Dictionary<string, object>();

                    // Map CSV values to column definitions
                    for (int colIndex = 0; colIndex < values.Count; colIndex++)
                    {
                        if (columnMapping.TryGetValue(colIndex, out var colDef))
                        {
                            var value = ConvertCsvValue(values[colIndex], colDef.DataType);
                            row[colDef.TargetColumnName] = value;
                        }
                    }

                    // Only add row if it has mapped columns
                    if (row.Count > 0)
                    {
                        rows.Add(row);
                    }
                }
                catch (Exception ex)
                {
                    skippedRows++;
                    Logger.Warn($"Skipped row {lineNumber}: {ex.Message}");
                    continue;
                }
            }

            Logger.Info($"Parsed {rows.Count} data rows (skipped: {skippedRows})");
            return rows;
        }
        catch (Exception ex)
        {
            Logger.Error($"CSV parsing error: {ex.Message}");
            throw new UserFriendlyException($"Cannot parse CSV file: {ex.Message}");
        }
    }

    /// <summary>
    /// Properly parses a CSV line, handling quoted values with embedded commas.
    /// </summary>
    private List<string> ParseCsvLine(string line)
    {
        var values = new List<string>();
        var currentValue = new System.Text.StringBuilder();
        bool insideQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '"')
            {
                if (insideQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    // Escaped quote: ""
                    currentValue.Append('"');
                    i++; // Skip next quote
                }
                else
                {
                    // Toggle quote state
                    insideQuotes = !insideQuotes;
                }
            }
            else if (c == ',' && !insideQuotes)
            {
                // Field separator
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
    /// Converts a CSV string value to the appropriate data type.
    /// </summary>
    private object ConvertCsvValue(string value, string dataType)
    {
        if (string.IsNullOrWhiteSpace(value))
            return DBNull.Value;

        // Remove surrounding quotes if present
        value = value.Trim('"', ' ');

        try
        {
            return dataType?.ToLowerInvariant() switch
            {
                "int" => int.Parse(value),
                "bigint" => long.Parse(value),
                "decimal" => decimal.Parse(value),
                "datetime" => DateTime.Parse(value),
                "bool" => bool.Parse(value),
                _ => value // Default to string
            };
        }
        catch (Exception ex)
        {
            Logger.Warn($"Could not convert '{value}' to {dataType}: {ex.Message}");
            return value; // Return as string if conversion fails
        }
    }

    private class BatchOperationResult
    {
        public long SuccessCount { get; set; }
        public long FailedCount { get; set; }
    }

    /// <summary>
    /// Executes INSERT batches for the parsed rows.
    /// </summary>
    private async Task<BatchOperationResult> ExecuteInsertBatchesAsync(
        SqlConnection conn,
        IDbContextTransaction currentTransaction,
        string tableName,
        List<Dictionary<string, object>> rows,
        List<TemplateColumnDefinition> columnDefinitions)
    {
        var result = new BatchOperationResult();
        const int batchSize = 1000;

        Logger.Info($"Executing INSERT in batches of {batchSize}");

        for (int i = 0; i < rows.Count; i += batchSize)
        {
            var batch = rows.Skip(i).Take(batchSize).ToList();

            try
            {
                var sql = BuildMultiRowInsertSql(tableName, batch, columnDefinitions);

                using (var cmd = conn.CreateCommand())
                {
                    if (currentTransaction != null)
                    {
                        cmd.Transaction = (SqlTransaction)currentTransaction.GetDbTransaction();
                    }

                    cmd.CommandText = sql;
                    cmd.CommandTimeout = 300;

                    var rowsInserted = await cmd.ExecuteNonQueryAsync();
                    result.SuccessCount += rowsInserted;
                    Logger.Info($"✓ Batch: {rowsInserted} rows inserted");
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"✗ Batch failed: {ex.Message}");
                result.FailedCount += batch.Count;
                continue;
            }
        }

        return result;
    }

    /// <summary>
    /// Executes UPDATE batches for the parsed rows.
    /// Supports one or multiple key columns marked as IsKey in the column definitions.
    /// Only updates columns that are present in the CSV data (rows).
    /// </summary>
    private async Task<BatchOperationResult> ExecuteUpdateBatchesAsync(
        SqlConnection conn,
        IDbContextTransaction currentTransaction,
        string tableName,
        List<Dictionary<string, object>> rows,
        List<TemplateColumnDefinition> columnDefinitions)
    {
        var result = new BatchOperationResult();

        if (rows.Count == 0)
        {
            Logger.Warn("No rows provided for update operation");
            return result;
        }

        // Find all key columns
        var keyColumns = columnDefinitions.Where(c => c.IsKey).OrderBy(c => c.ColumnOrder).ToList();
        if (keyColumns.Count == 0)
        {
            Logger.Error("No key columns found in column definitions for UPDATE operation");
            throw new UserFriendlyException("No key columns defined for update operation. Please mark at least one column as key.");
        }

        // Determine which columns are actually present in the CSV data
        var firstRow = rows.First();
        var columnsInData = columnDefinitions
            .Where(c => firstRow.ContainsKey(c.TargetColumnName))
            .OrderBy(c => c.ColumnOrder)
            .ToList();

        if (columnsInData.Count == 0)
        {
            Logger.Error("No matching columns found between CSV data and column definitions");
            throw new UserFriendlyException("No columns in the CSV data match the template definitions.");
        }

        // Verify all key columns are in the data
        var missingKeyColumns = keyColumns.Where(k => !columnsInData.Any(c => c.TargetColumnName == k.TargetColumnName)).ToList();
        if (missingKeyColumns.Count > 0)
        {
            var missingNames = string.Join(", ", missingKeyColumns.Select(m => $"[{m.TargetColumnName}]"));
            Logger.Error($"Key columns missing from CSV data: {missingNames}");
            throw new UserFriendlyException($"Key columns are missing from CSV data: {missingNames}");
        }

        var keyColumnNames = string.Join(", ", keyColumns.Select(k => $"[{k.TargetColumnName}]"));
        var dataColumnNames = string.Join(", ", columnsInData.Select(c => $"[{c.TargetColumnName}]"));
        Logger.Info($"Executing UPDATE with key columns: {keyColumnNames}");
        Logger.Info($"Columns to update: {dataColumnNames}");
        Logger.Info($"Total rows to update: {rows.Count}");

        int batchNumber = 0;
        const int batchSize = 1000;

        for (int i = 0; i < rows.Count; i += batchSize)
        {
            batchNumber++;
            var batch = rows.Skip(i).Take(batchSize).ToList();

            try
            {
                var sql = BuildMultiRowUpdateSql(tableName, batch, columnsInData, keyColumns);

                using (var cmd = conn.CreateCommand())
                {
                    if (currentTransaction != null)
                    {
                        cmd.Transaction = (SqlTransaction)currentTransaction.GetDbTransaction();
                    }

                    cmd.CommandText = sql;
                    cmd.CommandTimeout = 300;

                    var rowsUpdated = await cmd.ExecuteNonQueryAsync();
                    result.SuccessCount += rowsUpdated;
                    Logger.Info($"✓ Batch {batchNumber}: {rowsUpdated} rows updated");
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"✗ Batch {batchNumber} failed: {ex.Message}");
                result.FailedCount += batch.Count;
                continue;
            }
        }

        return result;
    }

    /// <summary>
    /// Builds a multi-row INSERT SQL statement.
    /// </summary>
    private string BuildMultiRowInsertSql(
        string tableName,
        List<Dictionary<string, object>> rows,
        List<TemplateColumnDefinition> columnDefinitions)
    {
        var orderedColumns = columnDefinitions.OrderBy(c => c.ColumnOrder).ToList();
        var columnList = string.Join(", ", orderedColumns.Select(c => $"[{c.TargetColumnName}]"));

        var valuesClauses = new List<string>();

        foreach (var row in rows)
        {
            var values = new List<string>();

            foreach (var colDef in orderedColumns)
            {
                object value = null;

                if (row.TryGetValue(colDef.TargetColumnName, out var rowValue))
                {
                    value = rowValue;
                }

                if (value == null || value == DBNull.Value)
                {
                    values.Add("NULL");
                }
                else if (value is string stringValue)
                {
                    stringValue = stringValue.Replace("'", "''");
                    values.Add($"N'{stringValue}'");
                }
                else if (value is DateTime dateValue)
                {
                    values.Add($"'{dateValue:yyyy-MM-dd HH:mm:ss.fff}'");
                }
                else if (value is bool boolValue)
                {
                    values.Add(boolValue ? "1" : "0");
                }
                else if (value is decimal decimalValue)
                {
                    values.Add(decimalValue.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
                }
                else
                {
                    values.Add(value.ToString());
                }
            }

            valuesClauses.Add($"({string.Join(", ", values)})");
        }

        var sql = $@"
INSERT INTO [{tableName}] ({columnList})
VALUES
{string.Join(",\n", valuesClauses)};
";

        return sql;
    }

    /// <summary>
    /// Builds a multi-row UPDATE SQL statement using temporary table.
    /// Supports single or multiple key columns for the JOIN condition.
    /// Only includes columns that are present in the CSV data.
    /// </summary>
    private string BuildMultiRowUpdateSql(
        string tableName,
        List<Dictionary<string, object>> rows,
        List<TemplateColumnDefinition> columnsInData,
        List<TemplateColumnDefinition> keyColumns)
    {
        // Create temporary table variable with the source data
        var tempTableName = $"#Temp_{Guid.NewGuid():N}";

        // Build CREATE TABLE statement for temp table (only with columns in data)
        var createTempTableSql = BuildCreateTempTableSql(tempTableName, columnsInData);

        // Build INSERT into temp table (only with columns in data)
        var insertIntoTempSql = BuildMultiRowInsertSql(tempTableName, rows, columnsInData);

        // Build UPDATE statement from temp table using only non-key columns from the data
        var updateClauses = columnsInData
            .Where(c => !c.IsKey)
            .Select(c => $"t.[{c.TargetColumnName}] = s.[{c.TargetColumnName}]");

        // Only include update clauses if there are non-key columns
        if (!updateClauses.Any())
        {
            Logger.Warn("No non-key columns to update in CSV data. Only key columns present.");
            // If only key columns are in the data, return a no-op but valid SQL
            return "-- No columns to update (only key columns in CSV)\nSELECT 0 AS RowCount;";
        }

        // Build JOIN condition with all key columns
        var joinConditions = keyColumns
            .Select(k => $"t.[{k.TargetColumnName}] = s.[{k.TargetColumnName}]");

        var updateSql = $@"
UPDATE t
SET {string.Join(", ", updateClauses)}
FROM [{tableName}] t
INNER JOIN {tempTableName} s ON {string.Join(" AND ", joinConditions)};

DROP TABLE {tempTableName};
";

        // Combine all statements
        return $@"
{createTempTableSql}
{insertIntoTempSql}
{updateSql}
";
    }

    /// <summary>
    /// Builds a CREATE TABLE statement for a temporary table.
    /// </summary>
    private string BuildCreateTempTableSql(string tempTableName, List<TemplateColumnDefinition> columnDefinitions)
    {
        var columns = columnDefinitions.Select(col =>
        {
            var sqlType = MapToSqlType(col.DataType);
            var nullable = col.IsNullable ? "NULL" : "NOT NULL";
            return $"[{col.TargetColumnName}] {sqlType} {nullable}";
        });

        return $"CREATE TABLE {tempTableName} ({string.Join(", ", columns)});";
    }

    /// <summary>
    /// Maps .NET data types to SQL Server types.
    /// </summary>
    private string MapToSqlType(string dataType)
    {
        if (string.IsNullOrWhiteSpace(dataType))
            return "nvarchar(max)";

        return dataType.ToLowerInvariant() switch
        {
            "int" => "int",
            "bigint" => "bigint",
            "decimal" => "decimal(18,4)",
            "datetime" => "datetime2",
            "bool" => "bit",
            _ => dataType.StartsWith("nvarchar") ? dataType : "nvarchar(max)"
        };
    }
}