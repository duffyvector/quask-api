using Abp;
using System.Threading.Tasks;

namespace vectorapp.Authorization.Users.DataCleaners;

public interface IUserDataCleaner
{
    Task CleanUserData(UserIdentifier userIdentifier);
}

