using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OWJIFY.Application.Common;
using OWJIFY.Application.DTOs.Reviews;
using OWJIFY.Application.Interfaces.Services;

namespace OWJIFY.API.Controllers;

public class ReviewsController : BaseApiController
{
    private readonly IReviewService _reviewService;

    public ReviewsController(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CreateReview([FromBody] CreateReviewRequest request, CancellationToken cancellationToken)
    {
        var result = await _reviewService.CreateReviewAsync(CurrentUserId, request, cancellationToken);
        return OkResponse(result, "Review submitted successfully.");
    }

    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateReview(Guid id, [FromBody] UpdateReviewRequest request, CancellationToken cancellationToken)
    {
        var result = await _reviewService.UpdateReviewAsync(CurrentUserId, id, request, cancellationToken);
        return OkResponse(result, "Review updated successfully.");
    }

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteReview(Guid id, CancellationToken cancellationToken)
    {
        await _reviewService.DeleteReviewAsync(CurrentUserId, id, cancellationToken);
        return OkResponse("Review deleted successfully.");
    }

    [AllowAnonymous]
    [HttpGet("professional/{professionalProfileId:guid}")]
    public async Task<IActionResult> GetProfessionalReviews(Guid professionalProfileId, [FromQuery] PaginationParams pagination, CancellationToken cancellationToken)
    {
        var result = await _reviewService.GetProfessionalReviewsAsync(professionalProfileId, pagination, cancellationToken);
        return OkResponse(result);
    }

    [AllowAnonymous]
    [HttpGet("advertisement/{advertisementId:guid}")]
    public async Task<IActionResult> GetAdvertisementReviews(Guid advertisementId, [FromQuery] PaginationParams pagination, CancellationToken cancellationToken)
    {
        var result = await _reviewService.GetAdvertisementReviewsAsync(advertisementId, pagination, cancellationToken);
        return OkResponse(result);
    }

    [AllowAnonymous]
    [HttpGet("professional/{professionalProfileId:guid}/statistics")]
    public async Task<IActionResult> GetRatingStatistics(Guid professionalProfileId, CancellationToken cancellationToken)
    {
        var stats = await _reviewService.GetRatingStatisticsAsync(professionalProfileId, cancellationToken);
        return OkResponse(stats);
    }

    [Authorize(Roles = "Professional,Admin")]
    [HttpPost("{id:guid}/reply")]
    public async Task<IActionResult> ReplyToReview(Guid id, [FromBody] CreateReviewReplyRequest request, CancellationToken cancellationToken)
    {
        var reply = await _reviewService.ReplyToReviewAsync(CurrentUserId, id, request, cancellationToken);
        return OkResponse(reply, "Reply submitted successfully.");
    }
}

public class NotificationsController : BaseApiController
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetNotifications([FromQuery] bool? onlyUnread, [FromQuery] PaginationParams pagination, CancellationToken cancellationToken)
    {
        var notifications = await _notificationService.GetUserNotificationsAsync(CurrentUserId, onlyUnread, pagination, cancellationToken);
        return OkResponse(notifications);
    }

    [Authorize]
    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken)
    {
        var count = await _notificationService.GetUnreadCountAsync(CurrentUserId, cancellationToken);
        return OkResponse(new { unreadCount = count });
    }

    [Authorize]
    [HttpPatch("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken)
    {
        await _notificationService.MarkAsReadAsync(CurrentUserId, id, cancellationToken);
        return OkResponse("Notification marked as read.");
    }

    [Authorize]
    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        await _notificationService.MarkAllAsReadAsync(CurrentUserId, cancellationToken);
        return OkResponse("All notifications marked as read.");
    }

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _notificationService.DeleteNotificationAsync(CurrentUserId, id, cancellationToken);
        return OkResponse("Notification deleted.");
    }
}
