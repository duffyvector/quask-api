using System;
using Abp.Application.Services.Dto;
using System.ComponentModel.DataAnnotations;
using vectorapp.crm;

namespace vectorapp.crm.Dtos;

public class CreateOrEditTextMessageOutboxDto : EntityDto<Guid?>
{

		[Required]
		public Guid ConversationId { get; set; }
		
		
		[StringLength(TextMessageOutboxConsts.MaxConversionIdLength, MinimumLength = TextMessageOutboxConsts.MinConversionIdLength)]
		public string ConversionId { get; set; }
		
			
		
		public Guid TextMessageTemplateId { get; set; }
		
		
		[Required]
		public OutboxPriority OutboxPriority { get; set; }
		
		
		[Required]
		public OutboxStatus OutboxStatus { get; set; }
		
		
		public string Message { get; set; }
		
		
		public string ErrorMessage { get; set; }
		
		
		public DateTime? SentDtm { get; set; }
		
		
		public DateTime? ScheduleDeliveryDtm { get; set; }
		
		
		public int MediaCount { get; set; }
		
		
		[StringLength(TextMessageOutboxConsts.MaxMedia1Length, MinimumLength = TextMessageOutboxConsts.MinMedia1Length)]
		public string Media1 { get; set; }

    [StringLength(TextMessageOutboxConsts.MaxMedia1Length, MinimumLength = TextMessageOutboxConsts.MinMedia1Length)]
    public string Media2 { get; set; }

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

    public DateTime? NextRetryDtm { get; set; }
		
		
		public int Attempts { get; set; }
		
		
		public RelatedType RelatedType { get; set; }
		
		
		public Guid ThreadId { get; set; }
		
		
		public Guid RelatedId { get; set; }
		
		
		 public Guid ConnectionId { get; set; }

		[StringLength(TextMessageOutboxConsts.MaxToNumberLength, MinimumLength = TextMessageOutboxConsts.MinToNumberLength)]
		public string ToNumber { get; set; }

		public Guid? ContactInformationId { get; set; }

}
