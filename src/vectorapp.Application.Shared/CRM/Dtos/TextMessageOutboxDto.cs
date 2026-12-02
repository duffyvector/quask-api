using Abp.Application.Services.Dto;
using System;
using System.ComponentModel.DataAnnotations;
using vectorapp.crm;

namespace vectorapp.crm.Dtos;

public class TextMessageOutboxDto : EntityDto<Guid>
{
		public string ConversionId { get; set; }

		public OutboxPriority OutboxPriority { get; set; }

		public Guid TextMessageTemplateId { get; set; }

		public OutboxStatus OutboxStatus { get; set; }

		public string Message { get; set; }

		public string ErrorMessage { get; set; }

		public DateTime? SentDtm { get; set; }

		public DateTime? ScheduleDeliveryDtm { get; set; }

		public int MediaCount { get; set; }
		public virtual string Media1 { get; set; }
		public virtual string Media2 { get; set; }
		public virtual string Media3 { get; set; }
		public virtual string Media4 { get; set; }
		public virtual string Media5 { get; set; }
		public virtual string Media6 { get; set; }
		public virtual string Media7 { get; set; }
		public virtual string Media8 { get; set; }
		public virtual string Media9 { get; set; }
		public virtual string Media10 { get; set; }

    public int Attempts { get; set; }

		public RelatedType RelatedType { get; set; }

		public Guid ThreadId { get; set; }

		public Guid RelatedId { get; set; }


		 public Guid ConnectionId { get; set; }

		public string ToNumber { get; set; }

		public Guid? ContactInformationId { get; set; }

}
