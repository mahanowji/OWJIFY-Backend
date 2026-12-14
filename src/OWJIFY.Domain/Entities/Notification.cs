using System;
using OWJIFY.Domain.Common;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Domain.Entities;

public class Notification : BaseEntity
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public NotificationType Type { get; set; } = NotificationType.System;
    public string? ReferenceId { get; set; }
    public string? ReferenceType { get; set; }
    public bool IsRead { get; set; } = false;

    public virtual ApplicationUser? User { get; set; }
}
