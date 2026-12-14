using System;
using OWJIFY.Application.Common;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Application.DTOs.Reports;

public class ReportDto
{
    public Guid Id { get; set; }
    public Guid ReporterId { get; set; }
    public string ReporterName { get; set; } = string.Empty;
    public ReportTargetType TargetType { get; set; }
    public string TargetId { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public ReportStatus Status { get; set; }
    public string? ModeratorNotes { get; set; }
    public Guid? AssignedToUserId { get; set; }
    public string? AssignedToUserName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }

    // Target preview & details
    public string? TargetTitle { get; set; }
    public string? TargetSnippet { get; set; }
    public string? TargetImageUrl { get; set; }
    public string? TargetOwnerName { get; set; }
}

public class CreateReportRequest
{
    public ReportTargetType TargetType { get; set; }
    public string TargetId { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
}

public class UpdateReportStatusRequest
{
    public ReportStatus Status { get; set; }
    public string? ModeratorNotes { get; set; }
}

public class ReportFilterParams : PaginationParams
{
    public ReportStatus? Status { get; set; }
    public ReportTargetType? TargetType { get; set; }
    public Guid? AssignedToUserId { get; set; }
}
