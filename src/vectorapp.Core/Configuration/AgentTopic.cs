using vectorapp.Configuration;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using Abp.Auditing;

namespace vectorapp.Configuration;

[Table("AgentTopics")]
[Audited]
public class AgentTopic : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [StringLength(AgentTopicConsts.MaxTopicNameLength, MinimumLength = AgentTopicConsts.MinTopicNameLength)]
    public virtual string TopicName { get; set; }

    public virtual string IntentDescription { get; set; }

    public virtual AgentHandlerTypeEnum AgentHandlerType { get; set; }

    public virtual int Priority { get; set; }

    public virtual bool IsEnabled { get; set; }

    public virtual string RagScoptTags { get; set; }

    public virtual Guid? DatasetId { get; set; }

    [ForeignKey("DatasetId")]
    public Dataset DatasetFk { get; set; }

}