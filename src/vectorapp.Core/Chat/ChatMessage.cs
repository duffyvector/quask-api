using vectorapp.Chat;
using vectorapp.Configuration;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using vectorapp.Enums;

namespace vectorapp.Chat;

[Table("ChatMessages")]
public class ChatMessage : CreationAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    public virtual ChatConversationState StateAtSend { get; set; }

    public virtual string Content { get; set; }

    [Required]
    [StringLength(ChatMessageConsts.MaxMessageRoleLength, MinimumLength = ChatMessageConsts.MinMessageRoleLength)]
    public virtual string MessageRole { get; set; }

    public virtual Guid? ChatSessionId { get; set; }

    [ForeignKey("ChatSessionId")]
    public ChatSession ChatSessionFk { get; set; }

    public virtual Guid? DatasetId { get; set; }

    [ForeignKey("DatasetId")]
    public Configuration.Dataset DatasetFk { get; set; }

    /// <summary>
    /// JSON array of images provided with this turn.
    /// </summary>
    public virtual string ProvidedImagesJson { get; set; }

}