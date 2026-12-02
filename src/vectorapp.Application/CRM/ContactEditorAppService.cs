using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Abp.Application.Services.Dto;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Domain.Uow;
using Abp.UI;
using Microsoft.EntityFrameworkCore;
using vectorapp.Authorization;
using vectorapp.crm.Dtos;
using vectorapp.crm;

namespace vectorapp.crm;

[AbpAuthorize(AppPermissions.Pages_Contacts)]
public class ContactEditorAppService(
    IRepository<Contact, Guid> contacts,
    IRepository<ContactInformation, Guid> information) : vectorappAppServiceBase, IContactEditorAppService
{
    [AbpAuthorize(AppPermissions.Pages_Contacts_Edit, AppPermissions.Pages_ContactInformations, RequireAllPermissions = true)]
    public virtual async Task<List<CreateOrEditContactInformationDto>> GetContactInformation(EntityDto<Guid> input)
    {
        await contacts.GetAll().Where(c => c.Id == input.Id && c.TenantId == AbpSession.TenantId).FirstAsync();
        var rows = await information.GetAll()
            .Where(i => i.ContactId == input.Id && i.TenantId == AbpSession.TenantId)
            .OrderByDescending(i => i.IsPrimary).ThenBy(i => i.Type).ThenBy(i => i.CreationTime).ToListAsync();
        return ObjectMapper.Map<List<CreateOrEditContactInformationDto>>(rows);
    }

    // Contact and changed information rows commit together, including on first creation.
    [UnitOfWork(true)]
    public virtual async Task Save(SaveContactDetailsInput input)
    {
        await PermissionChecker.AuthorizeAsync(input.Contact.Id.HasValue
            ? AppPermissions.Pages_Contacts_Edit : AppPermissions.Pages_Contacts_Create);
        Validator.ValidateObject(input.Contact, new ValidationContext(input.Contact), true);
        var changes = input.ContactInformations ?? new();
        foreach (var row in changes)
        {
            Validator.ValidateObject(row, new ValidationContext(row), true);
            await PermissionChecker.AuthorizeAsync(AppPermissions.Pages_ContactInformations);
            await PermissionChecker.AuthorizeAsync(row.Id.HasValue
                ? AppPermissions.Pages_ContactInformations_Edit : AppPermissions.Pages_ContactInformations_Create);
            if (string.IsNullOrWhiteSpace(row.Value))
                throw new UserFriendlyException(L("ContactInformationValueRequired"));
        }

        Contact contact;
        if (input.Contact.Id.HasValue)
        {
            contact = await contacts.GetAll()
                .Where(c => c.Id == input.Contact.Id.Value && c.TenantId == AbpSession.TenantId).FirstAsync();
            ObjectMapper.Map(input.Contact, contact);
        }
        else
        {
            contact = ObjectMapper.Map<Contact>(input.Contact);
            contact.Id = Guid.NewGuid();
            contact.TenantId = AbpSession.TenantId;
            await contacts.InsertAsync(contact);
        }

        foreach (var row in changes)
        {
            ContactInformation entity;
            if (row.Id.HasValue)
            {
                entity = await information.GetAll().Where(i => i.Id == row.Id.Value
                    && i.ContactId == contact.Id && i.TenantId == AbpSession.TenantId).FirstAsync();
                ObjectMapper.Map(row, entity);
            }
            else
            {
                entity = ObjectMapper.Map<ContactInformation>(row);
                entity.Id = Guid.NewGuid();
                await information.InsertAsync(entity);
            }
            entity.ContactId = contact.Id;
            entity.TenantId = AbpSession.TenantId;
        }
    }
}
