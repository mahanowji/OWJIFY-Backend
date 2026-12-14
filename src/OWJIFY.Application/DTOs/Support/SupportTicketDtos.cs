using System;
using System.Collections.Generic;
using OWJIFY.Application.Common;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Application.DTOs.Support;

public class SupportTicketDto
{
    public Guid Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public TicketPriority Priority { get; set; }
    public TicketStatus Status { get; set; }
    public Guid? AssignedOperatorId { get; set; }
    public string? AssignedOperatorName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<SupportTicketMessageDto> Messages { get; set; } = new List<SupportTicketMessageDto>();
}

public class SupportTicketMessageDto
{
    public Guid Id { get; set; }
    public Guid TicketId { get; set; }
    public Guid SenderId { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsStaffReply { get; set; }
    public string? AttachmentUrl { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateSupportTicketRequest
{
    public string Subject { get; set; } = string.Empty;
    public string InitialMessage { get; set; } = string.Empty;
    public TicketPriority Priority { get; set; } = TicketPriority.Normal;
    public string? AttachmentUrl { get; set; }
}

public class AddTicketMessageRequest
{
    public string Content { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
}

public class UpdateTicketStatusRequest
{
    public TicketStatus Status { get; set; }
}

public class AssignTicketRequest
{
    public Guid OperatorId { get; set; }
}

public class TicketFilterParams : PaginationParams
{
    public TicketStatus? Status { get; set; }
    public TicketPriority? Priority { get; set; }
    public Guid? AssignedOperatorId { get; set; }
}
