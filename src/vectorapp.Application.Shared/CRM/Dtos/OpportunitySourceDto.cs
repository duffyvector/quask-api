


using System;
using Abp.Application.Services.Dto;

namespace vectorapp.crm.Dtos;

public class OpportunitySourceDto : EntityDto<Guid>
{
		public string Name { get; set; }

		public DateTime? StartDtm { get; set; }

		public DateTime? EndDtm { get; set; }

		public string Category { get; set; }



}
