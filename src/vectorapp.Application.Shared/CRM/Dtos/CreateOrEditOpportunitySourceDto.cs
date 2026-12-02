


using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class CreateOrEditOpportunitySourceDto : EntityDto<Guid?>
{

		[Required]
		[StringLength(OpportunitySourceConsts.MaxNameLength, MinimumLength = OpportunitySourceConsts.MinNameLength)]
		public string Name { get; set; }
		
		
		public DateTime? StartDtm { get; set; }
		
		
		public DateTime? EndDtm { get; set; }
		
		
		[Required]
		[StringLength(OpportunitySourceConsts.MaxCategoryLength, MinimumLength = OpportunitySourceConsts.MinCategoryLength)]
		public string Category { get; set; }
		
		

}
