using System;
using System.Collections.Generic;
using OWJIFY.Domain.Common;

namespace OWJIFY.Domain.Entities;

public class Category : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; } = 0;
    public Guid? ParentCategoryId { get; set; }

    public virtual Category? ParentCategory { get; set; }
    public virtual ICollection<Category> SubCategories { get; set; } = new List<Category>();
    public virtual ICollection<Skill> Skills { get; set; } = new List<Skill>();
    public virtual ICollection<Advertisement> Advertisements { get; set; } = new List<Advertisement>();
}

public class Skill : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public virtual Category? Category { get; set; }
    public virtual ICollection<ProfessionalSkill> ProfessionalSkills { get; set; } = new List<ProfessionalSkill>();
    public virtual ICollection<AdvertisementSkill> AdvertisementSkills { get; set; } = new List<AdvertisementSkill>();
}

public class ProfessionalSkill
{
    public Guid ProfessionalProfileId { get; set; }
    public Guid SkillId { get; set; }
    public int YearsOfExperience { get; set; } = 1;

    public virtual ProfessionalProfile? ProfessionalProfile { get; set; }
    public virtual Skill? Skill { get; set; }
}
