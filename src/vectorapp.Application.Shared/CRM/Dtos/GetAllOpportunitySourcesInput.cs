using Abp.Application.Services.Dto;
using System;

namespace vectorapp.crm.Dtos;

public class GetAllOpportunitySourcesInput : PagedAndSortedResultRequestDto
{
    public string Filter { get; set; }

		public string NameFilter { get; set; }

		public DateTime? MaxStartDtmFilter { get; set; }
		public DateTime? MinStartDtmFilter { get; set; }

		public DateTime? MaxEndDtmFilter { get; set; }
		public DateTime? MinEndDtmFilter { get; set; }

		public string CategoryFilter { get; set; }



}
