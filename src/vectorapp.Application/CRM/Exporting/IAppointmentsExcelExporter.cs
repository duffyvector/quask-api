using System.Collections.Generic;
using System.Threading.Tasks;
using vectorapp.crm.Dtos;
using vectorapp.Dto;

namespace vectorapp.crm.Exporting;

public interface IAppointmentsExcelExporter
{
    Task<FileDto> ExportToFile(List<GetAppointmentForViewDto> appointments, List<string> selectedColumns);
}
