using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OWJIFY.Application.Interfaces.Repositories;
using OWJIFY.Domain.Entities;
using OWJIFY.Domain.Enums;
using OWJIFY.Infrastructure.Data;

namespace OWJIFY.Infrastructure.Repositories;

public class UserRepository : Repository<ApplicationUser>, IUserRepository
{
    public UserRepository(ApplicationDbContext context) : base(context) { }

    public async Task<ApplicationUser?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(u => u.Profile)
            .Include(u => u.ProfessionalProfile)
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
    }

    public async Task<ApplicationUser?> GetWithProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(u => u.Profile)
            .Include(u => u.ProfessionalProfile)
                .ThenInclude(p => p!.Skills)
                    .ThenInclude(ps => ps.Skill)
            .Include(u => u.ProfessionalProfile)
                .ThenInclude(p => p!.PortfolioItems)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
    }

    public async Task<(List<ApplicationUser> Items, int TotalCount)> GetPagedUsersAsync(
        string? searchTerm, UserRole? role, bool? isActive, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(u => u.FullName.ToLower().Contains(term) || (u.Email != null && u.Email.ToLower().Contains(term)));
        }

        if (role.HasValue)
        {
            query = query.Where(u => u.AccountType == role.Value);
        }

        if (isActive.HasValue)
        {
            query = query.Where(u => u.IsActive == isActive.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}

public class ProfessionalProfileRepository : Repository<ProfessionalProfile>, IProfessionalProfileRepository
{
    public ProfessionalProfileRepository(ApplicationDbContext context) : base(context) { }

    public async Task<ProfessionalProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(p => p.User)
            .Include(p => p.Skills)
                .ThenInclude(ps => ps.Skill)
            .Include(p => p.PortfolioItems)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
    }

    public async Task<ProfessionalProfile?> GetDetailedByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(p => p.User)
            .Include(p => p.Skills)
                .ThenInclude(ps => ps.Skill)
                    .ThenInclude(s => s!.Category)
            .Include(p => p.PortfolioItems)
            .Include(p => p.Advertisements.Where(a => a.Status == AdvertisementStatus.Published))
            .Include(p => p.Reviews)
                .ThenInclude(r => r.Customer)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<(List<ProfessionalProfile> Items, int TotalCount)> SearchProfessionalsAsync(
        string? searchTerm, Guid? categoryId, Guid? skillId, string? city, int? minExperience, double? minRating,
        string? sortBy, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .Include(p => p.User)
            .Include(p => p.Skills)
                .ThenInclude(ps => ps.Skill)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(p =>
                (p.User != null && p.User.FullName.ToLower().Contains(term)) ||
                (p.ProfessionalHeadline != null && p.ProfessionalHeadline.ToLower().Contains(term)) ||
                (p.ProfessionalDescription != null && p.ProfessionalDescription.ToLower().Contains(term)));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.Skills.Any(s => s.Skill != null && s.Skill.CategoryId == categoryId.Value));
        }

        if (skillId.HasValue)
        {
            query = query.Where(p => p.Skills.Any(s => s.SkillId == skillId.Value));
        }

        if (!string.IsNullOrWhiteSpace(city))
        {
            var cityTerm = city.Trim().ToLower();
            query = query.Where(p => p.Location != null && p.Location.ToLower().Contains(cityTerm));
        }

        if (minExperience.HasValue)
        {
            query = query.Where(p => p.ExperienceYears >= minExperience.Value);
        }

        if (minRating.HasValue)
        {
            query = query.Where(p => p.AverageRating >= minRating.Value);
        }

        query = sortBy?.ToLower() switch
        {
            "experience" => query.OrderByDescending(p => p.ExperienceYears),
            "jobs" => query.OrderByDescending(p => p.CompletedJobs),
            "newest" => query.OrderByDescending(p => p.CreatedAt),
            _ => query.OrderByDescending(p => p.AverageRating).ThenByDescending(p => p.TotalReviews)
        };

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<List<ProfessionalProfile>> GetFeaturedAsync(int count, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(p => p.User)
            .Include(p => p.Skills).ThenInclude(ps => ps.Skill)
            .Where(p => p.VerificationStatus == VerificationStatus.Verified || p.AverageRating >= 4.0)
            .OrderByDescending(p => p.AverageRating)
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ProfessionalProfile>> GetRecentlyJoinedAsync(int count, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(p => p.User)
            .Include(p => p.Skills).ThenInclude(ps => ps.Skill)
            .OrderByDescending(p => p.CreatedAt)
            .Take(count)
            .ToListAsync(cancellationToken);
    }
}

public class CategoryRepository : Repository<Category>, ICategoryRepository
{
    public CategoryRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Category?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(c => c.SubCategories)
            .Include(c => c.Skills)
            .FirstOrDefaultAsync(c => c.Slug == slug, cancellationToken);
    }

    public async Task<List<Category>> GetCategoriesWithSubCategoriesAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsQueryable();
        if (!includeInactive)
        {
            query = query.Where(c => c.IsActive && c.ParentCategoryId == null);
        }
        else
        {
            query = query.Where(c => c.ParentCategoryId == null);
        }

        return await query
            .Include(c => c.SubCategories)
            .Include(c => c.Skills)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync(cancellationToken);
    }
}

public class SkillRepository : Repository<Skill>, ISkillRepository
{
    public SkillRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Skill?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(s => s.Category)
            .FirstOrDefaultAsync(s => s.Slug == slug, cancellationToken);
    }

    public async Task<List<Skill>> GetByCategoryIdAsync(Guid categoryId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(s => s.CategoryId == categoryId && s.IsActive)
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Skill>> SearchSkillsAsync(string searchTerm, CancellationToken cancellationToken = default)
    {
        var term = searchTerm.Trim().ToLower();
        return await DbSet
            .Include(s => s.Category)
            .Where(s => s.IsActive && s.Name.ToLower().Contains(term))
            .Take(20)
            .ToListAsync(cancellationToken);
    }
}

public class AdvertisementRepository : Repository<Advertisement>, IAdvertisementRepository
{
    public AdvertisementRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Advertisement?> GetDetailedByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(a => a.Category)
            .Include(a => a.ProfessionalProfile)
                .ThenInclude(p => p!.User)
            .Include(a => a.Images.OrderBy(i => i.DisplayOrder))
            .Include(a => a.Skills)
                .ThenInclude(s => s.Skill)
            .Include(a => a.ServiceRequests)
                .ThenInclude(sr => sr.Review)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
    }

    public async Task<Advertisement?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(a => a.Category)
            .Include(a => a.ProfessionalProfile)
                .ThenInclude(p => p!.User)
            .Include(a => a.Images.OrderBy(i => i.DisplayOrder))
            .Include(a => a.Skills)
                .ThenInclude(s => s.Skill)
            .Include(a => a.ServiceRequests)
                .ThenInclude(sr => sr.Review)
            .FirstOrDefaultAsync(a => a.Slug == slug, cancellationToken);
    }

    public async Task<(List<Advertisement> Items, int TotalCount)> SearchAdvertisementsAsync(
        string? searchTerm,PriceType? priceType ,Guid? categoryId, Guid? skillId, string? location, decimal? minPrice, decimal? maxPrice,
        AdvertisementStatus? status, bool? isFeatured, string? sortBy, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .Include(a => a.Category)
            .Include(a => a.ProfessionalProfile)
                .ThenInclude(p => p!.User)
            .Include(a => a.Images)
            .Include(a => a.Skills)
                .ThenInclude(s => s.Skill)
            .Include(a => a.ServiceRequests)
                .ThenInclude(sr => sr.Review)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }
        else
        {
            query = query.Where(a => a.Status == AdvertisementStatus.Published);
        }

        if (isFeatured.HasValue)
        {
            query = query.Where(a => a.IsFeatured == isFeatured.Value);
        }

        if (priceType.HasValue)
        {
            query = query.Where(a => a.PriceType == priceType.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(a => a.Title.ToLower().Contains(term) || a.Description.ToLower().Contains(term));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(a => a.CategoryId == categoryId.Value);
        }

        if (skillId.HasValue)
        {
            query = query.Where(a => a.Skills.Any(s => s.SkillId == skillId.Value));
        }

        if (!string.IsNullOrWhiteSpace(location))
        {
            var locTerm = location.Trim().ToLower();
            query = query.Where(a => a.Location != null && a.Location.ToLower().Contains(locTerm));
        }

        if (minPrice.HasValue)
        {
            query = query.Where(a => a.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(a => a.Price <= maxPrice.Value);
        }

        query = sortBy?.ToLower() switch
        {
            "price_asc" => query.OrderBy(a => a.Price),
            "price_desc" => query.OrderByDescending(a => a.Price),
            "views" => query.OrderByDescending(a => a.ViewsCount),
            "rating" => query.OrderByDescending(a => a.ProfessionalProfile!.AverageRating),
            _ => query.OrderByDescending(a => a.IsFeatured).ThenByDescending(a => a.CreatedAt)
        };

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<List<Advertisement>> GetByProfessionalIdAsync(Guid professionalProfileId, bool onlyPublished = true, CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .Include(a => a.Category)
            .Include(a => a.Images)
            .Include(a => a.Skills).ThenInclude(s => s.Skill)
            .Include(a => a.ServiceRequests)
                .ThenInclude(sr => sr.Review)
            .Where(a => a.ProfessionalProfileId == professionalProfileId);

        if (onlyPublished)
        {
            query = query.Where(a => a.Status == AdvertisementStatus.Published);
        }

        return await query.OrderByDescending(a => a.CreatedAt).ToListAsync(cancellationToken);
    }

    public async Task IncrementViewsCountAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ad = await DbSet.FindAsync(new object[] { id }, cancellationToken);
        if (ad != null)
        {
            ad.ViewsCount++;
            await Context.SaveChangesAsync(cancellationToken);
        }
    }
}

public class ServiceRequestRepository : Repository<ServiceRequest>, IServiceRequestRepository
{
    public ServiceRequestRepository(ApplicationDbContext context) : base(context) { }

    public async Task<ServiceRequest?> GetDetailedByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(r => r.Customer)
            .Include(r => r.ProfessionalProfile)
                .ThenInclude(p => p!.User)
            .Include(r => r.Advertisement)
            .Include(r => r.Review)
            .Include(r => r.Conversation)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<(List<ServiceRequest> Items, int TotalCount)> GetCustomerRequestsAsync(
        Guid customerId, RequestStatus? status, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .Include(r => r.Customer)
            .Include(r => r.ProfessionalProfile)
                .ThenInclude(p => p!.User)
            .Include(r => r.Advertisement)
            .Include(r => r.Review)
            .Include(r => r.Conversation)
            .Where(r => r.CustomerId == customerId);

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<(List<ServiceRequest> Items, int TotalCount)> GetProfessionalRequestsAsync(
        Guid professionalProfileId, RequestStatus? status, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .Include(r => r.Customer)
            .Include(r => r.ProfessionalProfile)
                .ThenInclude(p => p!.User)
            .Include(r => r.Advertisement)
            .Include(r => r.Review)
            .Include(r => r.Conversation)
            .Where(r => r.ProfessionalProfileId == professionalProfileId);

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}

public class ConversationRepository : Repository<Conversation>, IConversationRepository
{
    public ConversationRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Conversation?> GetDetailedByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(c => c.Participants)
                .ThenInclude(p => p.User)
            .Include(c => c.Messages.OrderByDescending(m => m.CreatedAt).Take(50))
                .ThenInclude(m => m.Sender)
            .Include(c => c.Messages)
                .ThenInclude(m => m.Attachments)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<Conversation?> GetByParticipantsAsync(Guid user1Id, Guid user2Id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(c => c.Participants)
            .Where(c => c.Participants.Any(p => p.UserId == user1Id) && c.Participants.Any(p => p.UserId == user2Id))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<Conversation>> GetUserConversationsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(c => c.Participants)
                .ThenInclude(p => p.User)
            .Include(c => c.Messages.OrderByDescending(m => m.CreatedAt).Take(1))
            .Where(c => c.Participants.Any(p => p.UserId == userId))
            .OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}

public class MessageRepository : Repository<Message>, IMessageRepository
{
    public MessageRepository(ApplicationDbContext context) : base(context) { }

    public async Task<(List<Message> Items, int TotalCount)> GetConversationMessagesAsync(
        Guid conversationId, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .Include(m => m.Sender)
            .Include(m => m.Attachments)
            .Where(m => m.ConversationId == conversationId);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(m => m.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        // Reverse so that messages return in chronological order for UI display
        items.Reverse();

        return (items, total);
    }

    public async Task MarkMessagesAsReadAsync(Guid conversationId, Guid readerUserId, CancellationToken cancellationToken = default)
    {
        var unread = await DbSet
            .Where(m => m.ConversationId == conversationId && m.SenderId != readerUserId && !m.IsRead)
            .ToListAsync(cancellationToken);

        foreach (var msg in unread)
        {
            msg.IsRead = true;
        }

        var participant = await Context.ConversationParticipants
            .FirstOrDefaultAsync(p => p.ConversationId == conversationId && p.UserId == readerUserId, cancellationToken);
        if (participant != null)
        {
            participant.LastReadAt = DateTime.UtcNow;
        }

        await Context.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> GetUnreadMessageCountAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var userConversations = Context.ConversationParticipants
            .Where(p => p.UserId == userId)
            .Select(p => p.ConversationId);

        return await DbSet
            .Where(m => userConversations.Contains(m.ConversationId) && m.SenderId != userId && !m.IsRead)
            .CountAsync(cancellationToken);
    }
}

public class ReviewRepository : Repository<Review>, IReviewRepository
{
    public ReviewRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Review?> GetDetailedByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(r => r.Customer)
            .Include(r => r.ProfessionalProfile).ThenInclude(p => p!.User)
            .Include(r => r.Reply)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<(List<Review> Items, int TotalCount)> GetProfessionalReviewsAsync(
        Guid professionalProfileId, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .Include(r => r.Customer)
            .Include(r => r.Reply)
            .Where(r => r.ProfessionalProfileId == professionalProfileId);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<bool> HasCustomerReviewedRequestAsync(Guid customerId, Guid serviceRequestId, CancellationToken cancellationToken = default)
    {
        return await DbSet.AnyAsync(r => r.CustomerId == customerId && r.ServiceRequestId == serviceRequestId, cancellationToken);
    }
}

public class NotificationRepository : Repository<Notification>, INotificationRepository
{
    public NotificationRepository(ApplicationDbContext context) : base(context) { }

    public async Task<(List<Notification> Items, int TotalCount)> GetUserNotificationsAsync(
        Guid userId, bool? onlyUnread, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = DbSet.Where(n => n.UserId == userId);

        if (onlyUnread == true)
        {
            query = query.Where(n => !n.IsRead);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await DbSet.CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);
    }

    public async Task MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var unread = await DbSet.Where(n => n.UserId == userId && !n.IsRead).ToListAsync(cancellationToken);
        foreach (var item in unread)
        {
            item.IsRead = true;
        }
        await Context.SaveChangesAsync(cancellationToken);
    }
}

public class SupportTicketRepository : Repository<SupportTicket>, ISupportTicketRepository
{
    public SupportTicketRepository(ApplicationDbContext context) : base(context) { }

    public async Task<SupportTicket?> GetDetailedByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(t => t.User)
            .Include(t => t.AssignedOperator)
            .Include(t => t.Messages.OrderBy(m => m.CreatedAt))
                .ThenInclude(m => m.Sender)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<(List<SupportTicket> Items, int TotalCount)> GetUserTicketsAsync(
        Guid userId, TicketStatus? status, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .Include(t => t.User)
            .Include(t => t.AssignedOperator)
            .Where(t => t.UserId == userId);

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<(List<SupportTicket> Items, int TotalCount)> GetAllTicketsAsync(
        TicketStatus? status, TicketPriority? priority, Guid? assignedOperatorId, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .Include(t => t.User)
            .Include(t => t.AssignedOperator)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        if (priority.HasValue)
        {
            query = query.Where(t => t.Priority == priority.Value);
        }

        if (assignedOperatorId.HasValue)
        {
            query = query.Where(t => t.AssignedOperatorId == assignedOperatorId.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}

public class ReportRepository : Repository<Report>, IReportRepository
{
    public ReportRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Report?> GetDetailedByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(r => r.Reporter)
            .Include(r => r.AssignedToUser)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<(List<Report> Items, int TotalCount)> GetReportsAsync(
        ReportStatus? status, ReportTargetType? targetType, Guid? assignedToUserId, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .Include(r => r.Reporter)
            .Include(r => r.AssignedToUser)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        if (targetType.HasValue)
        {
            query = query.Where(r => r.TargetType == targetType.Value);
        }

        if (assignedToUserId.HasValue)
        {
            query = query.Where(r => r.AssignedToUserId == assignedToUserId.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}

public class FavoriteRepository : IFavoriteRepository
{
    private readonly ApplicationDbContext _context;

    public FavoriteRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> IsProfessionalFavoritedAsync(Guid customerId, Guid professionalProfileId, CancellationToken cancellationToken = default)
    {
        return await _context.FavoriteProfessionals.AnyAsync(f => f.CustomerId == customerId && f.ProfessionalProfileId == professionalProfileId, cancellationToken);
    }

    public async Task AddFavoriteProfessionalAsync(Guid customerId, Guid professionalProfileId, CancellationToken cancellationToken = default)
    {
        var exists = await IsProfessionalFavoritedAsync(customerId, professionalProfileId, cancellationToken);
        if (!exists)
        {
            _context.FavoriteProfessionals.Add(new FavoriteProfessional
            {
                CustomerId = customerId,
                ProfessionalProfileId = professionalProfileId
            });
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task RemoveFavoriteProfessionalAsync(Guid customerId, Guid professionalProfileId, CancellationToken cancellationToken = default)
    {
        var item = await _context.FavoriteProfessionals.FirstOrDefaultAsync(f => f.CustomerId == customerId && f.ProfessionalProfileId == professionalProfileId, cancellationToken);
        if (item != null)
        {
            _context.FavoriteProfessionals.Remove(item);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<List<FavoriteProfessional>> GetFavoriteProfessionalsAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        return await _context.FavoriteProfessionals
            .Include(f => f.ProfessionalProfile)
                .ThenInclude(p => p!.User)
            .Include(f => f.ProfessionalProfile)
                .ThenInclude(p => p!.Skills)
                    .ThenInclude(s => s.Skill)
            .Where(f => f.CustomerId == customerId)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> IsAdvertisementFavoritedAsync(Guid customerId, Guid advertisementId, CancellationToken cancellationToken = default)
    {
        return await _context.FavoriteAdvertisements.AnyAsync(f => f.CustomerId == customerId && f.AdvertisementId == advertisementId, cancellationToken);
    }

    public async Task AddFavoriteAdvertisementAsync(Guid customerId, Guid advertisementId, CancellationToken cancellationToken = default)
    {
        var exists = await IsAdvertisementFavoritedAsync(customerId, advertisementId, cancellationToken);
        if (!exists)
        {
            _context.FavoriteAdvertisements.Add(new FavoriteAdvertisement
            {
                CustomerId = customerId,
                AdvertisementId = advertisementId
            });
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task RemoveFavoriteAdvertisementAsync(Guid customerId, Guid advertisementId, CancellationToken cancellationToken = default)
    {
        var item = await _context.FavoriteAdvertisements.FirstOrDefaultAsync(f => f.CustomerId == customerId && f.AdvertisementId == advertisementId, cancellationToken);
        if (item != null)
        {
            _context.FavoriteAdvertisements.Remove(item);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task<List<FavoriteAdvertisement>> GetFavoriteAdvertisementsAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        return await _context.FavoriteAdvertisements
            .Include(f => f.Advertisement)
                .ThenInclude(a => a!.Category)
            .Include(f => f.Advertisement)
                .ThenInclude(a => a!.ProfessionalProfile)
                    .ThenInclude(p => p!.User)
            .Include(f => f.Advertisement)
                .ThenInclude(a => a!.Images)
            .Where(f => f.CustomerId == customerId)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}

public class RefreshTokenRepository : Repository<RefreshToken>, IRefreshTokenRepository
{
    public RefreshTokenRepository(ApplicationDbContext context) : base(context) { }

    public async Task<RefreshToken?> GetByTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        return await DbSet.FirstOrDefaultAsync(r => r.Token == token, cancellationToken);
    }

    public async Task RevokeUserTokensAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var tokens = await DbSet.Where(r => r.UserId == userId && !r.IsRevoked).ToListAsync(cancellationToken);
        foreach (var t in tokens)
        {
            t.IsRevoked = true;
        }
        await Context.SaveChangesAsync(cancellationToken);
    }
}

public class AuditLogRepository : Repository<AuditLog>, IAuditLogRepository
{
    public AuditLogRepository(ApplicationDbContext context) : base(context) { }

    public async Task<(List<AuditLog> Items, int TotalCount)> GetPagedLogsAsync(
        Guid? userId, string? entityName, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsQueryable();

        if (userId.HasValue)
        {
            query = query.Where(a => a.UserId == userId.Value);
        }

        if (!string.IsNullOrWhiteSpace(entityName))
        {
            query = query.Where(a => a.EntityName == entityName);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.Timestamp)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}

public class ProfessionalVerificationRepository : Repository<ProfessionalVerification>, IProfessionalVerificationRepository
{
    public ProfessionalVerificationRepository(ApplicationDbContext context) : base(context) { }

    public async Task<(List<ProfessionalVerification> Items, int TotalCount)> GetPagedVerificationsAsync(
        VerificationStatus? status, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = DbSet
            .Include(v => v.ProfessionalProfile).ThenInclude(p => p!.User)
            .Include(v => v.ReviewedByUser)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(v => v.Status == status.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(v => v.SubmittedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}
