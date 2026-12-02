using vectorapp.Product;
using vectorapp.Authorization.Users;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.crm;

[Table("Opportunities")]
    [Audited]
public class Opportunity : FullAuditedEntity<Guid> , IMayHaveTenant
{
			public int? TenantId { get; set; }
			

		[Required]
		[StringLength(OpportunityConsts.MaxNameLength, MinimumLength = OpportunityConsts.MinNameLength)]
		public virtual string Name { get; set; }
		
		[StringLength(OpportunityConsts.MaxCommentsLength, MinimumLength = OpportunityConsts.MinCommentsLength)]
		public virtual string Comments { get; set; }
		
		[Required]
		public virtual DateTime TakenOnDtm { get; set; }
		
		[StringLength(OpportunityConsts.MaxStatusLength)]
		[DatabaseGenerated(DatabaseGeneratedOption.Computed)]
		public virtual string Status { get; set; }
		
		public virtual DateTime? LastContactDtm { get; set; }
		
		public virtual DateTime? FirstAppointmentDtm { get; set; }
		
		public virtual DateTime? FirstQuoteDtm { get; set; }
		
		public virtual DateTime? FirstContractDtm { get; set; }
		
		public virtual DateTime? CanceledDtm { get; set; }
		
		public virtual DateTime? FollowUpDtm { get; set; }
		
		[Required]
		public virtual bool Rehash { get; set; }
		
		[Required]
		public virtual bool Lost { get; set; }
		
		[StringLength(OpportunityConsts.MaxChannelLength, MinimumLength = OpportunityConsts.MinChannelLength)]
		public virtual string Channel { get; set; }
		
		[StringLength(OpportunityConsts.MaxInterest1Length, MinimumLength = OpportunityConsts.MinInterest1Length)]
		public virtual string Interest1 { get; set; }
		
		[StringLength(OpportunityConsts.MaxInterest2Length, MinimumLength = OpportunityConsts.MinInterest2Length)]
		public virtual string Interest2 { get; set; }
		
		[StringLength(OpportunityConsts.MaxInterest3Length, MinimumLength = OpportunityConsts.MinInterest3Length)]
		public virtual string Interest3 { get; set; }
		
		[StringLength(OpportunityConsts.MaxInterest4Length, MinimumLength = OpportunityConsts.MinInterest4Length)]
		public virtual string Interest4 { get; set; }
		
		[StringLength(OpportunityConsts.MaxInterest5Length, MinimumLength = OpportunityConsts.MinInterest5Length)]
		public virtual string Interest5 { get; set; }
		
		[Required]
		public virtual decimal Quantity1 { get; set; }
		
		[Required]
		public virtual decimal Quantity2 { get; set; }
		
		[Required]
		public virtual decimal Quantity3 { get; set; }
		
		[Required]
		public virtual decimal Quantity4 { get; set; }
		
		[Required]
		public virtual decimal Quantity5 { get; set; }
		
		[StringLength(OpportunityConsts.MaxUtmCampaignLength, MinimumLength = OpportunityConsts.MinUtmCampaignLength)]
		public virtual string UtmCampaign { get; set; }
		
		[StringLength(OpportunityConsts.MaxUtmSourceLength, MinimumLength = OpportunityConsts.MinUtmSourceLength)]
		public virtual string UtmSource { get; set; }
		
		[StringLength(OpportunityConsts.MaxUtmMediumLength, MinimumLength = OpportunityConsts.MinUtmMediumLength)]
		public virtual string UtmMedium { get; set; }
		
		[StringLength(OpportunityConsts.MaxExternalIdLength, MinimumLength = OpportunityConsts.MinExternalIdLength)]
		public virtual string ExternalId { get; set; }
		
		[StringLength(OpportunityConsts.MaxLostReasonLength, MinimumLength = OpportunityConsts.MinLostReasonLength)]
		public virtual string LostReason { get; set; }
		

								public virtual long? ProductCategory1Id { get; set; }
								
								[ForeignKey("ProductCategory1Id")]
								public ProductCategory ProductCategory1Fk { get; set; }
							
								public virtual long? ProductCategory2Id { get; set; }
								
								[ForeignKey("ProductCategory2Id")]
								public ProductCategory ProductCategory2Fk { get; set; }
							
								public virtual long? ProductCategory3Id { get; set; }
								
								[ForeignKey("ProductCategory3Id")]
								public ProductCategory ProductCategory3Fk { get; set; }
							
								public virtual long? ProductCategory4Id { get; set; }
								
								[ForeignKey("ProductCategory4Id")]
								public ProductCategory ProductCategory4Fk { get; set; }
							
								public virtual long? ProductCategory5Id { get; set; }
								
								[ForeignKey("ProductCategory5Id")]
								public ProductCategory ProductCategory5Fk { get; set; }
							
								public virtual long? TakerId { get; set; }
								
								[ForeignKey("TakerId")]
								public User TakerFk { get; set; }
							
								public virtual Guid? OpportunitySourceId { get; set; }
								
								[ForeignKey("OpportunitySourceId")]
								public OpportunitySource OpportunitySourceFk { get; set; }
							
								public virtual long? OwnerId { get; set; }
								
								[ForeignKey("OwnerId")]
								public User OwnerFk { get; set; }

								public virtual Guid ContactId { get; set; }

								[ForeignKey("ContactId")]
								public virtual Contact ContactFk { get; set; }
}
