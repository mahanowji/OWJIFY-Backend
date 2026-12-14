using System;
using System.Collections.Generic;
using OWJIFY.Application.Common;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Application.DTOs.Advertisements;

public class AdvertisementDto
{
    public Guid Id { get; set; }
    public Guid ProfessionalProfileId { get; set; }
    public Guid ProfessionalUserId { get; set; }
    public string ProfessionalName { get; set; } = string.Empty;
    public string? ProfessionalAvatarUrl { get; set; }
    public double ProfessionalRating { get; set; }
    public double Rating { get; set; }
    public int TotalReviews { get; set; }
    public bool IsProfessionalVerified { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public PriceType PriceType { get; set; }
    public string? Location { get; set; }
    public AdvertisementStatus Status { get; set; }
    public string? RejectionReason { get; set; }
    public int ViewsCount { get; set; }
    public bool IsFeatured { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? PrimaryImageUrl { get; set; }
    public List<string> ImageUrls { get; set; } = new List<string>();
    public List<string> Skills { get; set; } = new List<string>();
}

public class AdvertisementDetailDto : AdvertisementDto
{
    public List<AdvertisementImageDto> Images { get; set; } = new List<AdvertisementImageDto>();
    public List<AdvertisementSkillDto> SkillDetails { get; set; } = new List<AdvertisementSkillDto>();
}

public class AdvertisementImageDto
{
    public Guid Id { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
    public int DisplayOrder { get; set; }
}

public class AdvertisementSkillDto
{
    public Guid SkillId { get; set; }
    public string SkillName { get; set; } = string.Empty;
}

public class CreateAdvertisementRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string Description { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public decimal Price { get; set; }
    public PriceType PriceType { get; set; } = PriceType.Fixed;
    public string? Location { get; set; }
    public List<string>? ImageUrls { get; set; }
    public List<Guid>? SkillIds { get; set; }
}

public class UpdateAdvertisementRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string Description { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public decimal Price { get; set; }
    public PriceType PriceType { get; set; }
    public string? Location { get; set; }
    public AdvertisementStatus Status { get; set; }
    public List<string>? ImageUrls { get; set; }
    public List<Guid>? SkillIds { get; set; }
}

public class ChangeAdvertisementStatusRequest
{
    public AdvertisementStatus Status { get; set; }
    public string? RejectionReason { get; set; }
}

public class AdvertisementFilterParams : PaginationParams
{
    public string? SearchTerm { get; set; }
    public PriceType? PriceType { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? SkillId { get; set; }
    public string? Location { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public AdvertisementStatus? Status { get; set; }
    public bool? IsFeatured { get; set; }
    public string? SortBy { get; set; } // "price_asc", "price_desc", "rating", "newest"
}
