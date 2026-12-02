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

public class ImportConnectionsToExcelJob(
    IObjectMapper objectMapper,
    IUnitOfWorkManager unitOfWorkManager,
    ConnectionListExcelDataReader dataReader,
    InvalidConnectionExporter invalidEntityExporter,
    IAppNotifier appNotifier,
    IRepository<Connection, Guid> connectionRepository,

    IBinaryObjectManager binaryObjectManager)
    : ImportToExcelJobBase<ImportConnectionDto, ConnectionListExcelDataReader, InvalidConnectionExporter>(appNotifier,
        binaryObjectManager, unitOfWorkManager, dataReader, invalidEntityExporter)
{
    public override string ErrorMessageKey => "FileCantBeConvertedToConnectionList";

    public override string SuccessMessageKey => "AllConnectionsSuccessfullyImportedFromExcel";

    protected override async Task CreateEntityAsync(ImportConnectionDto entity)
    {
        var connection = objectMapper.Map<Connection>(entity);

        // Add your custom validation here.

        await connectionRepository.InsertAsync(connection);
    }
}