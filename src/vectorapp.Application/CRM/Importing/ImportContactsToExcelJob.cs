using vectorapp.Authorization.Users;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Domain.Uow;
using Abp.IdentityFramework;
using Abp.Extensions;
using Abp.ObjectMapping;
using Abp.Domain.Repositories;
using Microsoft.AspNetCore.Identity;
using vectorapp.crm.Importing.Dto;
using vectorapp.crm.Dtos;
using vectorapp.DataImporting.Excel;
using vectorapp.Notifications;
using vectorapp.Storage;
using System;
using Abp.UI;

namespace vectorapp.crm;

public class ImportContactsToExcelJob(
    IObjectMapper objectMapper,
    IUnitOfWorkManager unitOfWorkManager,
    ContactListExcelDataReader dataReader,
    InvalidContactExporter invalidEntityExporter,
    IAppNotifier appNotifier,
    IRepository<Contact, Guid> contactRepository,
    IRepository<User, long> _lookupUserRepository,
    IBinaryObjectManager binaryObjectManager)
    : ImportToExcelJobBase<ImportContactDto, ContactListExcelDataReader, InvalidContactExporter>(appNotifier,
        binaryObjectManager, unitOfWorkManager, dataReader, invalidEntityExporter)
{
    public override string ErrorMessageKey => "FileCantBeConvertedToContactList";

    public override string SuccessMessageKey => "AllContactsSuccessfullyImportedFromExcel";

    protected override async Task CreateEntityAsync(ImportContactDto entity)
    {
        var contact = objectMapper.Map<Contact>(entity);

        if (entity.ProvisionUserId.HasValue)
        {
            contact.ProvisionUserFk = await _lookupUserRepository.GetAsync(entity.ProvisionUserId.Value);
        }

        // Add your custom validation here.

        await contactRepository.InsertAsync(contact);
    }
}