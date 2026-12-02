using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditImportErrorDto : EntityDto<Guid?>
{

    public long RowNumber { get; set; }

    public string ErrorMessage { get; set; }

    public string RowData { get; set; }

    public Guid? ImportJobId { get; set; }

}