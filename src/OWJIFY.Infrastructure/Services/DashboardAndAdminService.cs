using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OWJIFY.Application.Common;
using OWJIFY.Application.Common.Exceptions;
using OWJIFY.Application.DTOs.Admin;
using OWJIFY.Application.DTOs.Dashboard;
using OWJIFY.Application.DTOs.Notifications;
using OWJIFY.Application.DTOs.ServiceRequests;
using OWJIFY.Application.Interfaces.Repositories;
using OWJIFY.Application.Interfaces.Services;
using OWJIFY.Domain.Entities;
using OWJIFY.Domain.Enums;
using OWJIFY.Infrastructure.Data;

namespace OWJIFY.Infrastructure.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _context;
    private readonly IMessageRepository _msgRepo;
    private readonly INotificationRepository _notifRepo;

    public DashboardService(
        ApplicationDbContext context,
        IMessageRepository msgRepo,
        INotificationRepository notifRepo)
    {
        _context = context;
        _msgRepo = msgRepo;
        _notifRepo = notifRepo;
    }

    public async Task<CustomerDashboardDto> GetCustomerDashboardAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users.FindAsync(new object[] { customerId }, cancellationToken);
        if (user == null)
            throw new NotFoundException(nameof(ApplicationUser), customerId);

        var requestsQuery = _context.ServiceRequests.Where(r => r.CustomerId == customerId);

        var totalRequests = await requestsQuery.CountAsync(cancellationToken);
        var pendingRequests = await requestsQuery.CountAsync(r => r.Status == RequestStatus.Pending, cancellationToken);
        var acceptedRequests = await requestsQuery.CountAsync(r => r.Status == RequestStatus.Accepted, cancellationToken);
        var completedRequests = await requestsQuery.CountAsync(r => r.Status == RequestStatus.Completed, cancellationToken);

        var favProsCount = await _context.FavoriteProfessionals.CountAsync(f => f.CustomerId == customerId, cancellationToken);
        var unreadMsg = await _msgRepo.GetUnreadMessageCountAsync(customerId, cancellationToken);
        var unreadNotif = await _notifRepo.GetUnreadCountAsync(customerId, cancellationToken);

        var recentRequests = await requestsQuery
            .Include(r => r.ProfessionalProfile).ThenInclude(p => p!.User)
            .Include(r => r.Advertisement)
            .OrderByDescending(r => r.CreatedAt)
            .Take(5)
            .Select(r => new ServiceRequestDto
            {
                Id = r.Id,
                RequestNumber = r.RequestNumber,
                CustomerId = r.CustomerId,
                CustomerName = user.FullName,
                ProfessionalProfileId = r.ProfessionalProfileId,
                ProfessionalUserId = r.ProfessionalProfile != null ? r.ProfessionalProfile.UserId : Guid.Empty,
                ProfessionalName = r.ProfessionalProfile != null && r.ProfessionalProfile.User != null ? r.ProfessionalProfile.User.FullName : string.Empty,
                ProfessionalAvatarUrl = r.ProfessionalProfile != null && r.ProfessionalProfile.User != null ? r.ProfessionalProfile.User.AvatarUrl : null,
                Title = r.Title,
                Description = r.Description,
                Budget = r.Budget,
                Status = r.Status,
                CreatedAt = r.CreatedAt
            }).ToListAsync(cancellationToken);

        var recentNotifs = await _context.Notifications
            .Where(n => n.UserId == customerId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(5)
            .Select(n => new NotificationDto
            {
                Id = n.Id,
                UserId = n.UserId,
                Title = n.Title,
                Message = n.Message,
                Type = n.Type,
                ReferenceId = n.ReferenceId,
                ReferenceType = n.ReferenceType,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt
            }).ToListAsync(cancellationToken);

        return new CustomerDashboardDto
        {
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            AvatarUrl = user.AvatarUrl,
            TotalRequests = totalRequests,
            PendingRequests = pendingRequests,
            AcceptedRequests = acceptedRequests,
            CompletedRequests = completedRequests,
            FavoriteProfessionalsCount = favProsCount,
            UnreadMessagesCount = unreadMsg,
            UnreadNotificationsCount = unreadNotif,
            RecentRequests = recentRequests,
            RecentNotifications = recentNotifs
        };
    }

    public async Task<ProfessionalDashboardDto> GetProfessionalDashboardAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.ProfessionalProfile)
                .ThenInclude(p => p!.Skills)
            .Include(u => u.ProfessionalProfile)
                .ThenInclude(p => p!.PortfolioItems)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null)
            throw new NotFoundException(nameof(ApplicationUser), userId);

        var pro = user.ProfessionalProfile;
        if (pro == null)
            throw new BadRequestException("User does not have an active professional profile.");

        var adsQuery = _context.Advertisements.Where(a => a.ProfessionalProfileId == pro.Id);
        var totalAds = await adsQuery.CountAsync(cancellationToken);
        var publishedAds = await adsQuery.CountAsync(a => a.Status == AdvertisementStatus.Published, cancellationToken);
        var pendingAds = await adsQuery.CountAsync(a => a.Status == AdvertisementStatus.PendingReview, cancellationToken);

        var reqQuery = _context.ServiceRequests.Where(r => r.ProfessionalProfileId == pro.Id);
        var pendingReq = await reqQuery.CountAsync(r => r.Status == RequestStatus.Pending, cancellationToken);
        var acceptedReq = await reqQuery.CountAsync(r => r.Status == RequestStatus.Accepted, cancellationToken);

        var unreadMsg = await _msgRepo.GetUnreadMessageCountAsync(userId, cancellationToken);

        // Calculate profile completion percentage
        int completionScore = 0;
        if (!string.IsNullOrWhiteSpace(user.FullName)) completionScore += 15;
        if (!string.IsNullOrWhiteSpace(user.AvatarUrl)) completionScore += 15;
        if (!string.IsNullOrWhiteSpace(pro.ProfessionalHeadline)) completionScore += 15;
        if (!string.IsNullOrWhiteSpace(pro.Biography) || !string.IsNullOrWhiteSpace(pro.ProfessionalDescription)) completionScore += 15;
        if (pro.Skills.Count > 0) completionScore += 20;
        if (pro.PortfolioItems.Count > 0) completionScore += 20;

        var recentIncoming = await reqQuery
            .Include(r => r.Customer)
            .OrderByDescending(r => r.CreatedAt)
            .Take(5)
            .Select(r => new ServiceRequestDto
            {
                Id = r.Id,
                RequestNumber = r.RequestNumber,
                CustomerId = r.CustomerId,
                CustomerName = r.Customer != null ? r.Customer.FullName : string.Empty,
                CustomerAvatarUrl = r.Customer != null ? r.Customer.AvatarUrl : null,
                ProfessionalProfileId = pro.Id,
                Title = r.Title,
                Description = r.Description,
                Budget = r.Budget,
                Status = r.Status,
                CreatedAt = r.CreatedAt
            }).ToListAsync(cancellationToken);

        var recentNotifs = await _context.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(5)
            .Select(n => new NotificationDto
            {
                Id = n.Id,
                UserId = n.UserId,
                Title = n.Title,
                Message = n.Message,
                Type = n.Type,
                ReferenceId = n.ReferenceId,
                ReferenceType = n.ReferenceType,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt
            }).ToListAsync(cancellationToken);

        return new ProfessionalDashboardDto
        {
            FullName = user.FullName,
            ProfessionalHeadline = pro.ProfessionalHeadline,
            AvatarUrl = user.AvatarUrl,
            VerificationStatus = pro.VerificationStatus,
            ProfileCompletionPercentage = completionScore,
            TotalAdvertisements = totalAds,
            PublishedAdvertisements = publishedAds,
            PendingAdvertisements = pendingAds,
            PendingRequests = pendingReq,
            AcceptedRequests = acceptedReq,
            CompletedJobs = pro.CompletedJobs,
            AverageRating = pro.AverageRating,
            TotalReviews = pro.TotalReviews,
            UnreadMessagesCount = unreadMsg,
            RecentIncomingRequests = recentIncoming,
            RecentNotifications = recentNotifs
        };
    }

    public async Task<OperatorDashboardDto> GetOperatorDashboardAsync(Guid? operatorId = null, CancellationToken cancellationToken = default)
    {
        var assignedTicketsQuery = _context.SupportTickets.Where(t => t.AssignedOperatorId != null && t.Status != TicketStatus.Closed);
        var openTicketsQuery = _context.SupportTickets.Where(t => t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress);

        if (operatorId.HasValue && operatorId.Value != Guid.Empty)
        {
            assignedTicketsQuery = assignedTicketsQuery.Where(t => t.AssignedOperatorId == operatorId.Value);
            openTicketsQuery = openTicketsQuery.Where(t => t.AssignedOperatorId == operatorId.Value || t.AssignedOperatorId == null);
        }

        var assignedTickets = await assignedTicketsQuery.CountAsync(cancellationToken);
        var openTickets = await openTicketsQuery.CountAsync(cancellationToken);
        var pendingReports = await _context.Reports.CountAsync(r => r.Status == ReportStatus.Pending, cancellationToken);
        var resolvedTickets = await _context.SupportTickets.CountAsync(t => (operatorId.HasValue ? t.AssignedOperatorId == operatorId.Value : true) && (t.Status == TicketStatus.Resolved || t.Status == TicketStatus.Closed), cancellationToken);
        var totalModeratedReports = await _context.Reports.CountAsync(r => r.Status == ReportStatus.Resolved || r.Status == ReportStatus.Rejected, cancellationToken);

        return new OperatorDashboardDto
        {
            AssignedTicketsCount = assignedTickets,
            OpenTicketsCount = openTickets,
            PendingReportsCount = pendingReports,
            ResolvedTicketsCount = resolvedTickets,
            TotalModeratedReportsCount = totalModeratedReports
        };
    }

    public async Task<AdminDashboardDto> GetAdminDashboardAsync(CancellationToken cancellationToken = default)
    {
        var totalUsers = await _context.Users.CountAsync(cancellationToken);
        var totalCustomers = await _context.Users.CountAsync(u => u.AccountType == UserRole.Customer, cancellationToken);
        var totalPros = await _context.Users.CountAsync(u => u.AccountType == UserRole.Professional, cancellationToken);
        var totalOps = await _context.Users.CountAsync(u => u.AccountType == UserRole.Operator, cancellationToken);
        var activeUsers = await _context.Users.CountAsync(u => u.IsActive, cancellationToken);

        var startOfMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var newRegs = await _context.Users.CountAsync(u => u.CreatedAt >= startOfMonth, cancellationToken);

        var totalAds = await _context.Advertisements.CountAsync(cancellationToken);
        var pubAds = await _context.Advertisements.CountAsync(a => a.Status == AdvertisementStatus.Published, cancellationToken);

        var totalRequests = await _context.ServiceRequests.CountAsync(cancellationToken);
        var completedRequests = await _context.ServiceRequests.CountAsync(r => r.Status == RequestStatus.Completed, cancellationToken);

        var pendingReports = await _context.Reports.CountAsync(r => r.Status == ReportStatus.Pending, cancellationToken);
        var pendingVerifs = await _context.ProfessionalVerifications.CountAsync(v => v.Status == VerificationStatus.Pending, cancellationToken);
        var openTickets = await _context.SupportTickets.CountAsync(t => t.Status == TicketStatus.Open || t.Status == TicketStatus.InProgress, cancellationToken);

        return new AdminDashboardDto
        {
            TotalUsers = totalUsers,
            TotalCustomers = totalCustomers,
            TotalProfessionals = totalPros,
            TotalOperators = totalOps,
            ActiveUsers = activeUsers,
            NewRegistrationsThisMonth = newRegs,
            TotalAdvertisements = totalAds,
            PublishedAdvertisements = pubAds,
            TotalServiceRequests = totalRequests,
            CompletedRequests = completedRequests,
            PendingReports = pendingReports,
            PendingVerificationRequests = pendingVerifs,
            OpenSupportTickets = openTickets
        };
    }
}

public class AdminService : IAdminService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly ApplicationDbContext _context;
    private readonly IUserRepository _userRepo;
    private readonly IProfessionalVerificationRepository _verifRepo;
    private readonly IAuditLogRepository _auditRepo;
    private readonly IAuditLogService _auditLogService;

    public AdminService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        ApplicationDbContext context,
        IUserRepository userRepo,
        IProfessionalVerificationRepository verifRepo,
        IAuditLogRepository auditRepo,
        IAuditLogService auditLogService)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _context = context;
        _userRepo = userRepo;
        _verifRepo = verifRepo;
        _auditRepo = auditRepo;
        _auditLogService = auditLogService;
    }

    public async Task<PagedResult<AdminUserDto>> GetUsersAsync(string? searchTerm, UserRole? role, bool? isActive, PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        var (items, total) = await _userRepo.GetPagedUsersAsync(searchTerm, role, isActive, pagination.PageNumber, pagination.PageSize, cancellationToken);

        var dtos = items.Select(u => new AdminUserDto
        {
            Id = u.Id,
            FullName = u.FullName,
            Email = u.Email ?? string.Empty,
            PhoneNumber = u.PhoneNumber,
            Role = u.AccountType,
            IsActive = u.IsActive,
            EmailConfirmed = u.EmailConfirmed,
            CreatedAt = u.CreatedAt
        }).ToList();

        return new PagedResult<AdminUserDto>(dtos, total, pagination.PageNumber, pagination.PageSize);
    }

    public async Task UpdateUserRoleAsync(Guid targetUserId, UpdateUserRoleRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(targetUserId.ToString());
        if (user == null)
            throw new NotFoundException(nameof(ApplicationUser), targetUserId);

        var oldRole = user.AccountType;
        user.AccountType = request.NewRole;

        // Sync Identity roles
        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);

        var newRoleName = request.NewRole.ToString();
        if (!await _roleManager.RoleExistsAsync(newRoleName))
        {
            await _roleManager.CreateAsync(new ApplicationRole(newRoleName));
        }
        await _userManager.AddToRoleAsync(user, newRoleName);

        // If newly professional, ensure ProfessionalProfile exists
        if (request.NewRole == UserRole.Professional)
        {
            var pro = await _context.ProfessionalProfiles.FirstOrDefaultAsync(p => p.UserId == targetUserId, cancellationToken);
            if (pro == null)
            {
                _context.ProfessionalProfiles.Add(new ProfessionalProfile
                {
                    UserId = targetUserId,
                    ProfessionalHeadline = "Professional",
                    VerificationStatus = VerificationStatus.Unverified
                });
            }
        }

        // Update UserProfile
        var profile = await _context.UserProfiles.FirstOrDefaultAsync(p => p.UserId == targetUserId, cancellationToken);
        if (profile != null)
        {
            profile.AccountType = request.NewRole;
        }

        await _context.SaveChangesAsync(cancellationToken);
        await _auditLogService.LogAsync(targetUserId, user.Email, "UpdateUserRole", nameof(ApplicationUser), targetUserId.ToString(), $"Changed role from {oldRole} to {request.NewRole}");
    }

    public async Task UpdateUserStatusAsync(Guid targetUserId, UpdateUserStatusRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(targetUserId.ToString());
        if (user == null)
            throw new NotFoundException(nameof(ApplicationUser), targetUserId);

        user.IsActive = request.IsActive;
        var profile = await _context.UserProfiles.FirstOrDefaultAsync(p => p.UserId == targetUserId, cancellationToken);
        if (profile != null)
        {
            profile.IsActive = request.IsActive;
        }

        await _context.SaveChangesAsync(cancellationToken);
        await _auditLogService.LogAsync(targetUserId, user.Email, "UpdateUserStatus", nameof(ApplicationUser), targetUserId.ToString(), $"Active status set to {request.IsActive}");
    }

    public async Task<PagedResult<ProfessionalVerificationDto>> GetVerificationsAsync(VerificationStatus? status, PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        var (items, total) = await _verifRepo.GetPagedVerificationsAsync(status, pagination.PageNumber, pagination.PageSize, cancellationToken);

        var dtos = items.Select(v => new ProfessionalVerificationDto
        {
            Id = v.Id,
            ProfessionalProfileId = v.ProfessionalProfileId,
            ProfessionalName = v.ProfessionalProfile?.User?.FullName ?? string.Empty,
            DocumentType = v.DocumentType,
            DocumentUrl = v.DocumentUrl,
            Status = v.Status,
            ReviewNotes = v.ReviewNotes,
            ReviewedByUserId = v.ReviewedByUserId,
            SubmittedAt = v.SubmittedAt,
            ReviewedAt = v.ReviewedAt
        }).ToList();

        return new PagedResult<ProfessionalVerificationDto>(dtos, total, pagination.PageNumber, pagination.PageSize);
    }

    public async Task<ProfessionalVerificationDto> ReviewVerificationAsync(Guid adminId, Guid verificationId, ReviewVerificationRequest request, CancellationToken cancellationToken = default)
    {
        var verif = await _context.ProfessionalVerifications
            .Include(v => v.ProfessionalProfile).ThenInclude(p => p!.User)
            .FirstOrDefaultAsync(v => v.Id == verificationId, cancellationToken);

        if (verif == null)
            throw new NotFoundException(nameof(ProfessionalVerification), verificationId);

        verif.Status = request.Status;
        verif.ReviewNotes = request.ReviewNotes;
        verif.ReviewedByUserId = adminId;
        verif.ReviewedAt = DateTime.UtcNow;

        if (verif.ProfessionalProfile != null)
        {
            verif.ProfessionalProfile.VerificationStatus = request.Status;
        }

        await _context.SaveChangesAsync(cancellationToken);
        await _auditLogService.LogAsync(adminId, null, "ReviewVerification", nameof(ProfessionalVerification), verificationId.ToString(), $"Verification status set to {request.Status}");

        return new ProfessionalVerificationDto
        {
            Id = verif.Id,
            ProfessionalProfileId = verif.ProfessionalProfileId,
            ProfessionalName = verif.ProfessionalProfile?.User?.FullName ?? string.Empty,
            DocumentType = verif.DocumentType,
            DocumentUrl = verif.DocumentUrl,
            Status = verif.Status,
            ReviewNotes = verif.ReviewNotes,
            ReviewedByUserId = verif.ReviewedByUserId,
            SubmittedAt = verif.SubmittedAt,
            ReviewedAt = verif.ReviewedAt
        };
    }

    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(Guid? userId, string? entityName, PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        var (items, total) = await _auditRepo.GetPagedLogsAsync(userId, entityName, pagination.PageNumber, pagination.PageSize, cancellationToken);

        var dtos = items.Select(a => new AuditLogDto
        {
            Id = a.Id,
            UserId = a.UserId,
            UserEmail = a.UserEmail,
            Action = a.Action,
            EntityName = a.EntityName,
            EntityId = a.EntityId,
            Changes = a.Changes,
            IpAddress = a.IpAddress,
            Timestamp = a.Timestamp
        }).ToList();

        return new PagedResult<AuditLogDto>(dtos, total, pagination.PageNumber, pagination.PageSize);
    }

    public async Task<List<PlatformSettingDto>> GetSettingsAsync(CancellationToken cancellationToken = default)
    {
        var list = await _context.PlatformSettings.OrderBy(s => s.Key).ToListAsync(cancellationToken);
        return list.Select(s => new PlatformSettingDto
        {
            Id = s.Id,
            Key = s.Key,
            Value = s.Value,
            Description = s.Description,
            UpdatedAt = s.UpdatedAt ?? s.CreatedAt
        }).ToList();
    }

    public async Task<PlatformSettingDto> UpdateSettingAsync(string key, UpdatePlatformSettingRequest request, CancellationToken cancellationToken = default)
    {
        var setting = await _context.PlatformSettings.FirstOrDefaultAsync(s => s.Key == key, cancellationToken);
        if (setting == null)
        {
            setting = new PlatformSetting
            {
                Key = key,
                Value = request.Value,
                Description = request.Description,
                UpdatedAt = DateTime.UtcNow
            };
            _context.PlatformSettings.Add(setting);
        }
        else
        {
            setting.Value = request.Value;
            if (request.Description != null) setting.Description = request.Description;
            setting.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return new PlatformSettingDto
        {
            Id = setting.Id,
            Key = setting.Key,
            Value = setting.Value,
            Description = setting.Description,
            UpdatedAt = setting.UpdatedAt ?? setting.CreatedAt
        };
    }
}
