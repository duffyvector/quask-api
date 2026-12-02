using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;


namespace vectorapp.crm.Dtos;

public class GetAllOpportunitiesForExcelInput: IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
		public string NameFilter { get; set; }

		public string CommentsFilter { get; set; }

		public DateTime? MaxTakenOnDtmFilter { get; set; }
		public DateTime? MinTakenOnDtmFilter { get; set; }

		public string StatusFilter { get; set; }

		public DateTime? MaxLastContactDtmFilter { get; set; }
		public DateTime? MinLastContactDtmFilter { get; set; }

		public DateTime? MaxFirstAppointmentDtmFilter { get; set; }
		public DateTime? MinFirstAppointmentDtmFilter { get; set; }

		public DateTime? MaxFirstQuoteDtmFilter { get; set; }
		public DateTime? MinFirstQuoteDtmFilter { get; set; }

		public DateTime? MaxFirstContractDtmFilter { get; set; }
		public DateTime? MinFirstContractDtmFilter { get; set; }

		public DateTime? MaxCanceledDtmFilter { get; set; }
		public DateTime? MinCanceledDtmFilter { get; set; }

		public DateTime? MaxFollowUpDtmFilter { get; set; }
		public DateTime? MinFollowUpDtmFilter { get; set; }

		public int? RehashFilter { get; set; }

		public int? LostFilter { get; set; }

		public string ChannelFilter { get; set; }

		public string UtmCampaignFilter { get; set; }

		public string UtmSourceFilter { get; set; }

		public string UtmMediumFilter { get; set; }

		public string ExternalIdFilter { get; set; }

		public string LostReasonFilter { get; set; }


		 public string ProductCategoryNameFilter { get; set; }
		 		 public string UserNameFilter { get; set; }
					public  long? TakerIdFilter { get; set; }

		 		 public string OpportunitySourceNameFilter { get; set; }
					public  Guid? OpportunitySourceIdFilter { get; set; }

		 		 public string UserName1Filter { get; set; }
					public  long? OwnerIdFilter { get; set; }

			    public Guid? ContactIdFilter { get; set; }

}
