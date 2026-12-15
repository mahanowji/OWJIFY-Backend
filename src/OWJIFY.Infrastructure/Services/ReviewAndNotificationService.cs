using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OWJIFY.Application.Common;
using OWJIFY.Application.Common.Exceptions;
using OWJIFY.Application.DTOs.Notifications;
using OWJIFY.Application.DTOs.Reviews;
using OWJIFY.Application.Interfaces.Repositories;
using OWJIFY.Application.Interfaces.Services;
using OWJIFY.Domain.Entities;
using OWJIFY.Domain.Enums;
using OWJIFY.Infrastructure.Data;

namespace OWJIFY.Infrastructure.Services;

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviewRepo;
    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly IAuditLogService _auditLogService;

    public ReviewService(
        IReviewRepository reviewRepo,
        ApplicationDbContext context,
        INotificationService notificationService,
        IAuditLogService auditLogService)
    {
        _reviewRepo = reviewRepo;
        _context = context;
        _notificationService = notificationService;
        _auditLogService = auditLogService;
    }

    public async Task<ReviewDto> CreateReviewAsync(Guid customerId, CreateReviewRequest request, CancellationToken cancellationToken = default)
    {
        ServiceRequest? sr = null;
        Guid proProfileId = Guid.Empty;

        if (request.ServiceRequestId != Guid.Empty)
        {
            sr = await _context.ServiceRequests
                .Include(r => r.ProfessionalProfile).ThenInclude(p => p!.User)
                .FirstOrDefaultAsync(r => r.Id == request.ServiceRequestId, cancellationToken);

            if (sr != null)
                proProfileId = sr.ProfessionalProfileId;
        }

        if (proProfileId == Guid.Empty && request.ProfessionalProfileId.HasValue && request.ProfessionalProfileId.Value != Guid.Empty)
        {
            proProfileId = request.ProfessionalProfileId.Value;
        }

        if (proProfileId == Guid.Empty && request.AdvertisementId.HasValue && request.AdvertisementId.Value != Guid.Empty)
        {
            var ad = await _context.Advertisements.FirstOrDefaultAsync(a => a.Id == request.AdvertisementId.Value, cancellationToken);
            if (ad != null)
                proProfileId = ad.ProfessionalProfileId;
        }

        if (proProfileId == Guid.Empty)
            throw new BadRequestException("Professional profile or advertisement must be specified.");

        var targetProfile = await _context.ProfessionalProfiles.FirstOrDefaultAsync(p => p.Id == proProfileId, cancellationToken);
        if (targetProfile != null && targetProfile.UserId == customerId)
        {
            throw new BadRequestException("You cannot submit a review for your own profile or advertisement.");
        }

        if (request.Rating < 1) request.Rating = 1;
        if (request.Rating > 5) request.Rating = 5;

        // Direct reviews allowed without booking: If no service request exists, link or create one to satisfy schema
        if (sr == null)
        {
            if (request.AdvertisementId.HasValue && request.AdvertisementId.Value != Guid.Empty)
            {
                sr = await _context.ServiceRequests
                    .Include(r => r.ProfessionalProfile).ThenInclude(p => p!.User)
                    .FirstOrDefaultAsync(r => r.CustomerId == customerId && r.AdvertisementId == request.AdvertisementId.Value, cancellationToken);
            }
            else
            {
                sr = await _context.ServiceRequests
                    .Include(r => r.ProfessionalProfile).ThenInclude(p => p!.User)
                    .FirstOrDefaultAsync(r => r.CustomerId == customerId && r.ProfessionalProfileId == proProfileId && r.AdvertisementId == null, cancellationToken);
            }
        }

        if (sr == null)
        {
            sr = new ServiceRequest
            {
                RequestNumber = $"DIR-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}",
                CustomerId = customerId,
                ProfessionalProfileId = proProfileId,
                AdvertisementId = request.AdvertisementId,
                Title = "Direct Review",
                Description = "Direct review for specialist advertisement",
                Status = RequestStatus.Completed,
                CompletedAt = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };
            _context.ServiceRequests.Add(sr);
            await _context.SaveChangesAsync(cancellationToken);
        }
        else if (sr.AdvertisementId == null && request.AdvertisementId.HasValue)
        {
            sr.AdvertisementId = request.AdvertisementId.Value;
            await _context.SaveChangesAsync(cancellationToken);
        }

        Review? existingReview = null;
        if (request.AdvertisementId.HasValue && request.AdvertisementId.Value != Guid.Empty)
        {
            existingReview = await _context.Reviews
                .Include(r => r.ServiceRequest)
                .FirstOrDefaultAsync(r => r.CustomerId == customerId && r.ServiceRequest != null && r.ServiceRequest.AdvertisementId == request.AdvertisementId.Value, cancellationToken);
        }
        else
        {
            existingReview = await _context.Reviews
                .FirstOrDefaultAsync(r => r.CustomerId == customerId && r.ServiceRequestId == sr.Id, cancellationToken);
        }

        if (existingReview != null)
        {
            // Update the existing review seamlessly
            existingReview.Rating = request.Rating;
            existingReview.Comment = request.Comment.Trim();
            existingReview.QualityRating = request.QualityRating;
            existingReview.CommunicationRating = request.CommunicationRating;
            existingReview.TimelinessRating = request.TimelinessRating;
            existingReview.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
            await RecalculateProfessionalRatingAsync(proProfileId, cancellationToken);

            return await GetReviewDtoByIdAsync(existingReview.Id, cancellationToken);
        }

        var review = new Review
        {
            ServiceRequestId = sr.Id,
            CustomerId = customerId,
            ProfessionalProfileId = proProfileId,
            Rating = request.Rating,
            Comment = request.Comment.Trim(),
            QualityRating = request.QualityRating,
            CommunicationRating = request.CommunicationRating,
            TimelinessRating = request.TimelinessRating,
            CreatedAt = DateTime.UtcNow
        };

        await _reviewRepo.AddAsync(review, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        // Recalculate rating stats on ProfessionalProfile
        await RecalculateProfessionalRatingAsync(proProfileId, cancellationToken);

        // Notify professional
        try
        {
            var proProf = await _context.ProfessionalProfiles.FirstOrDefaultAsync(p => p.Id == proProfileId, cancellationToken);
            if (proProf != null)
            {
                await _notificationService.CreateNotificationAsync(
                    proProf.UserId,
                    "New Review Received",
                    $"A customer left a {review.Rating}-star review: \"{(review.Comment.Length > 60 ? review.Comment[..60] + "..." : review.Comment)}\".",
                    NotificationType.Review,
                    review.Id.ToString(),
                    nameof(Review),
                    cancellationToken);
            }
        }
        catch
        {
            // Non-fatal
        }

        await _auditLogService.LogAsync(customerId, null, "CreateReview", nameof(Review), review.Id.ToString());

        return await GetReviewDtoByIdAsync(review.Id, cancellationToken);
    }

    public async Task<ReviewDto> UpdateReviewAsync(Guid customerId, Guid reviewId, UpdateReviewRequest request, CancellationToken cancellationToken = default)
    {
        var review = await _context.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);
        if (review == null)
            throw new NotFoundException(nameof(Review), reviewId);

        if (review.CustomerId != customerId)
            throw new ForbiddenException("You can only update your own reviews.");

        review.Rating = request.Rating;
        review.Comment = request.Comment.Trim();
        review.QualityRating = request.QualityRating;
        review.CommunicationRating = request.CommunicationRating;
        review.TimelinessRating = request.TimelinessRating;
        review.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        await RecalculateProfessionalRatingAsync(review.ProfessionalProfileId, cancellationToken);

        return await GetReviewDtoByIdAsync(review.Id, cancellationToken);
    }

    public async Task DeleteReviewAsync(Guid userId, Guid reviewId, CancellationToken cancellationToken = default)
    {
        var review = await _context.Reviews
            .Include(r => r.Reply)
            .Include(r => r.ServiceRequest)
            .FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);
        if (review == null)
            throw new NotFoundException(nameof(Review), reviewId);

        var isAuthor = review.CustomerId == userId;
        var isAdmin = await _context.UserRoles.AnyAsync(ur => ur.UserId == userId && _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == UserRole.Admin.ToString()), cancellationToken);

        if (!isAuthor && !isAdmin)
            throw new ForbiddenException("You do not have permission to delete this review.");

        var proId = review.ProfessionalProfileId;

        if (review.Reply != null)
        {
            _context.ReviewReplies.Remove(review.Reply);
        }

        var dummySr = review.ServiceRequest;
        _context.Reviews.Remove(review);

        if (dummySr != null && dummySr.RequestNumber.StartsWith("DIR-"))
        {
            _context.ServiceRequests.Remove(dummySr);
        }

        await _context.SaveChangesAsync(cancellationToken);
        await RecalculateProfessionalRatingAsync(proId, cancellationToken);
        await _auditLogService.LogAsync(userId, null, "DeleteReview", nameof(Review), reviewId.ToString());
    }

    public async Task<PagedResult<ReviewDto>> GetProfessionalReviewsAsync(Guid professionalProfileId, PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        var (items, total) = await _reviewRepo.GetProfessionalReviewsAsync(professionalProfileId, pagination.PageNumber, pagination.PageSize, cancellationToken);
        var dtos = items.Select(MapToDto).ToList();
        return new PagedResult<ReviewDto>(dtos, total, pagination.PageNumber, pagination.PageSize);
    }

    public async Task<PagedResult<ReviewDto>> GetAdvertisementReviewsAsync(Guid advertisementId, PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        var ad = await _context.Advertisements.FirstOrDefaultAsync(a => a.Id == advertisementId, cancellationToken);
        if (ad == null)
            throw new NotFoundException(nameof(Advertisement), advertisementId);

        var query = _context.Reviews
            .Include(r => r.Customer)
            .Include(r => r.Reply).ThenInclude(rp => rp!.ProfessionalProfile).ThenInclude(p => p!.User)
            .Include(r => r.ServiceRequest)
            .Where(r => r.ServiceRequest != null && r.ServiceRequest.AdvertisementId == advertisementId)
            .OrderByDescending(r => r.CreatedAt);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pagination.PageNumber - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        var dtos = items.Select(MapToDto).ToList();
        return new PagedResult<ReviewDto>(dtos, total, pagination.PageNumber, pagination.PageSize);
    }

    public async Task<ReviewReplyDto> ReplyToReviewAsync(Guid userId, Guid reviewId, CreateReviewReplyRequest request, CancellationToken cancellationToken = default)
    {
        var review = await _context.Reviews
            .Include(r => r.ProfessionalProfile).ThenInclude(p => p!.User)
            .Include(r => r.Reply)
            .FirstOrDefaultAsync(r => r.Id == reviewId, cancellationToken);

        if (review == null)
            throw new NotFoundException(nameof(Review), reviewId);

        if (review.ProfessionalProfile?.UserId != userId)
            throw new ForbiddenException("Only the professional who received this review may reply to it.");

        if (review.Reply != null)
            throw new BadRequestException("You have already replied to this review.");

        var reply = new ReviewReply
        {
            ReviewId = reviewId,
            ProfessionalProfileId = review.ProfessionalProfileId,
            Content = request.Content.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.ReviewReplies.Add(reply);
        await _context.SaveChangesAsync(cancellationToken);

        // Notify customer
        await _notificationService.CreateNotificationAsync(
            review.CustomerId,
            "Response to Your Review",
            $"{review.ProfessionalProfile?.User?.FullName} replied to your review.",
            NotificationType.Review,
            review.Id.ToString(),
            nameof(Review),
            cancellationToken);

        return new ReviewReplyDto
        {
            Id = reply.Id,
            ReviewId = reply.ReviewId,
            ProfessionalProfileId = reply.ProfessionalProfileId,
            ProfessionalName = review.ProfessionalProfile?.User?.FullName ?? string.Empty,
            ProfessionalAvatarUrl = review.ProfessionalProfile?.User?.AvatarUrl,
            Content = reply.Content,
            CreatedAt = reply.CreatedAt
        };
    }

    public async Task<RatingStatisticsDto> GetRatingStatisticsAsync(Guid professionalProfileId, CancellationToken cancellationToken = default)
    {
        var reviews = await _context.Reviews
            .Where(r => r.ProfessionalProfileId == professionalProfileId)
            .ToListAsync(cancellationToken);

        if (reviews.Count == 0)
        {
            return new RatingStatisticsDto();
        }

        return new RatingStatisticsDto
        {
            TotalReviews = reviews.Count,
            AverageRating = Math.Round(reviews.Average(r => r.Rating), 1),
            Star5Count = reviews.Count(r => r.Rating == 5),
            Star4Count = reviews.Count(r => r.Rating == 4),
            Star3Count = reviews.Count(r => r.Rating == 3),
            Star2Count = reviews.Count(r => r.Rating == 2),
            Star1Count = reviews.Count(r => r.Rating == 1),
            AverageQuality = Math.Round(reviews.Average(r => r.QualityRating), 1),
            AverageCommunication = Math.Round(reviews.Average(r => r.CommunicationRating), 1),
            AverageTimeliness = Math.Round(reviews.Average(r => r.TimelinessRating), 1)
        };
    }

    private async Task RecalculateProfessionalRatingAsync(Guid professionalProfileId, CancellationToken cancellationToken)
    {
        var pro = await _context.ProfessionalProfiles.FirstOrDefaultAsync(p => p.Id == professionalProfileId, cancellationToken);
        if (pro == null) return;

        var reviews = await _context.Reviews.Where(r => r.ProfessionalProfileId == professionalProfileId).ToListAsync(cancellationToken);
        if (reviews.Count == 0)
        {
            pro.AverageRating = 0.0;
            pro.TotalReviews = 0;
        }
        else
        {
            pro.TotalReviews = reviews.Count;
            pro.AverageRating = Math.Round(reviews.Average(r => (double)r.Rating), 1);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task<ReviewDto> GetReviewDtoByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var review = await _reviewRepo.GetDetailedByIdAsync(id, cancellationToken);
        if (review == null) throw new NotFoundException(nameof(Review), id);
        return MapToDto(review);
    }

    private static ReviewDto MapToDto(Review r)
    {
        return new ReviewDto
        {
            Id = r.Id,
            ServiceRequestId = r.ServiceRequestId,
            CustomerId = r.CustomerId,
            CustomerName = r.Customer?.FullName ?? string.Empty,
            CustomerAvatarUrl = r.Customer?.AvatarUrl,
            ProfessionalProfileId = r.ProfessionalProfileId,
            Rating = r.Rating,
            Comment = r.Comment,
            QualityRating = r.QualityRating,
            CommunicationRating = r.CommunicationRating,
            TimelinessRating = r.TimelinessRating,
            CreatedAt = r.CreatedAt,
            UpdatedAt = r.UpdatedAt,
            Reply = r.Reply != null ? new ReviewReplyDto
            {
                Id = r.Reply.Id,
                ReviewId = r.Reply.ReviewId,
                ProfessionalProfileId = r.Reply.ProfessionalProfileId,
                ProfessionalName = r.Reply.ProfessionalProfile?.User?.FullName ?? string.Empty,
                ProfessionalAvatarUrl = r.Reply.ProfessionalProfile?.User?.AvatarUrl,
                Content = r.Reply.Content,
                CreatedAt = r.Reply.CreatedAt,
                UpdatedAt = r.Reply.UpdatedAt
            } : null
        };
    }
}

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepo;
    private readonly ApplicationDbContext _context;
    private readonly INotificationRealtimeNotifier _notifier;

    public NotificationService(
        INotificationRepository notificationRepo,
        ApplicationDbContext context,
        INotificationRealtimeNotifier notifier)
    {
        _notificationRepo = notificationRepo;
        _context = context;
        _notifier = notifier;
    }

    public async Task<PagedResult<NotificationDto>> GetUserNotificationsAsync(Guid userId, bool? onlyUnread, PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        var (items, total) = await _notificationRepo.GetUserNotificationsAsync(userId, onlyUnread, pagination.PageNumber, pagination.PageSize, cancellationToken);
        var dtos = items.Select(MapToDto).ToList();
        return new PagedResult<NotificationDto>(dtos, total, pagination.PageNumber, pagination.PageSize);
    }

    public async Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _notificationRepo.GetUnreadCountAsync(userId, cancellationToken);
    }

    public async Task MarkAsReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken = default)
    {
        var item = await _notificationRepo.GetByIdAsync(notificationId, cancellationToken);
        if (item != null && item.UserId == userId)
        {
            item.IsRead = true;
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        await _notificationRepo.MarkAllAsReadAsync(userId, cancellationToken);
    }

    public async Task DeleteNotificationAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken = default)
    {
        var item = await _notificationRepo.GetByIdAsync(notificationId, cancellationToken);
        if (item != null && item.UserId == userId)
        {
            await _notificationRepo.DeleteAsync(item, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task CreateNotificationAsync(Guid userId, string title, string message, NotificationType type, string? refId = null, string? refType = null, CancellationToken cancellationToken = default)
    {
        var notification = new Notification
        {
            UserId = userId,
            Title = title,
            Message = message,
            Type = type,
            ReferenceId = refId,
            ReferenceType = refType,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        await _notificationRepo.AddAsync(notification, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        // Real-time SignalR dispatch
        await _notifier.SendNotificationToUserAsync(userId, MapToDto(notification));
    }

    private static NotificationDto MapToDto(Notification n)
    {
        return new NotificationDto
        {
            Id = n.Id,
            UserId = n.UserId,
            Title = n.Title,
            Message = n.Message,
            Type = n.Type,
            ReferenceId = n.ReferenceId,
            ReferenceType = n.ReferenceType,
            IsRead = n.IsRead,
            CreatedAt = n.CreatedAt
        };
    }
}
