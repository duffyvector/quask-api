using vectorapp.Auditing.Dto;
using vectorapp.Dto;
using vectorapp.EntityChanges.Dto;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace vectorapp.Auditing.Exporting;

public interface IAuditLogListExcelExporter
{
    Task<FileDto> ExportToFile(List<AuditLogListDto> auditLogListDtos);

    Task<FileDto> ExportToFile(List<EntityChangeListDto> entityChangeListDtos);
}
