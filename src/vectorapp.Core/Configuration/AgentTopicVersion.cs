using vectorapp.Configuration;
using vectorapp.Authorization.Users;
using vectorapp.Authorization.Users;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.Configuration;

[Table("AgentTopicVersions")]
[Audited]
public class AgentTopicVersion : CreationAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    public virtual int Version { get; set; }

    public virtual string FlowDefinition { get; set; }

    public virtual TopicVersionStatusEnum TopicVersionStatus { get; set; }

    public virtual DateTime PublishedDtm { get; set; }

    public virtual Guid? AgentTopicId { get; set; }

    [ForeignKey("AgentTopicId")]
    public AgentTopic AgentTopicFk { get; set; }

    public virtual Guid? DatasetId { get; set; }

    [ForeignKey("DatasetId")]
    public Dataset DatasetFk { get; set; }

    public virtual long? PublishedUserId { get; set; }

    [ForeignKey("PublishedUserId")]
    public User PublishedUserFk { get; set; }

}