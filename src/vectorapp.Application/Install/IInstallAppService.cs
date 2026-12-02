using System.Threading.Tasks;
using Abp.Application.Services;
using vectorapp.Install.Dto;

namespace vectorapp.Install;

public interface IInstallAppService : IApplicationService
{
    Task Setup(InstallDto input);

    AppSettingsJsonDto GetAppSettingsJson();

    CheckDatabaseOutput CheckDatabase();
}
