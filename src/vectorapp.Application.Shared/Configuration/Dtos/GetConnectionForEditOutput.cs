using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class GetConnectionForEditOutput
{
    public CreateOrEditConnectionDto Connection { get; set; }

}