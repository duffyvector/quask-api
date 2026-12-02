using vectorapp.Configuration;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Domain.Uow;
using Abp.IdentityFramework;
using Abp.Extensions;
using Abp.ObjectMapping;
using Abp.Domain.Repositories;
using Microsoft.AspNetCore.Identity;
using vectorapp.Configuration.Importing.Dto;
using vectorapp.Configuration.Dtos;
using vectorapp.DataImporting.Excel;
using vectorapp.Notifications;
using vectorapp.Storage;
using System;
using Abp.UI;

namespace vectorapp.Configuration;

public class ImportExportJobExecutionsToExcelJob(
    IObjectMapper objectMapper,
    IUnitOfWorkManager unitOfWorkManager,
    ExportJobExecutionListExcelDataReader dataReader,
    InvalidExportJobExecutionExporter invalidEntityExporter,
    IAppNotifier appNotifier,
    IRepository<ExportJobExecution, Guid> exportJobExecutionRepository,
    IRepository<ExportJob, Guid> _lookupExportJobRepository,
    IBinaryObjectManager binaryObjectManager)
    : ImportToExcelJobBase<ImportExportJobExecutionDto, ExportJobExecutionListExcelDataReader, InvalidExportJobExecutionExporter>(appNotifier,
        binaryObjectManager, unitOfWorkManager, dataReader, invalidEntityExporter)
{
    public override string ErrorMessageKey => "FileCantBeConvertedToExportJobExecutionList";

    public override string SuccessMessageKey => "AllExportJobExecutionsSuccessfullyImportedFromExcel";

    protected override async Task CreateEntityAsync(ImportExportJobExecutionDto entity)
    {
        var exportJobExecution = objectMapper.Map<ExportJobExecution>(entity);

        if (entity.ExportJobId.HasValue)
        {
            exportJobExecution.ExportJobFk = await _lookupExportJobRepository.GetAsync(entity.ExportJobId.Value);
        }

        // Add your custom validation here.

        await exportJobExecutionRepository.InsertAsync(exportJobExecution);
    }
}