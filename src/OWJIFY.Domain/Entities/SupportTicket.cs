using System;
using System.Collections.Generic;
using OWJIFY.Domain.Common;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Domain.Entities;

public class SupportTicket : BaseEntity
{
    public string TicketNumber { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public TicketPriority Priority { get; set; } = TicketPriority.Normal;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public Guid? AssignedOperatorId { get; set; }

    public virtual ApplicationUser? User { get; set; }
    public virtual ApplicationUser? AssignedOperator { get; set; }
    public virtual ICollection<SupportTicketMessage> Messages { get; set; } = new List<SupportTicketMessage>();
}

public class SupportTicketMessage : BaseEntity
{
    public Guid TicketId { get; set; }
    public Guid SenderId { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsStaffReply { get; set; } = false;
    public string? AttachmentUrl { get; set; }

    public virtual SupportTicket? Ticket { get; set; }
    public virtual ApplicationUser? Sender { get; set; }
}
