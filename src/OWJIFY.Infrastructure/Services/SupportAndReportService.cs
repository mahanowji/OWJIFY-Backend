using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OWJIFY.Application.Common;
using OWJIFY.Application.Common.Exceptions;
using OWJIFY.Application.DTOs.Reports;
using OWJIFY.Application.DTOs.Support;
using OWJIFY.Application.Interfaces.Repositories;
using OWJIFY.Application.Interfaces.Services;
using OWJIFY.Domain.Entities;
using OWJIFY.Domain.Enums;
using OWJIFY.Infrastructure.Data;

namespace OWJIFY.Infrastructure.Services;

public class SupportTicketService : ISupportTicketService
{
    private readonly ISupportTicketRepository _ticketRepo;
    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly IAuditLogService _auditLogService;

    public SupportTicketService(
        ISupportTicketRepository ticketRepo,
        ApplicationDbContext context,
        INotificationService notificationService,
        IAuditLogService auditLogService)
    {
        _ticketRepo = ticketRepo;
        _context = context;
        _notificationService = notificationService;
        _auditLogService = auditLogService;
    }

    public async Task<SupportTicketDto> CreateTicketAsync(Guid userId, CreateSupportTicketRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users.FindAsync(new object[] { userId }, cancellationToken);
        if (user == null)
            throw new NotFoundException(nameof(ApplicationUser), userId);

        var ticketNumber = $"TCK-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";

        var ticket = new SupportTicket
        {
            TicketNumber = ticketNumber,
            UserId = userId,
            Subject = request.Subject.Trim(),
            Priority = request.Priority,
            Status = TicketStatus.Open,
            CreatedAt = DateTime.UtcNow
        };

        ticket.Messages.Add(new SupportTicketMessage
        {
            SenderId = userId,
            Content = request.InitialMessage.Trim(),
            IsStaffReply = false,
            AttachmentUrl = request.AttachmentUrl,
            CreatedAt = DateTime.UtcNow
        });

        await _ticketRepo.AddAsync(ticket, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(userId, user.Email, "CreateSupportTicket", nameof(SupportTicket), ticket.Id.ToString());

        return await GetTicketByIdAsync(userId, ticket.Id, cancellationToken);
    }

    public async Task<PagedResult<SupportTicketDto>> GetUserTicketsAsync(Guid userId, TicketFilterParams filter, CancellationToken cancellationToken = default)
    {
        var (items, total) = await _ticketRepo.GetUserTicketsAsync(userId, filter.Status, filter.PageNumber, filter.PageSize, cancellationToken);
        var dtos = items.Select(MapToDto).ToList();
        return new PagedResult<SupportTicketDto>(dtos, total, filter.PageNumber, filter.PageSize);
    }

    public async Task<PagedResult<SupportTicketDto>> GetAllTicketsAsync(TicketFilterParams filter, CancellationToken cancellationToken = default)
    {
        var (items, total) = await _ticketRepo.GetAllTicketsAsync(filter.Status, filter.Priority, filter.AssignedOperatorId, filter.PageNumber, filter.PageSize, cancellationToken);
        var dtos = items.Select(MapToDto).ToList();
        return new PagedResult<SupportTicketDto>(dtos, total, filter.PageNumber, filter.PageSize);
    }

    public async Task<PagedResult<SupportTicketDto>> GetOperatorTicketsAsync(Guid operatorId, TicketFilterParams filter, CancellationToken cancellationToken = default)
    {
        var query = _context.SupportTickets
            .Include(t => t.User)
            .Include(t => t.AssignedOperator)
            .Where(t => t.AssignedOperatorId == operatorId || t.AssignedOperatorId == null);

        if (filter.Status.HasValue)
        {
            query = query.Where(t => t.Status == filter.Status.Value);
        }

        if (filter.Priority.HasValue)
        {
            query = query.Where(t => t.Priority == filter.Priority.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var pageNumber = filter.PageNumber < 1 ? 1 : filter.PageNumber;
        var pageSize = filter.PageSize < 1 ? 10 : filter.PageSize;

        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var dtos = items.Select(MapToDto).ToList();
        return new PagedResult<SupportTicketDto>(dtos, total, pageNumber, pageSize);
    }

    public async Task<SupportTicketDto> GetTicketByIdAsync(Guid userId, Guid ticketId, CancellationToken cancellationToken = default)
    {
        var t = await _ticketRepo.GetDetailedByIdAsync(ticketId, cancellationToken);
        if (t == null)
            throw new NotFoundException(nameof(SupportTicket), ticketId);

        var isOwner = t.UserId == userId;
        var isAdmin = await _context.UserRoles.AnyAsync(ur => ur.UserId == userId && _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == UserRole.Admin.ToString()), cancellationToken);
        var isAssignedOperator = t.AssignedOperatorId == userId;
        var isUnassigned = t.AssignedOperatorId == null;

        if (!isOwner && !isAdmin && !isAssignedOperator && !isUnassigned)
            throw new ForbiddenException("You are not authorized to view this support ticket.");

        return MapToDto(t);
    }

    public async Task<SupportTicketMessageDto> AddMessageAsync(Guid userId, Guid ticketId, AddTicketMessageRequest request, CancellationToken cancellationToken = default)
    {
        var ticket = await _context.SupportTickets
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

        if (ticket == null)
            throw new NotFoundException(nameof(SupportTicket), ticketId);

        var isOwner = ticket.UserId == userId;
        var isAdmin = await _context.UserRoles.AnyAsync(ur => ur.UserId == userId && _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == UserRole.Admin.ToString()), cancellationToken);
        var isAssignedOperator = ticket.AssignedOperatorId == userId;
        var isUnassigned = ticket.AssignedOperatorId == null;

        if (!isOwner && !isAdmin && !isAssignedOperator && !isUnassigned)
            throw new ForbiddenException("You are not authorized to respond to this ticket.");

        var isStaff = isAdmin || isAssignedOperator || isUnassigned;
        var sender = await _context.Users.FindAsync(new object[] { userId }, cancellationToken);

        var msg = new SupportTicketMessage
        {
            TicketId = ticketId,
            SenderId = userId,
            Content = request.Content.Trim(),
            IsStaffReply = isStaff && !isOwner,
            AttachmentUrl = request.AttachmentUrl,
            CreatedAt = DateTime.UtcNow
        };

        _context.SupportTicketMessages.Add(msg);

        if (isStaff && !isOwner)
        {
            ticket.Status = TicketStatus.WaitingForUser;
            await _notificationService.CreateNotificationAsync(
                ticket.UserId,
                "New Support Reply",
                $"Support staff replied to ticket #{ticket.TicketNumber}.",
                NotificationType.Ticket,
                ticket.Id.ToString(),
                nameof(SupportTicket),
                cancellationToken);
        }
        else
        {
            ticket.Status = TicketStatus.InProgress;
        }

        ticket.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return new SupportTicketMessageDto
        {
            Id = msg.Id,
            TicketId = msg.TicketId,
            SenderId = msg.SenderId,
            SenderName = sender?.FullName ?? string.Empty,
            Content = msg.Content,
            IsStaffReply = msg.IsStaffReply,
            AttachmentUrl = msg.AttachmentUrl,
            CreatedAt = msg.CreatedAt
        };
    }

    public async Task<SupportTicketDto> UpdateTicketStatusAsync(Guid userId, Guid ticketId, UpdateTicketStatusRequest request, CancellationToken cancellationToken = default)
    {
        var ticket = await _context.SupportTickets.FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);
        if (ticket == null)
            throw new NotFoundException(nameof(SupportTicket), ticketId);

        var isOwner = ticket.UserId == userId;
        var isAdmin = await _context.UserRoles.AnyAsync(ur => ur.UserId == userId && _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == UserRole.Admin.ToString()), cancellationToken);
        var isAssignedOperator = ticket.AssignedOperatorId == userId;
        var isUnassigned = ticket.AssignedOperatorId == null;

        if (!isOwner && !isAdmin && !isAssignedOperator && !isUnassigned)
            throw new ForbiddenException("You cannot update the status of this ticket.");

        if (isOwner && request.Status != TicketStatus.Closed && request.Status != TicketStatus.Open)
            throw new ForbiddenException("Users can only close or reopen their tickets.");

        ticket.Status = request.Status;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return await GetTicketByIdAsync(userId, ticketId, cancellationToken);
    }

    public async Task<SupportTicketDto> AssignTicketAsync(Guid ticketId, AssignTicketRequest request, CancellationToken cancellationToken = default)
    {
        var ticket = await _context.SupportTickets.FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);
        if (ticket == null)
            throw new NotFoundException(nameof(SupportTicket), ticketId);

        if (request.OperatorId == Guid.Empty)
        {
            return await UnassignTicketAsync(ticketId, cancellationToken);
        }

        var op = await _context.Users.FindAsync(new object[] { request.OperatorId }, cancellationToken);
        if (op == null)
            throw new NotFoundException(nameof(ApplicationUser), request.OperatorId);

        ticket.AssignedOperatorId = request.OperatorId;
        ticket.Status = TicketStatus.InProgress;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        await _notificationService.CreateNotificationAsync(
            request.OperatorId,
            "Ticket Assigned",
            $"Ticket #{ticket.TicketNumber} has been assigned to you.",
            NotificationType.Ticket,
            ticket.Id.ToString(),
            nameof(SupportTicket),
            cancellationToken);

        return await GetTicketByIdAsync(ticket.UserId, ticketId, cancellationToken);
    }

    public async Task<SupportTicketDto> UnassignTicketAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        var ticket = await _context.SupportTickets.FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);
        if (ticket == null)
            throw new NotFoundException(nameof(SupportTicket), ticketId);

        ticket.AssignedOperatorId = null;
        ticket.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(null, null, "UnassignTicket", nameof(SupportTicket), ticketId.ToString(), "Ticket assignment removed");

        return await GetTicketByIdAsync(ticket.UserId, ticketId, cancellationToken);
    }

    public async Task DeleteMessageAsync(Guid userId, Guid ticketId, Guid messageId, CancellationToken cancellationToken = default)
    {
        var ticket = await _context.SupportTickets.FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);
        if (ticket == null)
            throw new NotFoundException(nameof(SupportTicket), ticketId);

        var msg = await _context.SupportTicketMessages.FirstOrDefaultAsync(m => m.Id == messageId && m.TicketId == ticketId, cancellationToken);
        if (msg == null)
            throw new NotFoundException(nameof(SupportTicketMessage), messageId);

        var isStaff = await _context.UserRoles.AnyAsync(ur => ur.UserId == userId && _context.Roles.Any(r => r.Id == ur.RoleId && (r.Name == UserRole.Admin.ToString() || r.Name == UserRole.Operator.ToString())), cancellationToken);
        var isSender = msg.SenderId == userId;

        if (!isStaff && !isSender)
            throw new ForbiddenException("You are not authorized to delete this message.");

        _context.SupportTicketMessages.Remove(msg);
        ticket.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(userId, null, "DeleteTicketMessage", nameof(SupportTicketMessage), messageId.ToString(), $"Deleted message in ticket #{ticket.TicketNumber}");
    }

    private static SupportTicketDto MapToDto(SupportTicket t)
    {
        return new SupportTicketDto
        {
            Id = t.Id,
            TicketNumber = t.TicketNumber,
            UserId = t.UserId,
            UserName = t.User?.FullName ?? string.Empty,
            UserEmail = t.User?.Email ?? string.Empty,
            Subject = t.Subject,
            Priority = t.Priority,
            Status = t.Status,
            AssignedOperatorId = t.AssignedOperatorId,
            AssignedOperatorName = t.AssignedOperator?.FullName,
            CreatedAt = t.CreatedAt,
            UpdatedAt = t.UpdatedAt,
            Messages = t.Messages.OrderBy(m => m.CreatedAt).Select(m => new SupportTicketMessageDto
            {
                Id = m.Id,
                TicketId = m.TicketId,
                SenderId = m.SenderId,
                SenderName = m.Sender?.FullName ?? string.Empty,
                Content = m.Content,
                IsStaffReply = m.IsStaffReply,
                AttachmentUrl = m.AttachmentUrl,
                CreatedAt = m.CreatedAt
            }).ToList()
        };
    }
}

public class ReportService : IReportService
{
    private readonly IReportRepository _reportRepo;
    private readonly ApplicationDbContext _context;
    private readonly IAuditLogService _auditLogService;
    private readonly INotificationService _notificationService;

    public ReportService(
        IReportRepository reportRepo,
        ApplicationDbContext context,
        IAuditLogService auditLogService,
        INotificationService notificationService)
    {
        _reportRepo = reportRepo;
        _context = context;
        _auditLogService = auditLogService;
        _notificationService = notificationService;
    }

    public async Task<ReportDto> CreateReportAsync(Guid reporterId, CreateReportRequest request, CancellationToken cancellationToken = default)
    {
        var reporter = await _context.Users.FindAsync(new object[] { reporterId }, cancellationToken);

        var report = new Report
        {
            ReporterId = reporterId,
            TargetType = request.TargetType,
            TargetId = request.TargetId.Trim(),
            Reason = request.Reason.Trim(),
            Details = request.Details.Trim(),
            Status = ReportStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _reportRepo.AddAsync(report, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(reporterId, reporter?.Email, "CreateReport", nameof(Report), report.Id.ToString(), $"Reported {request.TargetType} ({request.TargetId})");

        var dto = MapToDto(report);
        await EnrichReportDtosAsync(new List<ReportDto> { dto }, cancellationToken);
        return dto;
    }

    public async Task<PagedResult<ReportDto>> GetUserReportsAsync(Guid reporterId, PaginationParams pagination, CancellationToken cancellationToken = default)
    {
        var query = _context.Reports
            .Include(r => r.Reporter)
            .Include(r => r.AssignedToUser)
            .Where(r => r.ReporterId == reporterId)
            .OrderByDescending(r => r.CreatedAt);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pagination.PageNumber - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .ToListAsync(cancellationToken);

        var dtos = items.Select(MapToDto).ToList();
        await EnrichReportDtosAsync(dtos, cancellationToken);
        return new PagedResult<ReportDto>(dtos, total, pagination.PageNumber, pagination.PageSize);
    }

    public async Task<PagedResult<ReportDto>> GetAllReportsAsync(ReportFilterParams filter, CancellationToken cancellationToken = default)
    {
        var (items, total) = await _reportRepo.GetReportsAsync(filter.Status, filter.TargetType, filter.AssignedToUserId, filter.PageNumber, filter.PageSize, cancellationToken);
        var dtos = items.Select(MapToDto).ToList();
        await EnrichReportDtosAsync(dtos, cancellationToken);
        return new PagedResult<ReportDto>(dtos, total, filter.PageNumber, filter.PageSize);
    }

    public async Task<ReportDto> GetReportByIdAsync(Guid reportId, CancellationToken cancellationToken = default)
    {
        var r = await _reportRepo.GetDetailedByIdAsync(reportId, cancellationToken);
        if (r == null)
            throw new NotFoundException(nameof(Report), reportId);

        var dto = MapToDto(r);
        await EnrichReportDtosAsync(new List<ReportDto> { dto }, cancellationToken);
        return dto;
    }

    public async Task<ReportDto> UpdateReportStatusAsync(Guid moderatorId, Guid reportId, UpdateReportStatusRequest request, CancellationToken cancellationToken = default)
    {
        var r = await _context.Reports
            .Include(x => x.Reporter)
            .Include(x => x.AssignedToUser)
            .FirstOrDefaultAsync(x => x.Id == reportId, cancellationToken);
        if (r == null)
            throw new NotFoundException(nameof(Report), reportId);

        r.Status = request.Status;
        r.ModeratorNotes = request.ModeratorNotes;
        r.AssignedToUserId = moderatorId;
        if (request.Status == ReportStatus.Resolved || request.Status == ReportStatus.Rejected)
        {
            r.ResolvedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);
        if (r.AssignedToUser == null || r.AssignedToUser.Id != moderatorId)
        {
            await _context.Entry(r).Reference(x => x.AssignedToUser).LoadAsync(cancellationToken);
        }
        await _auditLogService.LogAsync(moderatorId, r.AssignedToUser?.Email, "UpdateReportStatus", nameof(Report), reportId.ToString(), $"Status set to {request.Status}");

        try
        {
            await _notificationService.CreateNotificationAsync(
                r.ReporterId,
                "Violation Report Update",
                $"Your violation report was updated to {r.Status}." + (!string.IsNullOrWhiteSpace(r.ModeratorNotes) ? $" Moderator response: {r.ModeratorNotes}" : ""),
                NotificationType.ServiceRequest,
                r.Id.ToString(),
                nameof(Report),
                cancellationToken);
        }
        catch
        {
            // Best effort
        }

        var resDto = MapToDto(r);
        await EnrichReportDtosAsync(new List<ReportDto> { resDto }, cancellationToken);
        return resDto;
    }

    private async Task EnrichReportDtosAsync(List<ReportDto> dtos, CancellationToken cancellationToken)
    {
        if (dtos == null || dtos.Count == 0) return;

        try
        {
            var adIds = dtos
                .Where(d => (d.TargetType == ReportTargetType.Advertisement || (int)d.TargetType == 1) && Guid.TryParse(d.TargetId, out _))
                .Select(d => Guid.Parse(d.TargetId))
                .Distinct()
                .ToList();

            if (adIds.Count > 0)
            {
                var ads = await _context.Advertisements
                    .Include(a => a.Images)
                    .Include(a => a.ProfessionalProfile)
                        .ThenInclude(p => p!.User)
                    .Where(a => adIds.Contains(a.Id))
                    .ToDictionaryAsync(a => a.Id, cancellationToken);

                foreach (var dto in dtos.Where(d => (d.TargetType == ReportTargetType.Advertisement || (int)d.TargetType == 1) && Guid.TryParse(d.TargetId, out _)))
                {
                    if (ads.TryGetValue(Guid.Parse(dto.TargetId), out var ad))
                    {
                        dto.TargetTitle = ad.Title;
                        dto.TargetSnippet = ad.Description;
                        dto.TargetImageUrl = ad.Images.FirstOrDefault(i => i.IsPrimary)?.ImageUrl ?? ad.Images.FirstOrDefault()?.ImageUrl;
                        dto.TargetOwnerName = ad.ProfessionalProfile?.User?.FullName;
                    }
                }
            }

            var userIds = dtos
                .Where(d => (d.TargetType == ReportTargetType.User || (int)d.TargetType == 2) && Guid.TryParse(d.TargetId, out _))
                .Select(d => Guid.Parse(d.TargetId))
                .Distinct()
                .ToList();

            if (userIds.Count > 0)
            {
                var users = await _context.Users
                    .Where(u => userIds.Contains(u.Id))
                    .ToDictionaryAsync(u => u.Id, cancellationToken);

                foreach (var dto in dtos.Where(d => (d.TargetType == ReportTargetType.User || (int)d.TargetType == 2) && Guid.TryParse(d.TargetId, out _)))
                {
                    if (users.TryGetValue(Guid.Parse(dto.TargetId), out var u))
                    {
                        dto.TargetTitle = u.FullName;
                        dto.TargetSnippet = u.Email;
                        dto.TargetImageUrl = u.AvatarUrl;
                        dto.TargetOwnerName = u.FullName;
                    }
                }
            }
        }
        catch
        {
            // Best effort enrichment
        }
    }

    private static ReportDto MapToDto(Report r)
    {
        return new ReportDto
        {
            Id = r.Id,
            ReporterId = r.ReporterId,
            ReporterName = r.Reporter?.FullName ?? string.Empty,
            TargetType = r.TargetType,
            TargetId = r.TargetId,
            Reason = r.Reason,
            Details = r.Details,
            Status = r.Status,
            ModeratorNotes = r.ModeratorNotes,
            AssignedToUserId = r.AssignedToUserId,
            AssignedToUserName = r.AssignedToUser?.FullName,
            CreatedAt = r.CreatedAt,
            ResolvedAt = r.ResolvedAt
        };
    }
}
