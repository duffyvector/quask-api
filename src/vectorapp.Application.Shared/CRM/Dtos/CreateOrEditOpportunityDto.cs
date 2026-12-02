


using Abp.Application.Services.Dto;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace vectorapp.crm.Dtos;

public class CreateOrEditOpportunityDto : EntityDto<Guid?>
{

		[Required]
		[StringLength(OpportunityConsts.MaxNameLength, MinimumLength = OpportunityConsts.MinNameLength)]
		public string Name { get; set; }
		
		
		[StringLength(OpportunityConsts.MaxCommentsLength, MinimumLength = OpportunityConsts.MinCommentsLength)]
		public string Comments { get; set; }
		
		
		[Required]
		public DateTime TakenOnDtm { get; set; }
		
		
		[StringLength(OpportunityConsts.MaxStatusLength)]
		public string Status { get; set; }
		
		
		public DateTime? LastContactDtm { get; set; }
		
		
		public DateTime? FirstAppointmentDtm { get; set; }
		
		
		public DateTime? FirstQuoteDtm { get; set; }
		
		
		public DateTime? FirstContractDtm { get; set; }
		
		
		public DateTime? CanceledDtm { get; set; }
		
		
		public DateTime? FollowUpDtm { get; set; }
		
		
		[Required]
		public bool Rehash { get; set; }
		
		
		[Required]
		public bool Lost { get; set; }
		
		
		[StringLength(OpportunityConsts.MaxChannelLength, MinimumLength = OpportunityConsts.MinChannelLength)]
		public string Channel { get; set; }
		
		
		[StringLength(OpportunityConsts.MaxInterest1Length, MinimumLength = OpportunityConsts.MinInterest1Length)]
		public string Interest1 { get; set; }
		
		
		[StringLength(OpportunityConsts.MaxInterest2Length, MinimumLength = OpportunityConsts.MinInterest2Length)]
		public string Interest2 { get; set; }
		
		
		[StringLength(OpportunityConsts.MaxInterest3Length, MinimumLength = OpportunityConsts.MinInterest3Length)]
		public string Interest3 { get; set; }
		
		
		[StringLength(OpportunityConsts.MaxInterest4Length, MinimumLength = OpportunityConsts.MinInterest4Length)]
		public string Interest4 { get; set; }
		
		
		[StringLength(OpportunityConsts.MaxInterest5Length, MinimumLength = OpportunityConsts.MinInterest5Length)]
		public string Interest5 { get; set; }
		
		
		[Required]
		public decimal Quantity1 { get; set; }
		
		
		[Required]
		public decimal Quantity2 { get; set; }
		
		
		[Required]
		public decimal Quantity3 { get; set; }
		
		
		[Required]
		public decimal Quantity4 { get; set; }
		
		
		[Required]
		public decimal Quantity5 { get; set; }
		
		
		[StringLength(OpportunityConsts.MaxUtmCampaignLength, MinimumLength = OpportunityConsts.MinUtmCampaignLength)]
		public string UtmCampaign { get; set; }
		
		
		[StringLength(OpportunityConsts.MaxUtmSourceLength, MinimumLength = OpportunityConsts.MinUtmSourceLength)]
		public string UtmSource { get; set; }
		
		
		[StringLength(OpportunityConsts.MaxUtmMediumLength, MinimumLength = OpportunityConsts.MinUtmMediumLength)]
		public string UtmMedium { get; set; }
		
		
		[StringLength(OpportunityConsts.MaxExternalIdLength, MinimumLength = OpportunityConsts.MinExternalIdLength)]
		public string ExternalId { get; set; }
		
		
		[StringLength(OpportunityConsts.MaxLostReasonLength, MinimumLength = OpportunityConsts.MinLostReasonLength)]
		public string LostReason { get; set; }
		
		
		 public long? ProductCategory1Id { get; set; }
		 
		 		 public long? ProductCategory2Id { get; set; }
		 
		 		 public long? ProductCategory3Id { get; set; }
		 
		 		 public long? ProductCategory4Id { get; set; }
		 
		 		 public long? ProductCategory5Id { get; set; }
		 
		 		 public long? TakerId { get; set; }
		 
		 		 public Guid? OpportunitySourceId { get; set; }
		 
		 		 public long? OwnerId { get; set; }

			    public Guid? ContactId { get; set; }


}
