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

namespace vectorapp.Configuration.Importing;

public class ImportDatasetsToExcelJob(
    IObjectMapper objectMapper,
    IUnitOfWorkManager unitOfWorkManager,
    DatasetListExcelDataReader dataReader,
    InvalidDatasetExporter invalidEntityExporter,
    IAppNotifier appNotifier,
    IRepository<Dataset, Guid> datasetRepository,

    IBinaryObjectManager binaryObjectManager)
    : ImportToExcelJobBase<ImportDatasetDto, DatasetListExcelDataReader, InvalidDatasetExporter>(appNotifier,
        binaryObjectManager, unitOfWorkManager, dataReader, invalidEntityExporter)
{
    public override string ErrorMessageKey => "FileCantBeConvertedToDatasetList";

    public override string SuccessMessageKey => "AllDatasetsSuccessfullyImportedFromExcel";

    protected override async Task CreateEntityAsync(ImportDatasetDto entity)
    {
        var dataset = objectMapper.Map<Dataset>(entity);

        // Add your custom validation here.

        await datasetRepository.InsertAsync(dataset);
    }
}