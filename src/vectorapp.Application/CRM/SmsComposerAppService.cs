using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using vectorapp.Authorization;
using vectorapp.Configuration;

namespace vectorapp.crm;

[AbpAuthorize(AppPermissions.Pages_TextMessages, AppPermissions.Pages_TextMessages_Create, RequireAllPermissions = true)]
public class SmsComposerAppService(IRepository<Connection, Guid> connections)
    : vectorappAppServiceBase, ISmsComposerAppService
{
    public virtual async Task<List<SmsSenderOptionDto>> GetSenders()
    {
        return await connections.GetAll()
            .Where(connection => connection.TenantId == AbpSession.TenantId)
            .Where(connection => connection.ConnectionType == "Twilio")
            .Where(connection => connection.IsActive)
            .OrderBy(connection => connection.Name)
            .Select(connection => new SmsSenderOptionDto
            {
                Id = connection.Id,
                Name = connection.Name,
                PhoneNumber = connection.TwilioFromNumber
            }).ToListAsync();
    }
}
