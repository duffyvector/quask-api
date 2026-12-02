using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class GetContactForEditOutput
{
    public CreateOrEditContactDto Contact { get; set; }

    public string UserName { get; set; }

}