using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

namespace vectorapp.CRM.Exporting;

public interface ICommunicationThreadsExcelExporter
{
    Task<FileDto> ExportToFile(List<GetCommunicationThreadForViewDto> communicationThreads, List<string> selectedColumns);
}