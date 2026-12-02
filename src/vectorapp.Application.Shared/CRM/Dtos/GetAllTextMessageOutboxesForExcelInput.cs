using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;


namespace vectorapp.crm.Dtos;

public class GetAllTextMessageOutboxesForExcelInput: IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
		public string ConversionIdFilter { get; set; }

		public int? OutboxPriorityFilter { get; set; }

		public Guid? TextMessageTemplateIdFilter { get; set; }

		public int? OutboxStatusFilter { get; set; }

		public string MessageFilter { get; set; }

		public string ErrorMessageFilter { get; set; }

		public DateTime? MaxSentDtmFilter { get; set; }
		public DateTime? MinSentDtmFilter { get; set; }

		public DateTime? MaxScheduleDeliveryDtmFilter { get; set; }
		public DateTime? MinScheduleDeliveryDtmFilter { get; set; }

		public int? MaxMediaCountFilter { get; set; }
		public int? MinMediaCountFilter { get; set; }

		public int? MaxAttemptsFilter { get; set; }
		public int? MinAttemptsFilter { get; set; }

		public int? RelatedTypeFilter { get; set; }

		public Guid? ThreadIdFilter { get; set; }

		public Guid? RelatedIdFilter { get; set; }


		 public string ConnectionNameFilter { get; set; }
					public  Guid ConnectionIdFilter { get; set; }

		 
}
