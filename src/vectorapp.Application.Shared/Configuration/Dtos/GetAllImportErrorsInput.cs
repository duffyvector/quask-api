using Abp.Application.Services.Dto;
using System;

namespace vectorapp.Configuration.Dtos;

public class GetAllImportErrorsInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

    public long? MaxRowNumberFilter { get; set; }
    public long? MinRowNumberFilter { get; set; }
    public string ErrorMessageFilter { get; set; }

    public string RowDataFilter { get; set; }

    public string ImportJobFilenameFilter { get; set; }

    public Guid? ImportTemplateIdFilter { get; set; }

}