using System;
using System.Collections.Generic;
using OWJIFY.Domain.Common;

namespace OWJIFY.Domain.Entities;

public class Conversation : BaseEntity
{
    public string? Title { get; set; }
    public Guid? ServiceRequestId { get; set; }

    public virtual ServiceRequest? ServiceRequest { get; set; }
    public virtual ICollection<ConversationParticipant> Participants { get; set; } = new List<ConversationParticipant>();
    public virtual ICollection<Message> Messages { get; set; } = new List<Message>();
}

public class ConversationParticipant : BaseEntity
{
    public Guid ConversationId { get; set; }
    public Guid UserId { get; set; }
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastReadAt { get; set; }

    public virtual Conversation? Conversation { get; set; }
    public virtual ApplicationUser? User { get; set; }
}

public class Message : BaseEntity
{
    public Guid ConversationId { get; set; }
    public Guid SenderId { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsRead { get; set; } = false;

    public virtual Conversation? Conversation { get; set; }
    public virtual ApplicationUser? Sender { get; set; }
    public virtual ICollection<MessageAttachment> Attachments { get; set; } = new List<MessageAttachment>();
}

public class MessageAttachment : BaseEntity
{
    public Guid MessageId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string ContentType { get; set; } = string.Empty;

    public virtual Message? Message { get; set; }
}
