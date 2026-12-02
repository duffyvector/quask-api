using System;
using Abp.Application.Services.Dto;

namespace vectorapp.Configuration.Dtos;

public class ImportErrorDto : EntityDto<Guid>
{
    public long RowNumber { get; set; }

    public string ErrorMessage { get; set; }

    public string RowData { get; set; }

    public Guid? ImportJobId { get; set; }

}