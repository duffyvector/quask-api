using Abp.Application.Services.Dto;
using System;
using System.Collections.Generic;
using vectorapp.DataExporting;


namespace vectorapp.crm.Dtos;

public class GetAllAppointmentsForExcelInput: IExcelColumnSelectionInput
{
    public string Filter { get; set; }
    public List<string> SelectedColumns { get; set; }
		public string CommentsFilter { get; set; }

		public int? TypeFilter { get; set; }

		public string SubTypeFilter { get; set; }

		public string ResultFilter { get; set; }

		public DateTime? MaxSetDtmFilter { get; set; }
		public DateTime? MinSetDtmFilter { get; set; }

		public DateTime? MaxFirstContractDtmFilter { get; set; }
		public DateTime? MinFirstContractDtmFilter { get; set; }

		public DateTime? MaxFirstQuoteDtmFilter { get; set; }
		public DateTime? MinFirstQuoteDtmFilter { get; set; }

		public DateTime? MaxLostDtmFilter { get; set; }
		public DateTime? MinLostDtmFilter { get; set; }

		public DateTime? MaxCancelDtmFilter { get; set; }
		public DateTime? MinCancelDtmFilter { get; set; }

		public string CancelReasonFilter { get; set; }

		public DateTime? MaxResultDtmFilter { get; set; }
		public DateTime? MinResultDtmFilter { get; set; }

		public DateTime? MaxConfirmedDtmFilter { get; set; }
		public DateTime? MinConfirmedDtmFilter { get; set; }

		public string ExternalIdFilter { get; set; }

		public string Address1Filter { get; set; }

		public string Address2Filter { get; set; }

		public string CityFilter { get; set; }

		public string StateFilter { get; set; }

		public string PostalCodeFilter { get; set; }

		public string DataSourceSystemFilter { get; set; }

		public string CustomerSortNameFilter { get; set; }

		public string CustomerFullNameFilter { get; set; }

		public string CountyFilter { get; set; }

		public string CountryFilter { get; set; }

		public int? MaxYearHomeBuiltFilter { get; set; }
		public int? MinYearHomeBuiltFilter { get; set; }

		public string NameFilter { get; set; }

		public DateTime? MaxApppointmentDateFilter { get; set; }
		public DateTime? MinApppointmentDateFilter { get; set; }

		public string AppointmentTimeFilter { get; set; }

		public int? MaxDurationFilter { get; set; }
		public int? MinDurationFilter { get; set; }

		public DateTime? MaxComputedStartDtmFilter { get; set; }
		public DateTime? MinComputedStartDtmFilter { get; set; }

		public DateTime? MaxComputedEndDtmFilter { get; set; }
		public DateTime? MinComputedEndDtmFilter { get; set; }

		public string ConfirmationCommentsFilter { get; set; }

		public string ConfirmedWithFilter { get; set; }

		public int? MaxCommission1Filter { get; set; }
		public int? MinCommission1Filter { get; set; }

		public int? MaxCommission2Filter { get; set; }
		public int? MinCommission2Filter { get; set; }

		public int? EmailCustomerFilter { get; set; }

		public int? EmailUser1Filter { get; set; }

		public int? EmailUser2Filter { get; set; }

		public int? TextCustomerFilter { get; set; }

		public DateTime? MaxEmailCustomerSentDtmFilter { get; set; }
		public DateTime? MinEmailCustomerSentDtmFilter { get; set; }

		public DateTime? MaxEmailSentUser1DtmFilter { get; set; }
		public DateTime? MinEmailSentUser1DtmFilter { get; set; }

		public DateTime? MaxEmailSentUser2DtmFilter { get; set; }
		public DateTime? MinEmailSentUser2DtmFilter { get; set; }

		public DateTime? MaxTextSentCustomerDtmFilter { get; set; }
		public DateTime? MinTextSentCustomerDtmFilter { get; set; }

		public int? FlaggedFilter { get; set; }

		public string FlaggedReasonFilter { get; set; }

		public DateTime? MaxFlaggedDueDtmFilter { get; set; }
		public DateTime? MinFlaggedDueDtmFilter { get; set; }

		public int? ResultTypeFilter { get; set; }

		public string ResultSubTypeFilter { get; set; }


		 public string UserSurnameFilter { get; set; }
					public  long? SetterIdFilter { get; set; }

		 		 public string UserSurname1Filter { get; set; }
					public  long? AssingedToUser1IdFilter { get; set; }

		 		 public string UserName2Filter { get; set; }
					public  long? AssingedToUser2IdFilter { get; set; }

		 		 public string ContactLastNameFilter { get; set; }
					public  Guid ContactIdFilter { get; set; }

		 		 public string OpportunityNameFilter { get; set; }
					public  Guid? OpportunityIdFilter { get; set; }

		 
}
