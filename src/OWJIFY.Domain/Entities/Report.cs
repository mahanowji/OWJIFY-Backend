using System;
using OWJIFY.Domain.Common;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Domain.Entities;

public class Report : BaseEntity
{
    public Guid ReporterId { get; set; }
    public ReportTargetType TargetType { get; set; }
    public string TargetId { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public ReportStatus Status { get; set; } = ReportStatus.Pending;
    public string? ModeratorNotes { get; set; }
    public Guid? AssignedToUserId { get; set; }
    public DateTime? ResolvedAt { get; set; }

    public virtual ApplicationUser? Reporter { get; set; }
    public virtual ApplicationUser? AssignedToUser { get; set; }
}
