using vectorapp.Configuration;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;

namespace vectorapp.Configuration;

[Table("ImportErrors")]
public class ImportError : CreationAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    public virtual long RowNumber { get; set; }

    public virtual string ErrorMessage { get; set; }

    public virtual string RowData { get; set; }

    public virtual Guid? ImportJobId { get; set; }

    [ForeignKey("ImportJobId")]
    public ImportJob ImportJobFk { get; set; }

}