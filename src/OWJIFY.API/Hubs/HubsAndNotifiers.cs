using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using OWJIFY.Application.DTOs.Conversations;
using OWJIFY.Application.DTOs.Notifications;
using OWJIFY.Application.Interfaces.Services;
using OWJIFY.Infrastructure.Data;

namespace OWJIFY.API.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly ApplicationDbContext _context;

    public ChatHub(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task JoinConversation(string conversationId)
    {
        if (Guid.TryParse(conversationId, out var convId) && Guid.TryParse(Context.UserIdentifier, out var userId))
        {
            // Security verification: Check conversation membership before joining group
            var isMember = await _context.ConversationParticipants
                .AnyAsync(p => p.ConversationId == convId && p.UserId == userId);

            if (isMember)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, $"conv_{convId}");
            }
        }
    }

    public async Task LeaveConversation(string conversationId)
    {
        if (Guid.TryParse(conversationId, out var convId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"conv_{convId}");
        }
    }
}

[Authorize]
public class NotificationHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user_{userId}");
        }
        await base.OnDisconnectedAsync(exception);
    }
}

public class SignalRChatRealtimeNotifier : IChatRealtimeNotifier
{
    private readonly IHubContext<ChatHub> _hubContext;

    public SignalRChatRealtimeNotifier(IHubContext<ChatHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task SendMessageToConversationAsync(Guid conversationId, MessageDto message)
    {
        await _hubContext.Clients.Group($"conv_{conversationId}").SendAsync("ReceiveMessage", message);
    }

    public async Task NotifyConversationUpdatedAsync(Guid conversationId, ConversationDto conversation)
    {
        await _hubContext.Clients.Group($"conv_{conversationId}").SendAsync("ConversationUpdated", conversation);
    }
}

public class SignalRNotificationRealtimeNotifier : INotificationRealtimeNotifier
{
    private readonly IHubContext<NotificationHub> _hubContext;

    public SignalRNotificationRealtimeNotifier(IHubContext<NotificationHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public async Task SendNotificationToUserAsync(Guid userId, NotificationDto notification)
    {
        await _hubContext.Clients.Group($"user_{userId}").SendAsync("ReceiveNotification", notification);
    }
}
