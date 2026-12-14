using System;
using System.Collections.Generic;
using OWJIFY.Domain.Common;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Domain.Entities;

public class Advertisement : BaseEntity
{
    public Guid ProfessionalProfileId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public decimal Price { get; set; }
    public PriceType PriceType { get; set; } = PriceType.Fixed;
    public string? Location { get; set; }
    public AdvertisementStatus Status { get; set; } = AdvertisementStatus.Draft;
    public string? RejectionReason { get; set; }
    public int ViewsCount { get; set; } = 0;
    public bool IsFeatured { get; set; } = false;

    public virtual ProfessionalProfile? ProfessionalProfile { get; set; }
    public virtual Category? Category { get; set; }
    public virtual ICollection<AdvertisementImage> Images { get; set; } = new List<AdvertisementImage>();
    public virtual ICollection<AdvertisementSkill> Skills { get; set; } = new List<AdvertisementSkill>();
    public virtual ICollection<ServiceRequest> ServiceRequests { get; set; } = new List<ServiceRequest>();
    public virtual ICollection<FavoriteAdvertisement> FavoritedByCustomers { get; set; } = new List<FavoriteAdvertisement>();
}

public class AdvertisementImage : BaseEntity
{
    public Guid AdvertisementId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public bool IsPrimary { get; set; } = false;
    public int DisplayOrder { get; set; } = 0;

    public virtual Advertisement? Advertisement { get; set; }
}

public class AdvertisementSkill
{
    public Guid AdvertisementId { get; set; }
    public Guid SkillId { get; set; }

    public virtual Advertisement? Advertisement { get; set; }
    public virtual Skill? Skill { get; set; }
}
