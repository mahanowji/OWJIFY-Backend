using System;
using System.Collections.Generic;

namespace OWJIFY.Application.DTOs.Conversations;

public class ConversationDto
{
    public Guid Id { get; set; }
    public string? Title { get; set; }
    public Guid? ServiceRequestId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<ConversationParticipantDto> Participants { get; set; } = new List<ConversationParticipantDto>();
    public MessageDto? LastMessage { get; set; }
    public int UnreadCount { get; set; }
}

public class ConversationParticipantDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public DateTime JoinedAt { get; set; }
    public DateTime? LastReadAt { get; set; }
}

public class MessageDto
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public Guid SenderId { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string? SenderAvatarUrl { get; set; }
    public string Content { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<MessageAttachmentDto> Attachments { get; set; } = new List<MessageAttachmentDto>();
}

public class MessageAttachmentDto
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string ContentType { get; set; } = string.Empty;
}

public class SendMessageRequest
{
    public Guid ConversationId { get; set; }
    public string Content { get; set; } = string.Empty;
    public List<MessageAttachmentDto>? Attachments { get; set; }
}

public class CreateConversationRequest
{
    public Guid RecipientUserId { get; set; }
    public Guid? ProfessionalProfileId { get; set; }
    public Guid? AdvertisementId { get; set; }
    public Guid? ServiceRequestId { get; set; }
    public string? InitialMessage { get; set; }
}
