using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class GetOpportunityForEditOutput
{
    public CreateOrEditOpportunityDto Opportunity { get; set; }

		public string ProductCategoryName { get; set;}

		public string ProductCategoryName1 { get; set;}

		public string ProductCategoryName2 { get; set;}

		public string ProductCategoryName3 { get; set;}

		public string ProductCategoryName4 { get; set;}

		public string UserName { get; set;}

		public string OpportunitySourceName { get; set;}

		public string UserName1 { get; set;}

		public string ContactName { get; set; }



}
