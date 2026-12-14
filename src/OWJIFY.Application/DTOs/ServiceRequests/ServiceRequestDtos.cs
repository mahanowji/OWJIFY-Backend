using System;
using OWJIFY.Application.Common;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Application.DTOs.ServiceRequests;

public class ServiceRequestDto
{
    public Guid Id { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerEmail { get; set; }
    public string? CustomerPhoneNumber { get; set; }
    public string? CustomerAvatarUrl { get; set; }

    public Guid ProfessionalProfileId { get; set; }
    public Guid ProfessionalUserId { get; set; }
    public string ProfessionalName { get; set; } = string.Empty;
    public string? ProfessionalAvatarUrl { get; set; }
    public string? ProfessionalHeadline { get; set; }
    public bool IsProfessionalVerified { get; set; }

    public Guid? AdvertisementId { get; set; }
    public string? AdvertisementTitle { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal? Budget { get; set; }
    public DateTime? PreferredDate { get; set; }
    public string? Location { get; set; }
    public RequestStatus Status { get; set; }
    public string? RejectionReason { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool HasReview { get; set; }
    public Guid? ConversationId { get; set; }
}

public class CreateServiceRequestRequest
{
    public Guid ProfessionalProfileId { get; set; }
    public Guid? AdvertisementId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal? Budget { get; set; }
    public DateTime? PreferredDate { get; set; }
    public string? Location { get; set; }
}

public class UpdateServiceRequestStatusRequest
{
    public RequestStatus NewStatus { get; set; }
    public string? Reason { get; set; }
}

public class ServiceRequestFilterParams : PaginationParams
{
    public RequestStatus? Status { get; set; }
}
