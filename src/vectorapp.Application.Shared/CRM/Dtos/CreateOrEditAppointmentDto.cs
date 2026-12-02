using vectorapp.crm;



using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;

namespace vectorapp.crm.Dtos;

public class CreateOrEditAppointmentDto : EntityDto<Guid?>
{

		[StringLength(AppointmentConsts.MaxCommentsLength, MinimumLength = AppointmentConsts.MinCommentsLength)]
		public string Comments { get; set; }
		
		
		[Required]
		public Type Type { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxSubTypeLength, MinimumLength = AppointmentConsts.MinSubTypeLength)]
		public string SubType { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxResultLength, MinimumLength = AppointmentConsts.MinResultLength)]
		public string Result { get; set; }
		
		
		[Required]
		public DateTime SetDtm { get; set; }
		
		
		public DateTime? FirstContractDtm { get; set; }
		
		
		public DateTime? FirstQuoteDtm { get; set; }
		
		
		public DateTime? LostDtm { get; set; }
		
		
		public DateTime? CancelDtm { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxCancelReasonLength, MinimumLength = AppointmentConsts.MinCancelReasonLength)]
		public string CancelReason { get; set; }
		
		
		public DateTime? ResultDtm { get; set; }
		
		
		public DateTime? ConfirmedDtm { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxExternalIdLength, MinimumLength = AppointmentConsts.MinExternalIdLength)]
		public string ExternalId { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxAddress1Length, MinimumLength = AppointmentConsts.MinAddress1Length)]
		public string Address1 { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxAddress2Length, MinimumLength = AppointmentConsts.MinAddress2Length)]
		public string Address2 { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxCityLength, MinimumLength = AppointmentConsts.MinCityLength)]
		public string City { get; set; }

		public decimal? Latitude { get; set; }

		public decimal? Longitude { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxStateLength, MinimumLength = AppointmentConsts.MinStateLength)]
		public string State { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxPostalCodeLength, MinimumLength = AppointmentConsts.MinPostalCodeLength)]
		public string PostalCode { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxDataSourceSystemLength, MinimumLength = AppointmentConsts.MinDataSourceSystemLength)]
		public string DataSourceSystem { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxCustomerSortNameLength, MinimumLength = AppointmentConsts.MinCustomerSortNameLength)]
		public string CustomerSortName { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxCustomerFullNameLength, MinimumLength = AppointmentConsts.MinCustomerFullNameLength)]
		public string CustomerFullName { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxCountyLength, MinimumLength = AppointmentConsts.MinCountyLength)]
		public string County { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxCountryLength, MinimumLength = AppointmentConsts.MinCountryLength)]
		public string Country { get; set; }
		
		
		public int YearHomeBuilt { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxNameLength, MinimumLength = AppointmentConsts.MinNameLength)]
		public string Name { get; set; }
		
		
		[Required]
		public DateTime ApppointmentDate { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxAppointmentTimeLength, MinimumLength = AppointmentConsts.MinAppointmentTimeLength)]
		public string AppointmentTime { get; set; }
		
		
		public int? Duration { get; set; }
		
		
		public DateTime ComputedStartDtm { get; set; }
		
		
		public DateTime ComputedEndDtm { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxConfirmationCommentsLength, MinimumLength = AppointmentConsts.MinConfirmationCommentsLength)]
		public string ConfirmationComments { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxConfirmedWithLength, MinimumLength = AppointmentConsts.MinConfirmedWithLength)]
		public string ConfirmedWith { get; set; }
		
		
		[Required]
		[Range(AppointmentConsts.MinCommission1Value, AppointmentConsts.MaxCommission1Value)]
		public int? Commission1 { get; set; }
		
		
		[Range(AppointmentConsts.MinCommission2Value, AppointmentConsts.MaxCommission2Value)]
		public int Commission2 { get; set; }
		
		
		[Required]
		public bool EmailCustomer { get; set; }
		
		
		[Required]
		public bool EmailUser1 { get; set; }
		
		
		[Required]
		public bool EmailUser2 { get; set; }
		
		
		[Required]
		public bool TextCustomer { get; set; }
		
		
		public DateTime? EmailCustomerSentDtm { get; set; }
		
		
		public DateTime? EmailSentUser1Dtm { get; set; }
		
		
		public DateTime? EmailSentUser2Dtm { get; set; }
		
		
		public DateTime? TextSentCustomerDtm { get; set; }
		
		
		[Required]
		public bool Flagged { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxFlaggedReasonLength, MinimumLength = AppointmentConsts.MinFlaggedReasonLength)]
		public string FlaggedReason { get; set; }
		
		
		public DateTime? FlaggedDueDtm { get; set; }
		
		
		[Required]
		public ResultType ResultType { get; set; }
		
		
		[StringLength(AppointmentConsts.MaxResultSubTypeLength, MinimumLength = AppointmentConsts.MinResultSubTypeLength)]
		public string ResultSubType { get; set; }
		
		
		 public long? SetterId { get; set; }
		 
		 		 public long? AssingedToUser1Id { get; set; }
		 
		 		 public long? AssingedToUser2Id { get; set; }
		 
		 		 public Guid ContactId { get; set; }
		 
		 		 public Guid? OpportunityId { get; set; }
		 
		 
}
