


using System;
using System.ComponentModel.DataAnnotations;
using vectorapp.Configuration;


namespace vectorapp.crm.Dtos;

public class CreateMessageTemplateForLookupInput
{

		[Required]
		[StringLength(MessageTemplateConsts.MaxMessageLength, MinimumLength = MessageTemplateConsts.MinMessageLength)]
		public string Message { get; set; }

		
		[Required]
		[StringLength(MessageTemplateConsts.MaxCategoryLength, MinimumLength = MessageTemplateConsts.MinCategoryLength)]
		public string Category { get; set; }

		
		[Required]
		[StringLength(MessageTemplateConsts.MaxNameLength, MinimumLength = MessageTemplateConsts.MinNameLength)]
		public string Name { get; set; }

		
		public bool Disabled { get; set; }

		
}
