


using Abp.Application.Services.Dto;
using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace vectorapp.crm.Dtos;

public class OpportunityDto : EntityDto<Guid>
{
		public string Name { get; set; }

		public string Comments { get; set; }

		public DateTime TakenOnDtm { get; set; }

		public string Status { get; set; }

		public DateTime? LastContactDtm { get; set; }

		public DateTime? FirstAppointmentDtm { get; set; }

		public DateTime? FirstQuoteDtm { get; set; }

		public DateTime? FirstContractDtm { get; set; }

		public DateTime? CanceledDtm { get; set; }

		public DateTime? FollowUpDtm { get; set; }

		public bool Rehash { get; set; }

		public bool Lost { get; set; }

		public string Channel { get; set; }

		public string Interest1 { get; set; }

		public string Interest2 { get; set; }

		public string Interest3 { get; set; }

		public string Interest4 { get; set; }

		public string Interest5 { get; set; }

		public decimal Quantity1 { get; set; }

		public decimal Quantity2 { get; set; }

		public decimal Quantity3 { get; set; }

		public decimal Quantity4 { get; set; }

		public decimal Quantity5 { get; set; }

		public string UtmCampaign { get; set; }

		public string UtmSource { get; set; }

		public string UtmMedium { get; set; }

		public string ExternalId { get; set; }

		public string LostReason { get; set; }


		 public long? ProductCategory1Id { get; set; }

		 		 public long? ProductCategory2Id { get; set; }

		 		 public long? ProductCategory3Id { get; set; }

		 		 public long? ProductCategory4Id { get; set; }

		 		 public long? ProductCategory5Id { get; set; }

		 		 public long? TakerId { get; set; }

		 		 public Guid? OpportunitySourceId { get; set; }

		 		 public long? OwnerId { get; set; }

				public virtual Guid ContactId { get; set; }


}
