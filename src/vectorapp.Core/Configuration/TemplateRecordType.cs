using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

[Table("TemplateRecordTypes")]
public class TemplateRecordType : FullAuditedEntity<Guid> , IMayHaveTenant
{
			public int? TenantId { get; set; }
			

		[Required]
		[StringLength(TemplateRecordTypeConsts.MaxNameLength, MinimumLength = TemplateRecordTypeConsts.MinNameLength)]
		public virtual string Name { get; set; }
		
		[Required]
		public virtual string Json { get; set; }
		

}
