using System;
using System.Collections.Generic;
using OWJIFY.Domain.Common;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Domain.Entities;

public class ProfessionalProfile : BaseEntity
{
    public Guid UserId { get; set; }
    public string? ProfessionalHeadline { get; set; }
    public int ExperienceYears { get; set; }
    public string? Biography { get; set; }
    public string? Location { get; set; }
    public decimal? HourlyRate { get; set; }
    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Unverified;
    public double AverageRating { get; set; } = 0.0;
    public int TotalReviews { get; set; } = 0;
    public int CompletedJobs { get; set; } = 0;
    public string? ProfessionalDescription { get; set; }

    // Navigation properties
    public virtual ApplicationUser? User { get; set; }
    public virtual ICollection<ProfessionalSkill> Skills { get; set; } = new List<ProfessionalSkill>();
    public virtual ICollection<PortfolioItem> PortfolioItems { get; set; } = new List<PortfolioItem>();
    public virtual ICollection<Advertisement> Advertisements { get; set; } = new List<Advertisement>();
    public virtual ICollection<ServiceRequest> ReceivedRequests { get; set; } = new List<ServiceRequest>();
    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();
    public virtual ICollection<ProfessionalVerification> VerificationRequests { get; set; } = new List<ProfessionalVerification>();
    public virtual ICollection<FavoriteProfessional> FavoritedByCustomers { get; set; } = new List<FavoriteProfessional>();
}

public class PortfolioItem : BaseEntity
{
    public Guid ProfessionalProfileId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? ProjectUrl { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int DisplayOrder { get; set; } = 0;

    public virtual ProfessionalProfile? ProfessionalProfile { get; set; }
}
