using System;
using System.Collections.Generic;
using OWJIFY.Application.DTOs.Conversations;
using OWJIFY.Application.DTOs.Notifications;
using OWJIFY.Application.DTOs.ServiceRequests;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Application.DTOs.Dashboard;

public class CustomerDashboardDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public int TotalRequests { get; set; }
    public int PendingRequests { get; set; }
    public int AcceptedRequests { get; set; }
    public int CompletedRequests { get; set; }
    public int FavoriteProfessionalsCount { get; set; }
    public int UnreadMessagesCount { get; set; }
    public int UnreadNotificationsCount { get; set; }
    public List<ServiceRequestDto> RecentRequests { get; set; } = new List<ServiceRequestDto>();
    public List<NotificationDto> RecentNotifications { get; set; } = new List<NotificationDto>();
}

public class ProfessionalDashboardDto
{
    public string FullName { get; set; } = string.Empty;
    public string? ProfessionalHeadline { get; set; }
    public string? AvatarUrl { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public int ProfileCompletionPercentage { get; set; }
    public int TotalAdvertisements { get; set; }
    public int PublishedAdvertisements { get; set; }
    public int PendingAdvertisements { get; set; }
    public int PendingRequests { get; set; }
    public int AcceptedRequests { get; set; }
    public int CompletedJobs { get; set; }
    public double AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public int UnreadMessagesCount { get; set; }
    public List<ServiceRequestDto> RecentIncomingRequests { get; set; } = new List<ServiceRequestDto>();
    public List<NotificationDto> RecentNotifications { get; set; } = new List<NotificationDto>();
}

public class OperatorDashboardDto
{
    public int AssignedTicketsCount { get; set; }
    public int OpenTicketsCount { get; set; }
    public int PendingReportsCount { get; set; }
    public int ResolvedTicketsCount { get; set; }
    public int TotalModeratedReportsCount { get; set; }
}

public class AdminDashboardDto
{
    public int TotalUsers { get; set; }
    public int TotalCustomers { get; set; }
    public int TotalProfessionals { get; set; }
    public int TotalOperators { get; set; }
    public int ActiveUsers { get; set; }
    public int NewRegistrationsThisMonth { get; set; }
    public int TotalAdvertisements { get; set; }
    public int PublishedAdvertisements { get; set; }
    public int TotalServiceRequests { get; set; }
    public int CompletedRequests { get; set; }
    public int PendingReports { get; set; }
    public int PendingVerificationRequests { get; set; }
    public int OpenSupportTickets { get; set; }
}
