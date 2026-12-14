using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OWJIFY.Application.Common;
using OWJIFY.Application.DTOs.Conversations;
using OWJIFY.Application.DTOs.ServiceRequests;
using OWJIFY.Application.Interfaces.Services;

namespace OWJIFY.API.Controllers;

public class ServiceRequestsController : BaseApiController
{
    private readonly IServiceRequestService _requestService;

    public ServiceRequestsController(IServiceRequestService requestService)
    {
        _requestService = requestService;
    }

    [Authorize(Roles = "Customer,Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateServiceRequestRequest request, CancellationToken cancellationToken)
    {
        var result = await _requestService.CreateRequestAsync(CurrentUserId, request, cancellationToken);
        return OkResponse(result, "Service request submitted successfully.");
    }

    [Authorize]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _requestService.GetRequestByIdAsync(CurrentUserId, id, cancellationToken);
        return OkResponse(result);
    }

    [Authorize]
    [HttpGet("customer")]
    public async Task<IActionResult> GetCustomerRequests([FromQuery] ServiceRequestFilterParams filter, CancellationToken cancellationToken)
    {
        var result = await _requestService.GetCustomerRequestsAsync(CurrentUserId, filter, cancellationToken);
        return OkResponse(result);
    }

    [Authorize(Roles = "Professional,Admin")]
    [HttpGet("professional")]
    public async Task<IActionResult> GetProfessionalRequests([FromQuery] ServiceRequestFilterParams filter, CancellationToken cancellationToken)
    {
        var result = await _requestService.GetProfessionalRequestsAsync(CurrentUserId, filter, cancellationToken);
        return OkResponse(result);
    }

    [Authorize]
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateServiceRequestStatusRequest request, CancellationToken cancellationToken)
    {
        var result = await _requestService.UpdateRequestStatusAsync(CurrentUserId, id, request, cancellationToken);
        return OkResponse(result, $"Request status updated to {request.NewStatus}.");
    }

    [Authorize(Roles = "Customer,Admin")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _requestService.DeleteRequestAsync(CurrentUserId, id, cancellationToken);
        return OkResponse("Booking request removed successfully.");
    }
}

public class ConversationsController : BaseApiController
{
    private readonly IConversationService _conversationService;

    public ConversationsController(IConversationService conversationService)
    {
        _conversationService = conversationService;
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetMyConversations(CancellationToken cancellationToken)
    {
        var convs = await _conversationService.GetUserConversationsAsync(CurrentUserId, cancellationToken);
        return OkResponse(convs);
    }

    [Authorize]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var conv = await _conversationService.GetConversationByIdAsync(CurrentUserId, id, cancellationToken);
        return OkResponse(conv);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreateOrGet([FromBody] CreateConversationRequest request, CancellationToken cancellationToken)
    {
        var conv = await _conversationService.CreateOrGetConversationAsync(CurrentUserId, request, cancellationToken);
        return OkResponse(conv);
    }

    [Authorize]
    [HttpGet("{id:guid}/messages")]
    public async Task<IActionResult> GetMessages(Guid id, [FromQuery] PaginationParams pagination, CancellationToken cancellationToken)
    {
        var messages = await _conversationService.GetMessagesAsync(CurrentUserId, id, pagination, cancellationToken);
        return OkResponse(messages);
    }

    [Authorize]
    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken)
    {
        await _conversationService.MarkMessagesAsReadAsync(CurrentUserId, id, cancellationToken);
        return OkResponse("Conversation messages marked as read.");
    }

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteConversation(Guid id, CancellationToken cancellationToken)
    {
        await _conversationService.DeleteConversationForUserAsync(CurrentUserId, id, cancellationToken);
        return OkResponse("Conversation removed from your inbox.");
    }
}

public class MessagesController : BaseApiController
{
    private readonly IConversationService _conversationService;

    public MessagesController(IConversationService conversationService)
    {
        _conversationService = conversationService;
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> SendMessage([FromBody] SendMessageRequest request, CancellationToken cancellationToken)
    {
        var msg = await _conversationService.SendMessageAsync(CurrentUserId, request, cancellationToken);
        return OkResponse(msg, "Message sent successfully.");
    }

    [Authorize]
    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken)
    {
        var count = await _conversationService.GetUnreadMessageCountAsync(CurrentUserId, cancellationToken);
        return OkResponse(new { unreadCount = count });
    }

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteMessage(Guid id, CancellationToken cancellationToken)
    {
        await _conversationService.DeleteMessageAsync(CurrentUserId, id, cancellationToken);
        return OkResponse("Message deleted successfully.");
    }
}
