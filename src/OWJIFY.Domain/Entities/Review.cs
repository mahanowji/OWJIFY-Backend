using System;
using OWJIFY.Domain.Common;

namespace OWJIFY.Domain.Entities;

public class Review : BaseEntity
{
    public Guid ServiceRequestId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid ProfessionalProfileId { get; set; }
    public int Rating { get; set; } // 1 - 5
    public string Comment { get; set; } = string.Empty;
    public int QualityRating { get; set; } = 5;
    public int CommunicationRating { get; set; } = 5;
    public int TimelinessRating { get; set; } = 5;

    public virtual ServiceRequest? ServiceRequest { get; set; }
    public virtual ApplicationUser? Customer { get; set; }
    public virtual ProfessionalProfile? ProfessionalProfile { get; set; }
    public virtual ReviewReply? Reply { get; set; }
}

public class ReviewReply : BaseEntity
{
    public Guid ReviewId { get; set; }
    public Guid ProfessionalProfileId { get; set; }
    public string Content { get; set; } = string.Empty;

    public virtual Review? Review { get; set; }
    public virtual ProfessionalProfile? ProfessionalProfile { get; set; }
}
