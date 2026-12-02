using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Extensions;
using Abp.Linq.Extensions;
using Abp.UI;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using MiniExcelLibs;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading.Tasks;
using vectorapp.Authorization;
using vectorapp.Configuration.Dtos;
using vectorapp.Configuration.Exporting;
using vectorapp.Dto;
using vectorapp.Exporting;
using vectorapp.Storage;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Abp.EntityFrameworkCore;
using vectorapp.EntityFrameworkCore;

namespace vectorapp.Configuration;

[AbpAuthorize(AppPermissions.Pages_ImportTemplates)]
public class ImportTemplatesAppService : vectorappAppServiceBase, IImportTemplatesAppService
{
    private readonly IRepository<ImportTemplate, Guid> _importTemplateRepository;
    private readonly IImportTemplatesExcelExporter _importTemplatesExcelExporter;
    private readonly IWebHostEnvironment _webHostEnvironment;
    private readonly IDbContextProvider<vectorappDbContext> _dbContextProvider;
    readonly IConfigurationRoot _appConfiguration;
    private readonly IRepository<TemplateColumnDefinition, Guid> _templateColumnDefinitionRepository;
    private readonly IRepository<Dataset, Guid> _datasetRepository;

    public ImportTemplatesAppService(
        IRepository<ImportTemplate, Guid> importTemplateRepository,
        IImportTemplatesExcelExporter importTemplatesExcelExporter,
        Microsoft.Extensions.Configuration.IConfiguration configuration,
        IWebHostEnvironment webHostEnvironment,
        IDbContextProvider<vectorappDbContext> dbContextProvider,
        IAppConfigurationAccessor appConfigurationAccessor,
        IRepository<TemplateColumnDefinition, Guid> templateColumnDefinitionRepository,
        IRepository<Dataset, Guid> datasetRepository)
    {
        _importTemplateRepository = importTemplateRepository;
        _importTemplatesExcelExporter = importTemplatesExcelExporter;
        _webHostEnvironment = webHostEnvironment;
        _dbContextProvider = dbContextProvider;
        _appConfiguration = appConfigurationAccessor.Configuration;
        _templateColumnDefinitionRepository = templateColumnDefinitionRepository;
        _datasetRepository = datasetRepository;
    }

    /// <summary>
    /// Create or alter an import table in the database according to the saved template column definitions.
    /// Uses a separate connection string if configured under "Import:ConnectionString", otherwise falls back to the default connection string.
    /// The caller should ensure the connection string points to a user with DDL permissions.
    /// </summary>
    public async Task CreateOrAlterImportTableAsync(Guid importTemplateId)
    {
        var importTemplate = await _importTemplateRepository.FirstOrDefaultAsync(importTemplateId);
        if (importTemplate == null)
            throw new UserFriendlyException("Import template not found.");

        var targetTable = importTemplate.TargetTableName;
        if (string.IsNullOrWhiteSpace(targetTable))
            throw new UserFriendlyException("Target table name is not configured on the import template.");

        var columns = await _templateColumnDefinitionRepository.GetAll()
            .Where(c => c.ImportTemplateId == importTemplateId)
            .OrderBy(c => c.ColumnOrder)
            .ToListAsync();

        if (columns == null || columns.Count == 0)
            throw new UserFriendlyException("No column definitions found for this import template.");

        // Get tenant ID
        var tenantId = importTemplate.TenantId ?? AbpSession.TenantId;
        if (tenantId == null)
            throw new UserFriendlyException("No tenant context available for this import template.");

        if (targetTable.Contains('.'))
        {
            throw new UserFriendlyException("Target Table can not contain a .");
        }

        // parse schema and table
        var schema = "dbo";
        var tableName = targetTable;
        var tenantUser = $"tenant_{tenantId}_user";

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
            // Execute as the tenant-specific user
            //var executeAsCmd = conn.CreateCommand();
            //executeAsCmd.CommandText = $"EXECUTE AS USER = '{tenantUser}'";
            //executeAsCmd.Transaction = currentTransaction?.GetDbTransaction() as SqlTransaction;
            //await executeAsCmd.ExecuteNonQueryAsync();

            // check if table exists
            var tableExists = false;
            var checkTableCmd = conn.CreateCommand();
            if (currentTransaction != null)
            {
                checkTableCmd.Transaction = currentTransaction.GetDbTransaction() as SqlTransaction;
            }
            checkTableCmd.CommandText = @"
SELECT COUNT(1) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = @schema AND TABLE_NAME = @table";
            checkTableCmd.Parameters.Add(new SqlParameter("@schema", schema));
            checkTableCmd.Parameters.Add(new SqlParameter("@table", tableName));
            var existsObj = await checkTableCmd.ExecuteScalarAsync();
            if (existsObj != null && Convert.ToInt32(existsObj) > 0)
                tableExists = true;

            if (!tableExists)
            {
                // build CREATE TABLE statement
                var colsSql = new List<string>();
                foreach (var col in columns)
                {
                    var sqlType = MapToSqlType(col.DataType);
                    var nullSql = col.IsNullable ? "NULL" : "NOT NULL";
                    var defaultSql = !string.IsNullOrWhiteSpace(col.DefaultValue) ? $" DEFAULT {col.DefaultValue}" : string.Empty;
                    colsSql.Add($"[{col.TargetColumnName}] {sqlType} {nullSql}{defaultSql}");
                }

                // primary key if defined
                var pk = columns.FirstOrDefault(c => c.IsKey);
                string pkSql = pk != null ? $", CONSTRAINT [PK_{tableName}] PRIMARY KEY ([{pk.TargetColumnName}])" : string.Empty;

                var createSql = $"CREATE TABLE [{tableName}] ({string.Join(", ", colsSql)}{pkSql});";

                var createCmd = conn.CreateCommand();
                if (currentTransaction != null)
                {
                    createCmd.Transaction = (SqlTransaction)currentTransaction.GetDbTransaction();
                }
                createCmd.CommandText = createSql;
                await createCmd.ExecuteNonQueryAsync();
            }
            else
            {
                // alter table - add missing columns or update existing ones
                foreach (var col in columns)
                {
                    var checkColCmd = conn.CreateCommand();
                    if (currentTransaction != null)
                    {
                        checkColCmd.Transaction = (SqlTransaction)currentTransaction.GetDbTransaction();
                    }
                    checkColCmd.CommandText = @"
SELECT DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, NUMERIC_PRECISION, NUMERIC_SCALE, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_SCHEMA = @schema AND TABLE_NAME = @table AND COLUMN_NAME = @col";
                    checkColCmd.Parameters.Add(new SqlParameter("@schema", schema));
                    checkColCmd.Parameters.Add(new SqlParameter("@table", tableName));
                    checkColCmd.Parameters.Add(new SqlParameter("@col", col.TargetColumnName));

                    using var reader = await checkColCmd.ExecuteReaderAsync();
                    var colExists = await reader.ReadAsync();

                    var sqlType = MapToSqlType(col.DataType);
                    var nullSql = col.IsNullable ? "NULL" : "NOT NULL";

                    if (!colExists)
                    {
                        // Column doesn't exist, add it
                        await reader.CloseAsync();
                        var alterCmd = conn.CreateCommand();
                        if (currentTransaction != null)
                        {
                            alterCmd.Transaction = currentTransaction.GetDbTransaction() as SqlTransaction;
                        }
                        var defaultSql = !string.IsNullOrWhiteSpace(col.DefaultValue) ? $" DEFAULT {col.DefaultValue}" : string.Empty;
                        alterCmd.CommandText = $"ALTER TABLE [{tableName}] ADD [{col.TargetColumnName}] {sqlType} {nullSql}{defaultSql};";
                        await alterCmd.ExecuteNonQueryAsync();
                    }
                    else
                    {
                        // Column exists, check if it needs to be modified
                        var existingDataType = reader.GetString(0).ToLowerInvariant();
                        var existingMaxLength = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1);
                        var existingPrecision = reader.IsDBNull(2) ? (byte?)null : reader.GetByte(2);
                        var existingScale = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3);
                        var existingIsNullable = reader.GetString(4).Equals("YES", StringComparison.OrdinalIgnoreCase);

                        await reader.CloseAsync();

                        var needsModification = false;
                        var targetType = col.DataType.ToLowerInvariant();

                        // Check if data type or properties have changed
                        if (targetType == "int" && existingDataType != "int")
                            needsModification = true;
                        else if (targetType == "bigint" && existingDataType != "bigint")
                            needsModification = true;
                        else if (targetType == "decimal" && (existingDataType != "decimal" || existingPrecision != 18 || existingScale != 4))
                            needsModification = true;
                        else if (targetType == "datetime" && existingDataType != "datetime2")
                            needsModification = true;
                        else if (targetType.StartsWith("nvarchar"))
                        {
                            var targetLength = 255; // default
                            var match = System.Text.RegularExpressions.Regex.Match(targetType, @"nvarchar\((\d+)\)");
                            if (match.Success)
                                targetLength = int.Parse(match.Groups[1].Value);

                            if (existingDataType != "nvarchar" || existingMaxLength != targetLength)
                                needsModification = true;
                        }

                        // Check if nullability has changed
                        if (existingIsNullable != col.IsNullable)
                            needsModification = true;

                        if (needsModification)
                        {
                            var alterCmd = conn.CreateCommand();
                            if (currentTransaction != null)
                            {
                                alterCmd.Transaction = currentTransaction.GetDbTransaction() as SqlTransaction;
                            }
                            alterCmd.CommandText = $"ALTER TABLE [{tableName}] ALTER COLUMN [{col.TargetColumnName}] {sqlType} {nullSql};";
                            await alterCmd.ExecuteNonQueryAsync();
                        }
                    }
                }
            }
        }
        finally
        {
            // Always revert the execution context
            try
            {
                var revertCmd = conn.CreateCommand();
                revertCmd.CommandText = "REVERT";
                await revertCmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                Logger.Warn($"Failed to revert execution context: {ex.Message}");
            }

            // Don't close the connection if it was already open (managed by DbContext)
            if (wasConnectionClosed && conn.State == System.Data.ConnectionState.Open)
            {
                conn.Close();
            }
        }
    }

    private static string MapToSqlType(string inferred)
    {
        if (string.IsNullOrWhiteSpace(inferred)) return "nvarchar(255)";
        var s = inferred.ToLowerInvariant();
        return s switch
        {
            "int" => "int",
            "bigint" => "bigint",
            "decimal" => "decimal(18,4)",
            "datetime" => "datetime2",
            _ => s.StartsWith("nvarchar") ? s : "nvarchar(255)",
        };
    }

    /// <summary>
    /// Checks if the import table exists and returns the record count.
    /// Returns -1 if the table does not exist.
    /// </summary>
    public async Task<int> GetImportTableRecordCountAsync(Guid importTemplateId)
    {
        var importTemplate = await _importTemplateRepository.FirstOrDefaultAsync(importTemplateId);
        if (importTemplate == null)
            throw new UserFriendlyException("Import template not found.");

        var targetTable = importTemplate.TargetTableName;
        if (string.IsNullOrWhiteSpace(targetTable))
            throw new UserFriendlyException("Target table name is not configured on the import template.");

        if (targetTable.Contains('.'))
        {
            throw new UserFriendlyException("Target Table can not contain a .");
        }

        // parse schema and table
        var schema = "dbo";
        var tenantUser = "tenant_" + importTemplate.TenantId.ToString() + "_user";
        var tableName = targetTable;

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
            // Execute as the tenant-specific user
            //var executeAsCmd = conn.CreateCommand();
            //executeAsCmd.CommandText = $"EXECUTE AS USER = '{tenantUser}'";
            //executeAsCmd.Transaction = currentTransaction?.GetDbTransaction() as SqlTransaction;
            //await executeAsCmd.ExecuteNonQueryAsync();


            // check if table exists
            var checkTableCmd = conn.CreateCommand();
            if (currentTransaction != null)
            {
                checkTableCmd.Transaction = currentTransaction.GetDbTransaction() as SqlTransaction;
            }
            checkTableCmd.CommandText = @"
SELECT COUNT(1) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = @schema AND TABLE_NAME = @table";
            checkTableCmd.Parameters.Add(new SqlParameter("@schema", schema));
            checkTableCmd.Parameters.Add(new SqlParameter("@table", tableName));
            var existsObj = await checkTableCmd.ExecuteScalarAsync();


            if (existsObj == null || Convert.ToInt32(existsObj) == 0)
            {
                // Don't close the connection if it was already open (managed by DbContext)
                if (wasConnectionClosed && conn.State == System.Data.ConnectionState.Open)
                {
                    conn.Close();
                }
                return -1; // table does not exist
            }

            // table exists, get record count
            var countCmd = conn.CreateCommand();
            if (currentTransaction != null)
            {
                countCmd.Transaction = (SqlTransaction)currentTransaction.GetDbTransaction();
            }
            countCmd.CommandText = $"SELECT COUNT(1) FROM [{tableName}]";
            var countObj = await countCmd.ExecuteScalarAsync();

            // Don't close the connection if it was already open (managed by DbContext)
            if (wasConnectionClosed && conn.State == System.Data.ConnectionState.Open)
            {
                conn.Close();
            }

            return countObj != null ? Convert.ToInt32(countObj) : 0;
        }
        finally
        {
            // Connection cleanup is handled by the DbContext
        }
    }

    public async Task<List<GetTemplateColumnDefinitionForViewDto>> GetMappings(Guid importTemplateId)
    {
        var importTemplate = await _importTemplateRepository.FirstOrDefaultAsync(importTemplateId);
        if (importTemplate == null)
        {
            throw new Abp.UI.UserFriendlyException("Import template not found.");
        }

        if (string.IsNullOrWhiteSpace(importTemplate.FileLink))
        {
            throw new Abp.UI.UserFriendlyException("No file linked for this import template.");
        }

        // download blob bytes from Azure
        var fileUri = new Uri(importTemplate.FileLink);
        var segments = fileUri.AbsolutePath.TrimStart('/').Split('/');
        if (segments.Length < 2)
            throw new Abp.UI.UserFriendlyException("Invalid file link stored for import template.");

        // decode any percent-encoding in path segments
        var containerName = Uri.UnescapeDataString(segments[0]);
        var blobName = string.Join('/', segments.Skip(1).Select(s => Uri.UnescapeDataString(s)));

        var connectionString = _appConfiguration["AzureBlob:ConnectionString"];
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new Abp.UI.UserFriendlyException("Azure storage connection string is not configured.");

        var blobServiceClient = new BlobServiceClient(connectionString);
        var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
        // Use the account connection (connectionString) to authenticate and get the blob by name.
        // This is required when the stored FileLink is not a SAS URL. If FileLink contains a SAS token
        // you could use `new BlobClient(new Uri(importTemplate.FileLink))` instead.
        var blobClient = containerClient.GetBlobClient(blobName);

        byte[] fileBytes;
        using (var ms = new MemoryStream())
        {
            await blobClient.DownloadToAsync(ms);
            fileBytes = ms.ToArray();
        }

        var ext = Path.GetExtension(fileUri.LocalPath).ToLowerInvariant();

        List<IDictionary<string, object>> rows = new();

        if (ext == ".csv")
        {
            // Explicitly specify CSV format for MiniExcel
            using var ms2 = new MemoryStream(fileBytes);
            var enumerable = await ms2.QueryAsync(useHeaderRow: true, excelType: ExcelType.CSV);
            rows = enumerable.Cast<IDictionary<string, object>>().ToList();
        }
        else
        {
            // Excel formats (.xlsx, .xls)
            using var ms2 = new MemoryStream(fileBytes);
            var enumerable = await ms2.QueryAsync(useHeaderRow: true, excelType: ExcelType.XLSX);
            rows = enumerable.Cast<IDictionary<string, object>>().ToList();
        }

        if (rows.Count == 0)
        {
            return new List<GetTemplateColumnDefinitionForViewDto>();
        }

        var headers = rows.Select(r => r.Keys).First().ToList();

        var mappings = new List<TemplateColumnDefinitionDto>();

        int order = 0;
        foreach (var header in headers)
        {
            order++;
            // sample values
            var samples = rows.Take(20).Select(r => r.ContainsKey(header) ? r[header] : null).ToList();

            bool anyNull = samples.Any(s => s == null || string.IsNullOrWhiteSpace(s?.ToString()));

            // infer type
            string dataType = "string";
            if (samples.All(s => int.TryParse(s?.ToString(), out _)))
                dataType = "int";
            else if (samples.All(s => long.TryParse(s?.ToString(), out _)))
                dataType = "bigint";
            else if (samples.All(s => decimal.TryParse(s?.ToString(), out _)))
                dataType = "decimal";
            else if (samples.All(s => DateTime.TryParse(s?.ToString(), out _)))
                dataType = "datetime";
            else
                dataType = "nvarchar(255)";

            mappings.Add(new TemplateColumnDefinitionDto
            {
                Id = Guid.Empty,
                SourceColumnName = header,
                TargetColumnName = header.Replace(" ", "_").Replace("-", "_").Replace(".", "_").Trim(),
                DataType = dataType,
                IsNullable = anyNull,
                IsKey = false,
                ColumnOrder = order,
                ImportTemplateId = importTemplateId
            });
        }

        // Persist mappings to TemplateColumnDefinitions table
        // Delete existing definitions for this template
        try
        {
            var existing = await _templateColumnDefinitionRepository.GetAll().Where(t => t.ImportTemplateId == importTemplateId).ToListAsync();
            foreach (var ex in existing)
            {
                await _templateColumnDefinitionRepository.DeleteAsync(ex.Id);
            }

            // Insert new definitions
            var resultList = new List<GetTemplateColumnDefinitionForViewDto>();
            foreach (var dto in mappings)
            {
                var entity = new TemplateColumnDefinition
                {
                    SourceColumnName = dto.SourceColumnName,
                    TargetColumnName = dto.TargetColumnName,
                    DataType = dto.DataType,
                    IsNullable = dto.IsNullable,
                    IsKey = dto.IsKey,
                    ColumnOrder = dto.ColumnOrder,
                    ImportTemplateId = importTemplateId
                };

                if (AbpSession.TenantId != null)
                {
                    entity.TenantId = (int?)AbpSession.TenantId;
                }

                var inserted = await _templateColumnDefinitionRepository.InsertAsync(entity);

                var dtoOut = new TemplateColumnDefinitionDto
                {
                    Id = inserted.Id,
                    SourceColumnName = inserted.SourceColumnName,
                    TargetColumnName = inserted.TargetColumnName,
                    DataType = inserted.DataType,
                    IsNullable = inserted.IsNullable,
                    IsKey = inserted.IsKey,
                    ColumnOrder = inserted.ColumnOrder,
                    ImportTemplateId = inserted.ImportTemplateId
                };

                resultList.Add(new GetTemplateColumnDefinitionForViewDto
                {
                    TemplateColumnDefinition = dtoOut,
                    ImportTemplateName = importTemplate.Name
                });
            }

            return resultList;
        }
        catch (Exception ex)
        {
            // If persisting fails, still return inferred mappings but surface warning
            Logger.Warn(ex.Message);
            throw new UserFriendlyException("There was an error mapping: " + ex.Message);
            //            return mappings;
        }
    }

    public virtual async Task<PagedResultDto<GetImportTemplateForViewDto>> GetAll(GetAllImportTemplatesInput input)
    {

        var filteredImportTemplates = _importTemplateRepository.GetAll()
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Name.Contains(input.Filter) || e.Description.Contains(input.Filter) || e.FileType.Contains(input.Filter) || e.TargetTableName.Contains(input.Filter) || e.ImportStrategy.Contains(input.Filter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.DescriptionFilter), e => e.Description.Contains(input.DescriptionFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.FileTypeFilter), e => e.FileType.Contains(input.FileTypeFilter))
                        .WhereIf(!string.IsNullOrWhiteSpace(input.TargetTableNameFilter), e => e.TargetTableName.Contains(input.TargetTableNameFilter))
                        .WhereIf(input.ActiveFilter.HasValue && input.ActiveFilter > -1, e => (input.ActiveFilter == 1 && e.Active) || (input.ActiveFilter == 0 && !e.Active));

        var pagedAndFilteredImportTemplates = filteredImportTemplates
            .OrderBy(input.Sorting ?? "id asc")
            .PageBy(input);

        var importTemplates = from o in pagedAndFilteredImportTemplates
                              select new
                              {

                                  o.Name,
                                  o.Description,
                                  o.FileType,
                                  o.TargetTableName,
                                  o.ImportStrategy,
                                  o.Active,
                                  Id = o.Id
                              };

        var totalCount = await filteredImportTemplates.CountAsync();

        var dbList = await importTemplates.ToListAsync();
        var results = new List<GetImportTemplateForViewDto>();

        foreach (var o in dbList)
        {
            var res = new GetImportTemplateForViewDto()
            {
                ImportTemplate = new ImportTemplateDto
                {

                    Name = o.Name,
                    Description = o.Description,
                    FileType = o.FileType,
                    TargetTableName = o.TargetTableName,
                    ImportStrategy = o.ImportStrategy,
                    Active = o.Active,
                    Id = o.Id,
                }
            };

            results.Add(res);
        }

        return new PagedResultDto<GetImportTemplateForViewDto>(
            totalCount,
            results
        );

    }

    public virtual async Task<GetImportTemplateForViewDto> GetImportTemplateForView(EntityDto<Guid> input)
    {
        var importTemplate = await _importTemplateRepository.GetAsync(input.Id);

        var output = new GetImportTemplateForViewDto { ImportTemplate = ObjectMapper.Map<ImportTemplateDto>(importTemplate) };

        return output;
    }

    [AbpAuthorize(AppPermissions.Pages_ImportTemplates_Edit)]
    public virtual async Task<GetImportTemplateForEditOutput> GetImportTemplateForEdit(EntityDto<Guid> input)
    {
        var importTemplate = await _importTemplateRepository.FirstOrDefaultAsync(input.Id);

        var output = new GetImportTemplateForEditOutput { ImportTemplate = ObjectMapper.Map<CreateOrEditImportTemplateDto>(importTemplate) };

        return output;
    }

    public virtual async Task CreateOrEdit(CreateOrEditImportTemplateDto input)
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

    [AbpAuthorize(AppPermissions.Pages_ImportTemplates_Create)]
    protected virtual async Task Create(CreateOrEditImportTemplateDto input)
    {
        var importTemplate = ObjectMapper.Map<ImportTemplate>(input);

        if (AbpSession.TenantId != null)
        {
            importTemplate.TenantId = (int?)AbpSession.TenantId;
        }

        await _importTemplateRepository.InsertAsync(importTemplate);

    }

    [AbpAuthorize(AppPermissions.Pages_ImportTemplates_Edit)]
    protected virtual async Task Update(CreateOrEditImportTemplateDto input)
    {
        var importTemplate = await _importTemplateRepository.FirstOrDefaultAsync((Guid)input.Id);
        ObjectMapper.Map(input, importTemplate);

    }

    [AbpAuthorize(AppPermissions.Pages_ImportTemplates_Delete)]
    public virtual async Task Delete(EntityDto<Guid> input)
    {
        await _importTemplateRepository.DeleteAsync(input.Id);
    }

    public virtual async Task<FileDto> GetImportTemplatesToExcel(GetAllImportTemplatesForExcelInput input)
    {

        var filteredImportTemplates = (await _importTemplateRepository.GetAllReadonlyAsync())
                    .WhereIf(!string.IsNullOrWhiteSpace(input.Filter), e => false || e.Name.Contains(input.Filter) || e.Description.Contains(input.Filter) || e.FileType.Contains(input.Filter) || e.TargetTableName.Contains(input.Filter) || e.ImportStrategy.Contains(input.Filter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.NameFilter), e => e.Name.Contains(input.NameFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.DescriptionFilter), e => e.Description.Contains(input.DescriptionFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.FileTypeFilter), e => e.FileType.Contains(input.FileTypeFilter))
                    .WhereIf(!string.IsNullOrWhiteSpace(input.TargetTableNameFilter), e => e.TargetTableName.Contains(input.TargetTableNameFilter))
                    .WhereIf(input.ActiveFilter.HasValue && input.ActiveFilter > -1, e => (input.ActiveFilter == 1 && e.Active) || (input.ActiveFilter == 0 && !e.Active));

        var query = (from o in filteredImportTemplates
                     select new GetImportTemplateForViewDto()
                     {
                         ImportTemplate = new ImportTemplateDto
                         {
                             Name = o.Name,
                             Description = o.Description,
                             FileType = o.FileType,
                             TargetTableName = o.TargetTableName,
                             ImportStrategy = o.ImportStrategy,
                             Active = o.Active,
                             Id = o.Id
                         }
                     });

        var importTemplateListDtos = await query.ToListAsync();

        return await _importTemplatesExcelExporter.ExportToFile(importTemplateListDtos, input.SelectedColumns);
    }

    public async Task<List<string>> GetImportTemplateExcelColumnsToExcel()
    {
        return await Task.FromResult(EntityExportHelper.GetEntityColumnNames<ImportTemplateDto>());
    }

    /// <summary>
    /// Creates a Dataset from an ImportTemplate with proper schema information for Anthropic AI.
    /// The Dataset will include the table schema with column definitions formatted for AI queries.
    /// </summary>
    [AbpAuthorize(AppPermissions.Pages_ImportTemplates_Edit)]
    public virtual async Task<Guid> CreateDatasetFromImportTemplateAsync(Guid importTemplateId)
    {
        var importTemplate = await _importTemplateRepository.FirstOrDefaultAsync(importTemplateId);
        if (importTemplate == null)
            throw new UserFriendlyException("Import template not found.");

        if (string.IsNullOrWhiteSpace(importTemplate.TargetTableName))
            throw new UserFriendlyException("Import template must have a target table name.");

        // Get column definitions
        var columns = await _templateColumnDefinitionRepository.GetAll()
            .Where(c => c.ImportTemplateId == importTemplateId)
            .OrderBy(c => c.ColumnOrder)
            .ToListAsync();

        if (columns == null || columns.Count == 0)
            throw new UserFriendlyException("No column definitions found for this import template.");

        // Build the system prompt with table schema in Anthropic-friendly format
        var schemaInfo = BuildTableSchemaForAnthrop(importTemplate.TargetTableName, columns);

        var systemPrompt = $@"You are an MS SQL expert who queries the {importTemplate.TargetTableName} table. 
When prompted, return ONLY the SQL SELECT statement that should be executed, based upon the user prompt.

{schemaInfo}

Guidelines:
- Always use proper SQL syntax for SQL Server
- Use appropriate JOIN clauses when needed
- Include relevant WHERE clauses based on the user's request
- Return only the SQL statement without any explanation or markdown formatting
- Do not include semicolons at the end of statements";

        // Create the dataset
        var dataset = new Dataset
        {
            Name = importTemplate.TargetTableName,
            SystemPrompt = systemPrompt,
            ConnectionType = "Internal",
            AIEndPoint = "Anthropic",
            ConnectionString = null // Internal connection uses the default connection
        };

        if (AbpSession.TenantId != null)
        {
            dataset.TenantId = (int?)AbpSession.TenantId;
        }

        await _datasetRepository.InsertAsync(dataset);
        await CurrentUnitOfWork.SaveChangesAsync();

        return dataset.Id;
    }

    /// <summary>
    /// Builds a table schema description in a format optimized for Anthropic's Claude AI.
    /// Uses a clear, structured format that helps the AI understand the table structure.
    /// </summary>
    private string BuildTableSchemaForAnthrop(string tableName, List<TemplateColumnDefinition> columns)
    {
        var schemaBuilder = new System.Text.StringBuilder();

        schemaBuilder.AppendLine($"Table Schema: {tableName}");
        schemaBuilder.AppendLine("Columns:");

        foreach (var column in columns.OrderBy(c => c.ColumnOrder))
        {
            var keyIndicator = column.IsKey ? " (PRIMARY KEY)" : "";
            var nullIndicator = column.IsNullable ? "NULL" : "NOT NULL";

            schemaBuilder.AppendLine($"  - {column.TargetColumnName}: {column.DataType} {nullIndicator}{keyIndicator}");
        }

        return schemaBuilder.ToString();
    }

}