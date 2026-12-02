using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllExportJobExecutionsInput : PagedAndSortedResultRequestDto
{
    public Guid? ExportJobIdFilter { get; set; }

    public string Filter { get; set; }

    public string StatusFilter { get; set; }

    public DateTime? MaxExecutedAtFilter { get; set; }
    public DateTime? MinExecutedAtFilter { get; set; }

    public DateTime? MaxCompletedAtFilter { get; set; }
    public DateTime? MinCompletedAtFilter { get; set; }

    public long? MaxDurationMillisectondsFilter { get; set; }
    public long? MinDurationMillisectondsFilter { get; set; }
    public long? MaxRowsProcessedFilter { get; set; }
    public long? MinRowsProcessedFilter { get; set; }
    public long? MaxRowsExportedFilter { get; set; }
    public long? MinRowsExportedFilter { get; set; }
    public string ErrorMessageFilter { get; set; }

    public string LogDetailsFilter { get; set; }

    public string ExportJobNameFilter { get; set; }

}
