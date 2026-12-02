using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllImportColumnMappingsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public string SourceColumnNameFilter { get; set; }

    public string TargetColumnNameFilter { get; set; }

    public string DataTypeFilter { get; set; }

    public long? MaxRowsProcessedFilter { get; set; }
    public long? MinRowsProcessedFilter { get; set; }
    public long? MaxValidationErrorsFilter { get; set; }
    public long? MinValidationErrorsFilter { get; set; }

    public string ImportJobFilenameFilter { get; set; }

    public string TemplateColumnDefinitionSourceColumnNameFilter { get; set; }

}