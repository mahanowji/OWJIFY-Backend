using System;

namespace OWJIFY.Application.DTOs.Reviews;

public class ReviewDto
{
    public Guid Id { get; set; }
    public Guid ServiceRequestId { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerAvatarUrl { get; set; }
    public Guid ProfessionalProfileId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public int QualityRating { get; set; }
    public int CommunicationRating { get; set; }
    public int TimelinessRating { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public ReviewReplyDto? Reply { get; set; }
}

public class CreateReviewRequest
{
    public Guid ServiceRequestId { get; set; }
    public Guid? ProfessionalProfileId { get; set; }
    public Guid? AdvertisementId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public int QualityRating { get; set; } = 5;
    public int CommunicationRating { get; set; } = 5;
    public int TimelinessRating { get; set; } = 5;
}

public class UpdateReviewRequest
{
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public int QualityRating { get; set; }
    public int CommunicationRating { get; set; }
    public int TimelinessRating { get; set; }
}

public class ReviewReplyDto
{
    public Guid Id { get; set; }
    public Guid ReviewId { get; set; }
    public Guid ProfessionalProfileId { get; set; }
    public string ProfessionalName { get; set; } = string.Empty;
    public string? ProfessionalAvatarUrl { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateReviewReplyRequest
{
    public string Content { get; set; } = string.Empty;
}

public class RatingStatisticsDto
{
    public double AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public int Star5Count { get; set; }
    public int Star4Count { get; set; }
    public int Star3Count { get; set; }
    public int Star2Count { get; set; }
    public int Star1Count { get; set; }
    public double AverageQuality { get; set; }
    public double AverageCommunication { get; set; }
    public double AverageTimeliness { get; set; }
}
