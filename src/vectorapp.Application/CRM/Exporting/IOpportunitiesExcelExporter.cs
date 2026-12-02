using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

namespace vectorapp.crm.Exporting;

public interface IOpportunitiesExcelExporter
{
    Task<FileDto> ExportToFile(List<GetOpportunityForViewDto> opportunities, List<string> selectedColumns);
}
