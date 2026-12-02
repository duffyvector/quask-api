


using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.Configuration.Dtos;

public class CreateOrEditTemplateRecordTypeDto : EntityDto<Guid?>
{

		[Required]
		[StringLength(TemplateRecordTypeConsts.MaxNameLength, MinimumLength = TemplateRecordTypeConsts.MinNameLength)]
		public string Name { get; set; }
		
		
		[Required]
		public string Json { get; set; }
		
		

}
