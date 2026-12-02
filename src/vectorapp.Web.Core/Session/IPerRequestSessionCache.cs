using System.Threading.Tasks;
using vectorapp.Sessions.Dto;

namespace vectorapp.Web.Session;

public interface IPerRequestSessionCache
{
    Task<GetCurrentLoginInformationsOutput> GetCurrentLoginInformationsAsync();
}

