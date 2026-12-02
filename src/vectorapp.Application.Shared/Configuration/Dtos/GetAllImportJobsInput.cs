using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllImportJobsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string FilenameFilter { get; set; }

    public string FileTypeFilter { get; set; }

    public string TargetTableNameFilter { get; set; }

    public string ImpportStrategyFilter { get; set; }

    public string StatusFilter { get; set; }

    public long? MaxTotalRowsFilter { get; set; }
    public long? MinTotalRowsFilter { get; set; }
    public long? MaxInsertedRowsFilter { get; set; }
    public long? MinInsertedRowsFilter { get; set; }
    public long? MaxUpdatedRowsFilter { get; set; }
    public long? MinUpdatedRowsFilter { get; set; }
    public long? MaxFailedRowsFilter { get; set; }
    public long? MinFailedRowsFilter { get; set; }
    public DateTime? MaxStartedDateFilter { get; set; }
    public DateTime? MinStartedDateFilter { get; set; }

    public DateTime? MaxCompletedDateFilter { get; set; }
    public DateTime? MinCompletedDateFilter { get; set; }

    public string ErrorMessageFilter { get; set; }

    public int? MaxVersionNumberFilter { get; set; }
    public int? MinVersionNumberFilter { get; set; }
    public string PeriodFilter { get; set; }

    public Guid? ImportTemplateIdFilter { get; set; }

}