using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditPromptDto : EntityDto<Guid?>
{

    [Required]
    public string UserPrompt { get; set; }

    public string Command { get; set; }

    public string ResultSet { get; set; }

    public Guid? DatasetId { get; set; }

    public Guid? ContactId { get; set; }

}