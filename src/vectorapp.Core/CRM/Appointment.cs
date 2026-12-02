using vectorapp.crm;
using vectorapp.Authorization.Users;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.crm;

[Table("Appointments")]
    [Audited]
public class Appointment : FullAuditedEntity<Guid> , IMayHaveTenant
{
			public int? TenantId { get; set; }
			

		[StringLength(AppointmentConsts.MaxCommentsLength, MinimumLength = AppointmentConsts.MinCommentsLength)]
		public virtual string Comments { get; set; }
		
		[Required]
		public virtual Type Type { get; set; }
		
		[StringLength(AppointmentConsts.MaxSubTypeLength, MinimumLength = AppointmentConsts.MinSubTypeLength)]
		public virtual string SubType { get; set; }
		
		[StringLength(AppointmentConsts.MaxResultLength, MinimumLength = AppointmentConsts.MinResultLength)]
		public virtual string Result { get; set; }
		
		[Required]
		public virtual DateTime SetDtm { get; set; }
		
		public virtual DateTime? FirstContractDtm { get; set; }
		
		public virtual DateTime? FirstQuoteDtm { get; set; }
		
		public virtual DateTime? LostDtm { get; set; }
		
		public virtual DateTime? CancelDtm { get; set; }
		
		[StringLength(AppointmentConsts.MaxCancelReasonLength, MinimumLength = AppointmentConsts.MinCancelReasonLength)]
		public virtual string CancelReason { get; set; }
		
		public virtual DateTime? ResultDtm { get; set; }
		
		public virtual DateTime? ConfirmedDtm { get; set; }
		
		[StringLength(AppointmentConsts.MaxExternalIdLength, MinimumLength = AppointmentConsts.MinExternalIdLength)]
		public virtual string ExternalId { get; set; }
		
		[StringLength(AppointmentConsts.MaxAddress1Length, MinimumLength = AppointmentConsts.MinAddress1Length)]
		public virtual string Address1 { get; set; }
		
		[StringLength(AppointmentConsts.MaxAddress2Length, MinimumLength = AppointmentConsts.MinAddress2Length)]
		public virtual string Address2 { get; set; }
		
		[StringLength(AppointmentConsts.MaxCityLength, MinimumLength = AppointmentConsts.MinCityLength)]
		public virtual string City { get; set; }

		public virtual decimal? Latitude { get; set; }

		public virtual decimal? Longitude { get; set; }
		
		[StringLength(AppointmentConsts.MaxStateLength, MinimumLength = AppointmentConsts.MinStateLength)]
		public virtual string State { get; set; }
		
		[StringLength(AppointmentConsts.MaxPostalCodeLength, MinimumLength = AppointmentConsts.MinPostalCodeLength)]
		public virtual string PostalCode { get; set; }
		
		[StringLength(AppointmentConsts.MaxDataSourceSystemLength, MinimumLength = AppointmentConsts.MinDataSourceSystemLength)]
		public virtual string DataSourceSystem { get; set; }
		
		[StringLength(AppointmentConsts.MaxCustomerSortNameLength, MinimumLength = AppointmentConsts.MinCustomerSortNameLength)]
		public virtual string CustomerSortName { get; set; }
		
		[StringLength(AppointmentConsts.MaxCustomerFullNameLength, MinimumLength = AppointmentConsts.MinCustomerFullNameLength)]
		public virtual string CustomerFullName { get; set; }
		
		[StringLength(AppointmentConsts.MaxCountyLength, MinimumLength = AppointmentConsts.MinCountyLength)]
		public virtual string County { get; set; }
		
		[StringLength(AppointmentConsts.MaxCountryLength, MinimumLength = AppointmentConsts.MinCountryLength)]
		public virtual string Country { get; set; }
		
		public virtual int YearHomeBuilt { get; set; }
		
		[StringLength(AppointmentConsts.MaxNameLength, MinimumLength = AppointmentConsts.MinNameLength)]
		public virtual string Name { get; set; }
		
		[Required]
		public virtual DateTime ApppointmentDate { get; set; }
		
		[StringLength(AppointmentConsts.MaxAppointmentTimeLength, MinimumLength = AppointmentConsts.MinAppointmentTimeLength)]
		public virtual string AppointmentTime { get; set; }
		
		public virtual int? Duration { get; set; }
		
		public virtual DateTime ComputedStartDtm { get; set; }
		
		public virtual DateTime ComputedEndDtm { get; set; }
		
		[StringLength(AppointmentConsts.MaxConfirmationCommentsLength, MinimumLength = AppointmentConsts.MinConfirmationCommentsLength)]
		public virtual string ConfirmationComments { get; set; }
		
		[StringLength(AppointmentConsts.MaxConfirmedWithLength, MinimumLength = AppointmentConsts.MinConfirmedWithLength)]
		public virtual string ConfirmedWith { get; set; }
		
		[Required]
		[Range(AppointmentConsts.MinCommission1Value, AppointmentConsts.MaxCommission1Value)]
		public virtual int? Commission1 { get; set; }
		
		[Range(AppointmentConsts.MinCommission2Value, AppointmentConsts.MaxCommission2Value)]
		public virtual int Commission2 { get; set; }
		
		[Required]
		public virtual bool EmailCustomer { get; set; }
		
		[Required]
		public virtual bool EmailUser1 { get; set; }
		
		[Required]
		public virtual bool EmailUser2 { get; set; }
		
		[Required]
		public virtual bool TextCustomer { get; set; }
		
		public virtual DateTime? EmailCustomerSentDtm { get; set; }
		
		public virtual DateTime? EmailSentUser1Dtm { get; set; }
		
		public virtual DateTime? EmailSentUser2Dtm { get; set; }
		
		public virtual DateTime? TextSentCustomerDtm { get; set; }
		
		[Required]
		public virtual bool Flagged { get; set; }
		
		[StringLength(AppointmentConsts.MaxFlaggedReasonLength, MinimumLength = AppointmentConsts.MinFlaggedReasonLength)]
		public virtual string FlaggedReason { get; set; }
		
		public virtual DateTime? FlaggedDueDtm { get; set; }
		
		[Required]
		public virtual ResultType ResultType { get; set; }
		
		[StringLength(AppointmentConsts.MaxResultSubTypeLength, MinimumLength = AppointmentConsts.MinResultSubTypeLength)]
		public virtual string ResultSubType { get; set; }
		

								public virtual long? SetterId { get; set; }
								
								[ForeignKey("SetterId")]
								public User SetterFk { get; set; }
							
								public virtual long? AssingedToUser1Id { get; set; }
								
								[ForeignKey("AssingedToUser1Id")]
								public User AssingedToUser1Fk { get; set; }
							
								public virtual long? AssingedToUser2Id { get; set; }
								
								[ForeignKey("AssingedToUser2Id")]
								public User AssingedToUser2Fk { get; set; }
							
								public virtual Guid ContactId { get; set; }
								
								[ForeignKey("ContactId")]
								public Contact ContactFk { get; set; }
							
								public virtual Guid? OpportunityId { get; set; }
								
								[ForeignKey("OpportunityId")]
								public Opportunity OpportunityFk { get; set; }
							
}
