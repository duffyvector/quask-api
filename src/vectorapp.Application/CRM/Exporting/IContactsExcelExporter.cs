using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

namespace vectorapp.CRM.Exporting;

public interface IContactsExcelExporter
{
    Task<FileDto> ExportToFile(List<GetContactForViewDto> contacts, List<string> selectedColumns);
}