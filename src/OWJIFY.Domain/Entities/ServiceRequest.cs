using System;
using OWJIFY.Domain.Common;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Domain.Entities;

public class ServiceRequest : BaseEntity
{
    public string RequestNumber { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public Guid ProfessionalProfileId { get; set; }
    public Guid? AdvertisementId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal? Budget { get; set; }
    public DateTime? PreferredDate { get; set; }
    public string? Location { get; set; }
    public RequestStatus Status { get; set; } = RequestStatus.Pending;
    public string? RejectionReason { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime? CompletedAt { get; set; }

    public virtual ApplicationUser? Customer { get; set; }
    public virtual ProfessionalProfile? ProfessionalProfile { get; set; }
    public virtual Advertisement? Advertisement { get; set; }
    public virtual Review? Review { get; set; }
    public virtual Conversation? Conversation { get; set; }
}
