using vectorapp.Configuration;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.crm;

[Table("TextMessageOutbox")]
public class TextMessageOutbox : FullAuditedEntity<Guid> , IMayHaveTenant
{
		public int? TenantId { get; set; }
			

		[Required]
		public virtual Guid ConversationId { get; set; }
		
		[StringLength(TextMessageOutboxConsts.MaxConversionIdLength, MinimumLength = TextMessageOutboxConsts.MinConversionIdLength)]
		public virtual string ConversionId { get; set; }
				
		public virtual Guid TextMessageTemplateId { get; set; }
		
		[Required]
		public virtual OutboxPriority OutboxPriority { get; set; }
		
		[Required]
		public virtual OutboxStatus OutboxStatus { get; set; }
		
		public virtual string Message { get; set; }
		
		public virtual string ErrorMessage { get; set; }
		
		public virtual DateTime? SentDtm { get; set; }
		
		public virtual DateTime? ScheduleDeliveryDtm { get; set; }
		
		public virtual int MediaCount { get; set; }
		
		[StringLength(TextMessageOutboxConsts.MaxMedia1Length, MinimumLength = TextMessageOutboxConsts.MinMedia1Length)]
		public virtual string Media1 { get; set; }

    [StringLength(TextMessageOutboxConsts.MaxMedia1Length, MinimumLength = TextMessageOutboxConsts.MinMedia1Length)]
    public virtual string Media2 { get; set; }
    [StringLength(TextMessageOutboxConsts.MaxMedia1Length, MinimumLength = TextMessageOutboxConsts.MinMedia1Length)]
    public virtual string Media3 { get; set; }
    [StringLength(TextMessageOutboxConsts.MaxMedia1Length, MinimumLength = TextMessageOutboxConsts.MinMedia1Length)]
    public virtual string Media4 { get; set; }
    [StringLength(TextMessageOutboxConsts.MaxMedia1Length, MinimumLength = TextMessageOutboxConsts.MinMedia1Length)]
    public virtual string Media5 { get; set; }
    [StringLength(TextMessageOutboxConsts.MaxMedia1Length, MinimumLength = TextMessageOutboxConsts.MinMedia1Length)]
    public virtual string Media6 { get; set; }
    [StringLength(TextMessageOutboxConsts.MaxMedia1Length, MinimumLength = TextMessageOutboxConsts.MinMedia1Length)]
    public virtual string Media7 { get; set; }
    [StringLength(TextMessageOutboxConsts.MaxMedia1Length, MinimumLength = TextMessageOutboxConsts.MinMedia1Length)]
    public virtual string Media8 { get; set; }
    [StringLength(TextMessageOutboxConsts.MaxMedia1Length, MinimumLength = TextMessageOutboxConsts.MinMedia1Length)]
    public virtual string Media9 { get; set; }
    [StringLength(TextMessageOutboxConsts.MaxMedia1Length, MinimumLength = TextMessageOutboxConsts.MinMedia1Length)]
    public virtual string Media10 { get; set; }

    public virtual DateTime? NextRetryDtm { get; set; }
		
		public virtual int Attempts { get; set; }
		
		public virtual RelatedType RelatedType { get; set; }
		
		public virtual Guid ThreadId { get; set; }
		
		public virtual Guid RelatedId { get; set; }
		

										public virtual Guid ConnectionId { get; set; }

															[ForeignKey("ConnectionId")]
															public Connection ConnectionFk { get; set; }

										[StringLength(TextMessageOutboxConsts.MaxToNumberLength, MinimumLength = TextMessageOutboxConsts.MinToNumberLength)]
										public virtual string ToNumber { get; set; }

										public virtual Guid? ContactInformationId { get; set; }

										[ForeignKey("ContactInformationId")]
										public ContactInformation ContactInformationFk { get; set; }

								}
