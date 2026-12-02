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

public class ImportLookupListsToExcelJob(
    IObjectMapper objectMapper,
    IUnitOfWorkManager unitOfWorkManager,
    LookupListListExcelDataReader dataReader,
    InvalidLookupListExporter invalidEntityExporter,
    IAppNotifier appNotifier,
    IRepository<LookupList, Guid> lookupListRepository,

    IBinaryObjectManager binaryObjectManager)
    : ImportToExcelJobBase<ImportLookupListDto, LookupListListExcelDataReader, InvalidLookupListExporter>(appNotifier,
        binaryObjectManager, unitOfWorkManager, dataReader, invalidEntityExporter)
{
    public override string ErrorMessageKey => "FileCantBeConvertedToLookupListList";

    public override string SuccessMessageKey => "AllLookupListsSuccessfullyImportedFromExcel";

    protected override async Task CreateEntityAsync(ImportLookupListDto entity)
    {
        var lookupList = objectMapper.Map<LookupList>(entity);

        // Add your custom validation here.

        await lookupListRepository.InsertAsync(lookupList);
    }
}