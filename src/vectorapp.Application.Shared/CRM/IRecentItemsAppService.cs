using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Application.Services;
using vectorapp.crm.Dtos;

namespace vectorapp.crm;

public interface IRecentItemsAppService : IApplicationService
{
    Task<List<RecentItemDto>> GetAllRecentItems();
}
