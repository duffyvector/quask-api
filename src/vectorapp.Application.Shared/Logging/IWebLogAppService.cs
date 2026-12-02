using Abp.Application.Services;
using vectorapp.Dto;
using vectorapp.Logging.Dto;

namespace vectorapp.Logging;

public interface IWebLogAppService : IApplicationService
{
    GetLatestWebLogsOutput GetLatestWebLogs();

    FileDto DownloadWebLogs();
}

