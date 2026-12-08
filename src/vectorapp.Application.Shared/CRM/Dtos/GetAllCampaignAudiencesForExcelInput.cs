using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;


namespace vectorapp.crm.Dtos;

public class GetAllCampaignAudiencesForExcelInput: IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
		public int? AddTypeFilter { get; set; }

		public DateTime? MaxExitDtmFilter { get; set; }
		public DateTime? MinExitDtmFilter { get; set; }

		public int? SuccessFilter { get; set; }


		 public string ContactFirstNameFilter { get; set; }
					public  Guid? ContactIdFilter { get; set; }

		 		 public string CampaignNameFilter { get; set; }
					public  Guid? CampaignIdFilter { get; set; }

		 		 public string UserSurnameFilter { get; set; }
					public  long? AddedByUserIdFilter { get; set; }

		 
}
