using vectorapp.Configuration;
using vectorapp.crm;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Abp.Domain.Entities.Auditing;
using Abp.Domain.Entities;
using vectorapp.Enums;

namespace vectorapp.Chat;

[Table("ChatSessions")]
public class ChatSession : FullAuditedEntity<Guid>, IMayHaveTenant
{
    public int? TenantId { get; set; }

    [Required]
    [StringLength(ChatSessionConsts.MaxChatIntentTypeLength, MinimumLength = ChatSessionConsts.MinChatIntentTypeLength)]
    public virtual string ChatIntentType { get; set; }

    public virtual ChatConversationState ConversationState { get; set; }

    [StringLength(ChatSessionConsts.MaxPageURLLength, MinimumLength = ChatSessionConsts.MinPageURLLength)]
    public virtual string PageURL { get; set; }

    public virtual DateTime LastActivityAt { get; set; }

    public virtual DateTime EndedAt { get; set; }

    [StringLength(ChatSessionConsts.MaxUserAgentLength, MinimumLength = ChatSessionConsts.MinUserAgentLength)]
    public virtual string UserAgent { get; set; }

    [StringLength(ChatSessionConsts.MaxNameLength, MinimumLength = ChatSessionConsts.MinNameLength)]
    public virtual string Name { get; set; }

    [StringLength(ChatSessionConsts.MaxPhoneLength, MinimumLength = ChatSessionConsts.MinPhoneLength)]
    public virtual string Phone { get; set; }

    [StringLength(ChatSessionConsts.MaxEmailLength, MinimumLength = ChatSessionConsts.MinEmailLength)]
    public virtual string Email { get; set; }

    public virtual bool TCPA { get; set; }

    [StringLength(ChatSessionConsts.MaxPostalCodeLength, MinimumLength = ChatSessionConsts.MinPostalCodeLength)]
    public virtual string PostalCode { get; set; }

    [StringLength(ChatSessionConsts.MaxCountyLength, MinimumLength = ChatSessionConsts.MinCountyLength)]
    public virtual string County { get; set; }

    [StringLength(ChatSessionConsts.MaxStateLength, MinimumLength = ChatSessionConsts.MinStateLength)]
    public virtual string State { get; set; }

    // Appointment Scheduling Properties
    public virtual DateTime? PreferredAppointmentDateTime { get; set; }

    public virtual string AppointmentNotes { get; set; }

    public virtual int? StoreId { get; set; }

    public virtual string AppointmentStatus { get; set; }

    /// <summary>
    /// The ID of the currently active decision path (e.g., "appointmentSchedulingPath")
    /// This allows the system to retain context and continue following the path's logic
    /// even when intermediate steps don't match other path conditions
    /// </summary>
    public virtual string ActivePathId { get; set; }

    /// <summary>
    /// The name of the currently active decision path (e.g., "Appointment Scheduling")
    /// Used for logging and debugging purposes
    /// </summary>
    public virtual string ActivePathName { get; set; }

    /// <summary>
    /// The index of the current field being collected in field collection paths
    /// Allows resumption of field collection from where it left off
    /// </summary>
    public virtual int? CurrentFieldIndex { get; set; }

    /// <summary>
    /// Stores the collected field data as JSON (e.g., {"customerName": "John", "customerEmail": "john@example.com"})
    /// This is the primary storage for progressive field collection
    /// </summary>
    public virtual string CollectedFieldsJson { get; set; }

    public virtual Guid DatasetId { get; set; }

    [ForeignKey("DatasetId")]
    public Dataset DatasetFk { get; set; }

    public virtual Guid? ContactId { get; set; }

    [ForeignKey("ContactId")]
    public Contact ContactFk { get; set; }

    /// <summary>
    /// JSON array of images provided during this conversation.
    /// </summary>
    public virtual string ProvidedImagesJson { get; set; }

}