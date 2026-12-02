using vectorapp.crm;



using System;
using Abp.Application.Services.Dto;

namespace vectorapp.crm.Dtos;

public class AppointmentDto : EntityDto<Guid>
{
		public string Comments { get; set; }

		public Type Type { get; set; }

		public string SubType { get; set; }

		public string Result { get; set; }

		public DateTime SetDtm { get; set; }

		public DateTime? FirstContractDtm { get; set; }

		public DateTime? FirstQuoteDtm { get; set; }

		public DateTime? LostDtm { get; set; }

		public DateTime? CancelDtm { get; set; }

		public string CancelReason { get; set; }

		public DateTime? ResultDtm { get; set; }

		public DateTime? ConfirmedDtm { get; set; }

		public string ExternalId { get; set; }

		public string Address1 { get; set; }

		public string Address2 { get; set; }

		public string City { get; set; }

		public decimal? Latitude { get; set; }

		public decimal? Longitude { get; set; }

		public string State { get; set; }

		public string PostalCode { get; set; }

		public string DataSourceSystem { get; set; }

		public string CustomerSortName { get; set; }

		public string CustomerFullName { get; set; }

		public string County { get; set; }

		public string Country { get; set; }

		public int YearHomeBuilt { get; set; }

		public string Name { get; set; }

		public DateTime ApppointmentDate { get; set; }

		public string AppointmentTime { get; set; }

		public int? Duration { get; set; }

		public DateTime ComputedStartDtm { get; set; }

		public DateTime ComputedEndDtm { get; set; }

		public string ConfirmationComments { get; set; }

		public string ConfirmedWith { get; set; }

		public int? Commission1 { get; set; }

		public int Commission2 { get; set; }

		public bool EmailCustomer { get; set; }

		public bool EmailUser1 { get; set; }

		public bool EmailUser2 { get; set; }

		public bool TextCustomer { get; set; }

		public DateTime? EmailCustomerSentDtm { get; set; }

		public DateTime? EmailSentUser1Dtm { get; set; }

		public DateTime? EmailSentUser2Dtm { get; set; }

		public DateTime? TextSentCustomerDtm { get; set; }

		public bool Flagged { get; set; }

		public string FlaggedReason { get; set; }

		public DateTime? FlaggedDueDtm { get; set; }

		public ResultType ResultType { get; set; }

		public string ResultSubType { get; set; }


		 public long? SetterId { get; set; }

		 		 public long? AssingedToUser1Id { get; set; }

		 		 public long? AssingedToUser2Id { get; set; }

		 		 public Guid ContactId { get; set; }

		 		 public Guid? OpportunityId { get; set; }

		 
}
