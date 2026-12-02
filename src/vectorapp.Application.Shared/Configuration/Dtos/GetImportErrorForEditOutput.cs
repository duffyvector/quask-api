using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetImportErrorForEditOutput
{
    public CreateOrEditImportErrorDto ImportError { get; set; }

    public string ImportJobFilename { get; set; }

}