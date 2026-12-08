using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class GetContactAttachmentForEditOutput
{
    public CreateOrEditContactAttachmentDto ContactAttachment { get; set; }

		public string ContactLastName { get; set;}


public string FileFileName { get; set; }
		
		
}
