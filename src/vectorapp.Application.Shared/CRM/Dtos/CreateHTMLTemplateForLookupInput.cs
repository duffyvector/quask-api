


using System;
using System.ComponentModel.DataAnnotations;
using vectorapp.Configuration;

namespace vectorapp.crm.Dtos;

public class CreateHTMLTemplateForLookupInput
{

		[Required]
		[StringLength(HTMLTemplateConsts.MaxNameLength, MinimumLength = HTMLTemplateConsts.MinNameLength)]
		public string Name { get; set; }

		
		public string HTML { get; set; }

		
}
