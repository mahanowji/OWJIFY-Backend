using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OWJIFY.Application.Common;
using OWJIFY.Application.Common.Exceptions;
using OWJIFY.Application.DTOs.Conversations;
using OWJIFY.Application.DTOs.Reviews;
using OWJIFY.Application.DTOs.ServiceRequests;
using OWJIFY.Application.Interfaces.Repositories;
using OWJIFY.Application.Interfaces.Services;
using OWJIFY.Domain.Entities;
using OWJIFY.Domain.Enums;
using OWJIFY.Infrastructure.Data;

namespace OWJIFY.Infrastructure.Services;

public class ServiceRequestService : IServiceRequestService
{
    private readonly IServiceRequestRepository _requestRepo;
    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly IAuditLogService _auditLogService;

    public ServiceRequestService(
        IServiceRequestRepository requestRepo,
        ApplicationDbContext context,
        INotificationService notificationService,
        IAuditLogService auditLogService)
    {
        _requestRepo = requestRepo;
        _context = context;
        _notificationService = notificationService;
        _auditLogService = auditLogService;
    }

    public async Task<ServiceRequestDto> CreateRequestAsync(Guid customerId, CreateServiceRequestRequest request, CancellationToken cancellationToken = default)
    {
        var pro = await _context.ProfessionalProfiles.Include(p => p.User).FirstOrDefaultAsync(p => p.Id == request.ProfessionalProfileId, cancellationToken);
        if (pro == null)
            throw new NotFoundException(nameof(ProfessionalProfile), request.ProfessionalProfileId);

        if (pro.UserId == customerId)
            throw new BadRequestException("You cannot hire yourself or submit a service request to your own profile.");

        var requestNumber = $"REQ-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

        var serviceRequest = new ServiceRequest
        {
            RequestNumber = requestNumber,
            CustomerId = customerId,
            ProfessionalProfileId = request.ProfessionalProfileId,
            AdvertisementId = request.AdvertisementId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Budget = request.Budget,
            PreferredDate = request.PreferredDate,
            Location = request.Location,
            Status = RequestStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _requestRepo.AddAsync(serviceRequest, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        // Create or connect conversation between customer and professional
        var conversation = await _context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.ServiceRequestId == serviceRequest.Id, cancellationToken);

        if (conversation == null)
        {
            conversation = new Conversation
            {
                Title = $"Request: {serviceRequest.Title}",
                ServiceRequestId = serviceRequest.Id,
                CreatedAt = DateTime.UtcNow
            };
            conversation.Participants.Add(new ConversationParticipant { UserId = customerId });
            conversation.Participants.Add(new ConversationParticipant { UserId = pro.UserId });
            _context.Conversations.Add(conversation);
            await _context.SaveChangesAsync(cancellationToken);
        }

        // Notify professional
        await _notificationService.CreateNotificationAsync(
            pro.UserId,
            "New Service Request",
            $"You have received a new service request: \"{serviceRequest.Title}\"",
            NotificationType.ServiceRequest,
            serviceRequest.Id.ToString(),
            nameof(ServiceRequest),
            cancellationToken);

        await _auditLogService.LogAsync(customerId, null, "CreateServiceRequest", nameof(ServiceRequest), serviceRequest.Id.ToString());

        return await GetRequestByIdAsync(customerId, serviceRequest.Id, cancellationToken);
    }

    public async Task<ServiceRequestDto> GetRequestByIdAsync(Guid userId, Guid requestId, CancellationToken cancellationToken = default)
    {
        var r = await _requestRepo.GetDetailedByIdAsync(requestId, cancellationToken);
        if (r == null)
            throw new NotFoundException(nameof(ServiceRequest), requestId);

        // Authorization check: customer, pro, or admin/operator
        var isCustomer = r.CustomerId == userId;
        var isProfessional = r.ProfessionalProfile?.UserId == userId;
        var isStaff = await _context.UserRoles.AnyAsync(ur => ur.UserId == userId && _context.Roles.Any(role => role.Id == ur.RoleId && (role.Name == UserRole.Admin.ToString() || role.Name == UserRole.Operator.ToString())), cancellationToken);

        if (!isCustomer && !isProfessional && !isStaff)
            throw new ForbiddenException("You are not authorized to view this service request.");

        return MapToDto(r);
    }

    public async Task<PagedResult<ServiceRequestDto>> GetCustomerRequestsAsync(Guid customerId, ServiceRequestFilterParams filter, CancellationToken cancellationToken = default)
    {
        var (items, total) = await _requestRepo.GetCustomerRequestsAsync(customerId, filter.Status, filter.PageNumber, filter.PageSize, cancellationToken);
        var dtos = items.Select(MapToDto).ToList();
        return new PagedResult<ServiceRequestDto>(dtos, total, filter.PageNumber, filter.PageSize);
    }

    public async Task<PagedResult<ServiceRequestDto>> GetProfessionalRequestsAsync(Guid userId, ServiceRequestFilterParams filter, CancellationToken cancellationToken = default)
    {
        var pro = await _context.ProfessionalProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (pro == null)
            throw new NotFoundException("Professional profile not found.");

        var (items, total) = await _requestRepo.GetProfessionalRequestsAsync(pro.Id, filter.Status, filter.PageNumber, filter.PageSize, cancellationToken);
        var dtos = items.Select(MapToDto).ToList();
        return new PagedResult<ServiceRequestDto>(dtos, total, filter.PageNumber, filter.PageSize);
    }

    public async Task<ServiceRequestDto> UpdateRequestStatusAsync(Guid userId, Guid requestId, UpdateServiceRequestStatusRequest request, CancellationToken cancellationToken = default)
    {
        var r = await _context.ServiceRequests
            .Include(sr => sr.Customer)
            .Include(sr => sr.ProfessionalProfile).ThenInclude(p => p!.User)
            .FirstOrDefaultAsync(sr => sr.Id == requestId, cancellationToken);

        if (r == null)
            throw new NotFoundException(nameof(ServiceRequest), requestId);

        var isCustomer = r.CustomerId == userId;
        var isProfessional = r.ProfessionalProfile?.UserId == userId;
        var isAdmin = await _context.UserRoles.AnyAsync(ur => ur.UserId == userId && _context.Roles.Any(role => role.Id == ur.RoleId && role.Name == UserRole.Admin.ToString()), cancellationToken);

        if (!isCustomer && !isProfessional && !isAdmin)
            throw new ForbiddenException("You do not have permission to update this request.");

        // Workflow state machine validation
        switch (request.NewStatus)
        {
            case RequestStatus.Accepted:
                if (!isProfessional && !isAdmin)
                    throw new ForbiddenException("Only the assigned professional or an administrator can accept this request.");
                if (r.Status != RequestStatus.Pending)
                    throw new BadRequestException($"Cannot accept request in status {r.Status}.");
                r.Status = RequestStatus.Accepted;
                await _notificationService.CreateNotificationAsync(r.CustomerId, "Request Accepted", $"Your service request \"{r.Title}\" was accepted by {r.ProfessionalProfile?.User?.FullName}.", NotificationType.ServiceRequest, r.Id.ToString(), nameof(ServiceRequest), cancellationToken);
                break;

            case RequestStatus.Rejected:
                if (!isProfessional && !isAdmin)
                    throw new ForbiddenException("Only the assigned professional or an administrator can reject this request.");
                if (r.Status != RequestStatus.Pending)
                    throw new BadRequestException($"Cannot reject request in status {r.Status}.");
                r.Status = RequestStatus.Rejected;
                r.RejectionReason = request.Reason;
                await _notificationService.CreateNotificationAsync(r.CustomerId, "Request Rejected", $"Your service request \"{r.Title}\" was declined.", NotificationType.ServiceRequest, r.Id.ToString(), nameof(ServiceRequest), cancellationToken);
                break;

            case RequestStatus.InProgress:
                if (r.Status != RequestStatus.Accepted)
                    throw new BadRequestException($"Cannot start work on a request with status {r.Status}. It must be Accepted first.");
                r.Status = RequestStatus.InProgress;
                var recipientId = isCustomer ? r.ProfessionalProfile!.UserId : r.CustomerId;
                await _notificationService.CreateNotificationAsync(recipientId, "Service In Progress", $"Work has started on service request \"{r.Title}\".", NotificationType.ServiceRequest, r.Id.ToString(), nameof(ServiceRequest), cancellationToken);
                break;

            case RequestStatus.Completed:
                if (r.Status != RequestStatus.InProgress && r.Status != RequestStatus.Accepted)
                    throw new BadRequestException($"Cannot complete request from status {r.Status}.");
                r.Status = RequestStatus.Completed;
                r.CompletedAt = DateTime.UtcNow;

                // Increment professional completed jobs count
                if (r.ProfessionalProfile != null)
                {
                    r.ProfessionalProfile.CompletedJobs++;
                }

                await _notificationService.CreateNotificationAsync(r.CustomerId, "Service Completed", $"The service \"{r.Title}\" has been marked as completed. Please take a moment to leave a review!", NotificationType.ServiceRequest, r.Id.ToString(), nameof(ServiceRequest), cancellationToken);
                break;

            case RequestStatus.Cancelled:
                if (r.Status == RequestStatus.Completed)
                    throw new BadRequestException("Completed requests cannot be cancelled.");
                r.Status = RequestStatus.Cancelled;
                r.CancellationReason = request.Reason;
                var notifyUserId = isCustomer ? r.ProfessionalProfile!.UserId : r.CustomerId;
                await _notificationService.CreateNotificationAsync(notifyUserId, "Request Cancelled", $"The service request \"{r.Title}\" has been cancelled.", NotificationType.ServiceRequest, r.Id.ToString(), nameof(ServiceRequest), cancellationToken);
                break;

            default:
                throw new BadRequestException("Invalid status transition.");
        }

        await _context.SaveChangesAsync(cancellationToken);
        await _auditLogService.LogAsync(userId, null, "UpdateRequestStatus", nameof(ServiceRequest), r.Id.ToString(), $"Changed status to {request.NewStatus}");

        return await GetRequestByIdAsync(userId, r.Id, cancellationToken);
    }

    public async Task DeleteRequestAsync(Guid userId, Guid requestId, CancellationToken cancellationToken = default)
    {
        var r = await _context.ServiceRequests
            .Include(sr => sr.Review)
            .Include(sr => sr.Conversation)
            .FirstOrDefaultAsync(sr => sr.Id == requestId, cancellationToken);

        if (r == null)
            throw new NotFoundException(nameof(ServiceRequest), requestId);

        var isCustomer = r.CustomerId == userId;
        var isAdmin = await _context.UserRoles.AnyAsync(ur => ur.UserId == userId && _context.Roles.Any(role => role.Id == ur.RoleId && role.Name == UserRole.Admin.ToString()), cancellationToken);

        if (!isCustomer && !isAdmin)
            throw new ForbiddenException("You do not have permission to delete this booking request.");

        if (r.Conversation != null)
        {
            r.Conversation.ServiceRequestId = null;
        }

        if (r.Review != null)
        {
            _context.Reviews.Remove(r.Review);
        }

        _context.ServiceRequests.Remove(r);
        await _context.SaveChangesAsync(cancellationToken);
        await _auditLogService.LogAsync(userId, null, "DeleteRequest", nameof(ServiceRequest), r.Id.ToString(), $"Deleted booking request {r.RequestNumber}");
    }

    private static ServiceRequestDto MapToDto(ServiceRequest r)
    {
        return new ServiceRequestDto
        {
            Id = r.Id,
            RequestNumber = r.RequestNumber,
            CustomerId = r.CustomerId,
            CustomerName = r.Customer?.FullName ?? string.Empty,
            CustomerEmail = r.Customer?.Email,
            CustomerPhoneNumber = r.Customer?.PhoneNumber,
            CustomerAvatarUrl = r.Customer?.AvatarUrl,
            ProfessionalProfileId = r.ProfessionalProfileId,
            ProfessionalUserId = r.ProfessionalProfile?.UserId ?? Guid.Empty,
            ProfessionalName = r.ProfessionalProfile?.User?.FullName ?? string.Empty,
            ProfessionalAvatarUrl = r.ProfessionalProfile?.User?.AvatarUrl,
            ProfessionalHeadline = r.ProfessionalProfile?.ProfessionalHeadline,
            IsProfessionalVerified = r.ProfessionalProfile?.VerificationStatus == VerificationStatus.Verified,
            AdvertisementId = r.AdvertisementId,
            AdvertisementTitle = r.Advertisement?.Title,
            Title = r.Title,
            Description = r.Description,
            Budget = r.Budget,
            PreferredDate = r.PreferredDate,
            Location = r.Location,
            Status = r.Status,
            RejectionReason = r.RejectionReason,
            CancellationReason = r.CancellationReason,
            CreatedAt = r.CreatedAt,
            CompletedAt = r.CompletedAt,
            HasReview = r.Review != null,
            ConversationId = r.Conversation?.Id
        };
    }
}

public class ConversationService : IConversationService
{
    private readonly IConversationRepository _convRepo;
    private readonly IMessageRepository _msgRepo;
    private readonly ApplicationDbContext _context;
    private readonly IChatRealtimeNotifier _chatNotifier;
    private readonly INotificationService _notificationService;

    public ConversationService(
        IConversationRepository convRepo,
        IMessageRepository msgRepo,
        ApplicationDbContext context,
        IChatRealtimeNotifier chatNotifier,
        INotificationService notificationService)
    {
        _convRepo = convRepo;
        _msgRepo = msgRepo;
        _context = context;
        _chatNotifier = chatNotifier;
        _notificationService = notificationService;
    }

    public async Task<List<ConversationDto>> GetUserConversationsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var convs = await _convRepo.GetUserConversationsAsync(userId, cancellationToken);
        var dtos = new List<ConversationDto>();

        foreach (var c in convs)
        {
            var unreadCount = await _context.Messages
                .CountAsync(m => m.ConversationId == c.Id && m.SenderId != userId && !m.IsRead, cancellationToken);

            var lastMsg = c.Messages.FirstOrDefault();
            dtos.Add(new ConversationDto
            {
                Id = c.Id,
                Title = c.Title,
                ServiceRequestId = c.ServiceRequestId,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
                UnreadCount = unreadCount,
                Participants = c.Participants.Select(p => new ConversationParticipantDto
                {
                    UserId = p.UserId,
                    FullName = p.User?.FullName ?? string.Empty,
                    AvatarUrl = p.User?.AvatarUrl,
                    JoinedAt = p.JoinedAt,
                    LastReadAt = p.LastReadAt
                }).ToList(),
                LastMessage = lastMsg != null ? new MessageDto
                {
                    Id = lastMsg.Id,
                    ConversationId = lastMsg.ConversationId,
                    SenderId = lastMsg.SenderId,
                    SenderName = lastMsg.Sender?.FullName ?? string.Empty,
                    SenderAvatarUrl = lastMsg.Sender?.AvatarUrl,
                    Content = lastMsg.Content,
                    IsRead = lastMsg.IsRead,
                    CreatedAt = lastMsg.CreatedAt
                } : null
            });
        }

        return dtos;
    }

    public async Task<ConversationDto> GetConversationByIdAsync(Guid userId, Guid conversationId, CancellationToken cancellationToken = default)
    {
        var c = await _convRepo.GetDetailedByIdAsync(conversationId, cancellationToken);
        if (c == null)
            throw new NotFoundException(nameof(Conversation), conversationId);

        if (!c.Participants.Any(p => p.UserId == userId))
            throw new ForbiddenException("You are not a participant in this conversation.");

        var unreadCount = await _context.Messages
            .CountAsync(m => m.ConversationId == c.Id && m.SenderId != userId && !m.IsRead, cancellationToken);

        var lastMsg = c.Messages.OrderByDescending(m => m.CreatedAt).FirstOrDefault();

        return new ConversationDto
        {
            Id = c.Id,
            Title = c.Title,
            ServiceRequestId = c.ServiceRequestId,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt,
            UnreadCount = unreadCount,
            Participants = c.Participants.Select(p => new ConversationParticipantDto
            {
                UserId = p.UserId,
                FullName = p.User?.FullName ?? string.Empty,
                AvatarUrl = p.User?.AvatarUrl,
                JoinedAt = p.JoinedAt,
                LastReadAt = p.LastReadAt
            }).ToList(),
            LastMessage = lastMsg != null ? new MessageDto
            {
                Id = lastMsg.Id,
                ConversationId = lastMsg.ConversationId,
                SenderId = lastMsg.SenderId,
                SenderName = lastMsg.Sender?.FullName ?? string.Empty,
                SenderAvatarUrl = lastMsg.Sender?.AvatarUrl,
                Content = lastMsg.Content,
                IsRead = lastMsg.IsRead,
                CreatedAt = lastMsg.CreatedAt
            } : null
        };
    }

    public async Task<ConversationDto> CreateOrGetConversationAsync(Guid currentUserId, CreateConversationRequest request, CancellationToken cancellationToken = default)
    {
        Guid targetUserId = request.RecipientUserId;

        // 1. Resolve from ProfessionalProfileId if provided or if RecipientUserId is empty
        if ((targetUserId == Guid.Empty || targetUserId == default) && request.ProfessionalProfileId.HasValue && request.ProfessionalProfileId.Value != Guid.Empty)
        {
            var pro = await _context.ProfessionalProfiles.FirstOrDefaultAsync(p => p.Id == request.ProfessionalProfileId.Value, cancellationToken);
            if (pro != null)
                targetUserId = pro.UserId;
        }

        // 2. Resolve from AdvertisementId if provided
        if ((targetUserId == Guid.Empty || targetUserId == default) && request.AdvertisementId.HasValue && request.AdvertisementId.Value != Guid.Empty)
        {
            var ad = await _context.Advertisements.Include(a => a.ProfessionalProfile).FirstOrDefaultAsync(a => a.Id == request.AdvertisementId.Value, cancellationToken);
            if (ad?.ProfessionalProfile != null)
                targetUserId = ad.ProfessionalProfile.UserId;
        }

        // 3. Fallback: if RecipientUserId was passed as a ProfessionalProfileId by mistake, resolve it
        if (targetUserId != Guid.Empty && !await _context.Users.AnyAsync(u => u.Id == targetUserId, cancellationToken))
        {
            var pro = await _context.ProfessionalProfiles.FirstOrDefaultAsync(p => p.Id == targetUserId, cancellationToken);
            if (pro != null)
                targetUserId = pro.UserId;
        }

        if (targetUserId == Guid.Empty)
            throw new BadRequestException("Recipient specialist could not be resolved.");

        if (currentUserId == targetUserId)
            throw new BadRequestException("You cannot start a conversation with yourself.");

        var recipient = await _context.Users.FindAsync(new object[] { targetUserId }, cancellationToken);
        if (recipient == null)
            throw new NotFoundException(nameof(ApplicationUser), targetUserId);

        var serviceReqId = (request.ServiceRequestId.HasValue && request.ServiceRequestId.Value != Guid.Empty)
            ? request.ServiceRequestId.Value
            : (Guid?)null;

        var existingConv = await _context.Conversations
            .Include(c => c.Participants).ThenInclude(p => p.User)
            .FirstOrDefaultAsync(c =>
                c.Participants.Any(p => p.UserId == currentUserId) &&
                c.Participants.Any(p => p.UserId == targetUserId) &&
                c.ServiceRequestId == serviceReqId, cancellationToken);

        if (existingConv == null)
        {
            existingConv = await _context.Conversations
                .Include(c => c.Participants).ThenInclude(p => p.User)
                .FirstOrDefaultAsync(c =>
                    c.Participants.Any(p => p.UserId == currentUserId) &&
                    c.Participants.Any(p => p.UserId == targetUserId), cancellationToken);
        }

        if (existingConv != null)
        {
            if (!existingConv.Participants.Any(p => p.UserId == currentUserId))
            {
                existingConv.Participants.Add(new ConversationParticipant { UserId = currentUserId });
                await _context.SaveChangesAsync(cancellationToken);
            }
            if (!existingConv.Participants.Any(p => p.UserId == targetUserId))
            {
                existingConv.Participants.Add(new ConversationParticipant { UserId = targetUserId });
                await _context.SaveChangesAsync(cancellationToken);
            }

            if (!string.IsNullOrWhiteSpace(request.InitialMessage))
            {
                try
                {
                    await SendMessageAsync(currentUserId, new SendMessageRequest
                    {
                        ConversationId = existingConv.Id,
                        Content = request.InitialMessage
                    }, cancellationToken);
                }
                catch
                {
                    // Non-fatal
                }
            }
            return await GetConversationByIdAsync(currentUserId, existingConv.Id, cancellationToken);
        }

        var conv = new Conversation
        {
            Title = $"Conversation with {recipient.FullName}",
            ServiceRequestId = serviceReqId,
            CreatedAt = DateTime.UtcNow
        };
        conv.Participants.Add(new ConversationParticipant { UserId = currentUserId });
        conv.Participants.Add(new ConversationParticipant { UserId = targetUserId });

        _context.Conversations.Add(conv);
        await _context.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(request.InitialMessage))
        {
            try
            {
                await SendMessageAsync(currentUserId, new SendMessageRequest
                {
                    ConversationId = conv.Id,
                    Content = request.InitialMessage
                }, cancellationToken);
            }
            catch
            {
                // Non-fatal
            }
        }

        return await GetConversationByIdAsync(currentUserId, conv.Id, cancellationToken);
    }

    public async Task<PagedResult<MessageDto>> GetMessagesAsync(Guid userId, Guid conversationId, PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        var isParticipant = await _context.ConversationParticipants.AnyAsync(p => p.ConversationId == conversationId && p.UserId == userId, cancellationToken);
        if (!isParticipant)
            throw new ForbiddenException("You are not a participant in this conversation.");

        var (items, total) = await _msgRepo.GetConversationMessagesAsync(conversationId, pagination.PageNumber, pagination.PageSize, cancellationToken);

        var dtos = items.Select(m => new MessageDto
        {
            Id = m.Id,
            ConversationId = m.ConversationId,
            SenderId = m.SenderId,
            SenderName = m.Sender?.FullName ?? string.Empty,
            SenderAvatarUrl = m.Sender?.AvatarUrl,
            Content = m.Content,
            IsRead = m.IsRead,
            CreatedAt = m.CreatedAt,
            Attachments = m.Attachments.Select(a => new MessageAttachmentDto
            {
                Id = a.Id,
                FileName = a.FileName,
                FileUrl = a.FileUrl,
                FileSize = a.FileSize,
                ContentType = a.ContentType
            }).ToList()
        }).ToList();

        // Automatically mark as read
        await _msgRepo.MarkMessagesAsReadAsync(conversationId, userId, cancellationToken);

        return new PagedResult<MessageDto>(dtos, total, pagination.PageNumber, pagination.PageSize);
    }

    public async Task<MessageDto> SendMessageAsync(Guid userId, SendMessageRequest request, CancellationToken cancellationToken = default)
    {
        var conv = await _context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.Id == request.ConversationId, cancellationToken);

        if (conv == null)
            throw new NotFoundException(nameof(Conversation), request.ConversationId);

        if (!conv.Participants.Any(p => p.UserId == userId))
            throw new ForbiddenException("You are not a participant in this conversation.");

        var sender = await _context.Users.FindAsync(new object[] { userId }, cancellationToken);

        var msg = new Message
        {
            ConversationId = request.ConversationId,
            SenderId = userId,
            Content = request.Content ?? string.Empty,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        if (request.Attachments != null)
        {
            foreach (var att in request.Attachments)
            {
                msg.Attachments.Add(new MessageAttachment
                {
                    FileName = att.FileName,
                    FileUrl = att.FileUrl,
                    FileSize = att.FileSize,
                    ContentType = att.ContentType
                });
            }
        }

        _context.Messages.Add(msg);
        conv.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        var messageDto = new MessageDto
        {
            Id = msg.Id,
            ConversationId = msg.ConversationId,
            SenderId = msg.SenderId,
            SenderName = sender?.FullName ?? string.Empty,
            SenderAvatarUrl = sender?.AvatarUrl,
            Content = msg.Content,
            IsRead = false,
            CreatedAt = msg.CreatedAt,
            Attachments = msg.Attachments.Select(a => new MessageAttachmentDto
            {
                Id = a.Id,
                FileName = a.FileName,
                FileUrl = a.FileUrl,
                FileSize = a.FileSize,
                ContentType = a.ContentType
            }).ToList()
        };

        try
        {
            // Real-time dispatch via SignalR
            await _chatNotifier.SendMessageToConversationAsync(conv.Id, messageDto);
        }
        catch
        {
            // SignalR notification is best-effort
        }

        try
        {
            // Notify other participants
            var others = conv.Participants.Where(p => p.UserId != userId).Select(p => p.UserId).ToList();
            foreach (var recipientId in others)
            {
                await _notificationService.CreateNotificationAsync(
                    recipientId,
                    $"New message from {sender?.FullName}",
                    msg.Content.Length > 80 ? msg.Content[..80] + "..." : msg.Content,
                    NotificationType.Message,
                    conv.Id.ToString(),
                    nameof(Conversation),
                    cancellationToken);
            }
        }
        catch
        {
            // Notification is best-effort
        }

        return messageDto;
    }

    public async Task DeleteMessageAsync(Guid userId, Guid messageId, CancellationToken cancellationToken = default)
    {
        var message = await _context.Messages
            .Include(m => m.Conversation).ThenInclude(c => c!.Participants)
            .FirstOrDefaultAsync(m => m.Id == messageId, cancellationToken);

        if (message == null)
            throw new NotFoundException(nameof(Message), messageId);

        // A user can delete their own message
        if (message.SenderId != userId)
            throw new ForbiddenException("You can only delete your own messages.");

        _context.Messages.Remove(message);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteConversationForUserAsync(Guid userId, Guid conversationId, CancellationToken cancellationToken = default)
    {
        var participant = await _context.ConversationParticipants
            .FirstOrDefaultAsync(p => p.ConversationId == conversationId && p.UserId == userId, cancellationToken);

        if (participant != null)
        {
            _context.ConversationParticipants.Remove(participant);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task MarkMessagesAsReadAsync(Guid userId, Guid conversationId, CancellationToken cancellationToken = default)
    {
        await _msgRepo.MarkMessagesAsReadAsync(conversationId, userId, cancellationToken);
    }

    public async Task<int> GetUnreadMessageCountAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _msgRepo.GetUnreadMessageCountAsync(userId, cancellationToken);
    }
}
