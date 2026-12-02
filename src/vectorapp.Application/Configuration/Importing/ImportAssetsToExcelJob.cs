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

public class ImportAssetsToExcelJob(
    IObjectMapper objectMapper,
    IUnitOfWorkManager unitOfWorkManager,
    AssetListExcelDataReader dataReader,
    InvalidAssetExporter invalidEntityExporter,
    IAppNotifier appNotifier,
    IRepository<Asset, Guid> assetRepository,

    IBinaryObjectManager binaryObjectManager)
    : ImportToExcelJobBase<ImportAssetDto, AssetListExcelDataReader, InvalidAssetExporter>(appNotifier,
        binaryObjectManager, unitOfWorkManager, dataReader, invalidEntityExporter)
{
    public override string ErrorMessageKey => "FileCantBeConvertedToAssetList";

    public override string SuccessMessageKey => "AllAssetsSuccessfullyImportedFromExcel";

    protected override async Task CreateEntityAsync(ImportAssetDto entity)
    {
        var asset = objectMapper.Map<Asset>(entity);

        // Add your custom validation here.

        await assetRepository.InsertAsync(asset);
    }
}