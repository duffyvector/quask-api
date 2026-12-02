using System.Threading.Tasks;
using Abp.Domain.Policies;

namespace vectorapp.Authorization.Users;

public interface IUserPolicy : IPolicy
{
    Task CheckMaxUserCountAsync(int tenantId);
}

