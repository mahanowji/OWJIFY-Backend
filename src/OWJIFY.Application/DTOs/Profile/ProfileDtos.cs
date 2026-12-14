using System;
using System.Collections.Generic;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Application.DTOs.Profile;

public class UserProfileDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? AvatarUrl { get; set; }
    public string? Bio { get; set; }
    public string? Location { get; set; }
    public UserRole AccountType { get; set; }
    public bool IsActive { get; set; }
    public bool IsEmailVerified { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public ProfessionalProfileDto? ProfessionalProfile { get; set; }
}

public class UpdateProfileRequest
{
    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Bio { get; set; }
    public string? Location { get; set; }
    public string? AvatarUrl { get; set; }
}

public class ProfessionalProfileDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? AvatarUrl { get; set; }
    public string? ProfessionalHeadline { get; set; }
    public int ExperienceYears { get; set; }
    public string? Biography { get; set; }
    public string? Location { get; set; }
    public decimal? HourlyRate { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public double AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public int CompletedJobs { get; set; }
    public string? ProfessionalDescription { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<ProfessionalSkillDto> Skills { get; set; } = new List<ProfessionalSkillDto>();
    public List<PortfolioItemDto> PortfolioItems { get; set; } = new List<PortfolioItemDto>();
}

public class UpdateProfessionalProfileRequest
{
    public string? ProfessionalHeadline { get; set; }
    public int ExperienceYears { get; set; }
    public string? Biography { get; set; }
    public string? Location { get; set; }
    public decimal? HourlyRate { get; set; }
    public string? ProfessionalDescription { get; set; }
}

public class PortfolioItemDto
{
    public Guid Id { get; set; }
    public Guid ProfessionalProfileId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? ProjectUrl { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreatePortfolioItemRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? ProjectUrl { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int DisplayOrder { get; set; } = 0;
}

public class UpdatePortfolioItemRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? ProjectUrl { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int DisplayOrder { get; set; }
}

public class ProfessionalSkillDto
{
    public Guid SkillId { get; set; }
    public string SkillName { get; set; } = string.Empty;
    public string? SkillSlug { get; set; }
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int YearsOfExperience { get; set; }
}
