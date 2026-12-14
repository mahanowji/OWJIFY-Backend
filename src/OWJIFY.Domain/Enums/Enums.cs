namespace OWJIFY.Domain.Enums;

public enum VerificationStatus
{
    Unverified = 0,
    Pending = 1,
    Verified = 2,
    Rejected = 3
}

public enum PriceType
{
    Fixed = 1,
    Hourly = 2,
    StartingAt = 3,
    Negotiable = 4
}

public enum AdvertisementStatus
{
    Draft = 0,
    Published = 1,
    Archived = 2,
    Suspended = 3,
    PendingReview = 4,
    Rejected = 5
}

public enum RequestStatus
{
    Pending = 0,
    Accepted = 1,
    Rejected = 2,
    InProgress = 3,
    Completed = 4,
    Cancelled = 5
}

public enum TicketPriority
{
    Low = 1,
    Normal = 2,
    High = 3,
    Urgent = 4
}

public enum TicketStatus
{
    Open = 1,
    InProgress = 2,
    WaitingForUser = 3,
    Resolved = 4,
    Closed = 5
}

public enum ReportStatus
{
    Pending = 0,
    UnderReview = 1,
    Resolved = 2,
    Rejected = 3
}

public enum ReportTargetType
{
    User = 1,
    Professional = 2,
    Advertisement = 3,
    Message = 4,
    Review = 5
}

public enum NotificationType
{
    ServiceRequest = 1,
    Message = 2,
    Review = 3,
    Verification = 4,
    Ticket = 5,
    System = 6
}
