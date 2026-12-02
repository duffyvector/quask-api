using System.Threading.Tasks;
using Abp.Application.Services;
using vectorapp.Sessions.Dto;

namespace vectorapp.Sessions;

public interface ISessionAppService : IApplicationService
{
    Task<GetCurrentLoginInformationsOutput> GetCurrentLoginInformations();

    Task<UpdateUserSignInTokenOutput> UpdateUserSignInToken();
}

