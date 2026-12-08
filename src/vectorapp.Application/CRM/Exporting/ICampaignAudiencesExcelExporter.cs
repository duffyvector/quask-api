using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

namespace vectorapp.crm.Exporting;

public interface ICampaignAudiencesExcelExporter
{
    Task<FileDto> ExportToFile(List<GetCampaignAudienceForViewDto> campaignAudiences, List<string> selectedColumns);
}
