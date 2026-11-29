using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OWJIFY.Domain.Entities;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Application.Interfaces.Repositories;

public interface IUserRepository : IRepository<ApplicationUser>
{
    Task<ApplicationUser?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<ApplicationUser?> GetWithProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<(List<ApplicationUser> Items, int TotalCount)> GetPagedUsersAsync(
        string? searchTerm, UserRole? role, bool? isActive, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}

public interface IProfessionalProfileRepository : IRepository<ProfessionalProfile>
{
    Task<ProfessionalProfile?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<ProfessionalProfile?> GetDetailedByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(List<ProfessionalProfile> Items, int TotalCount)> SearchProfessionalsAsync(
        string? searchTerm, Guid? categoryId, Guid? skillId, string? city, int? minExperience, double? minRating,
        string? sortBy, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<List<ProfessionalProfile>> GetFeaturedAsync(int count, CancellationToken cancellationToken = default);
    Task<List<ProfessionalProfile>> GetRecentlyJoinedAsync(int count, CancellationToken cancellationToken = default);
}

public interface ICategoryRepository : IRepository<Category>
{
    Task<Category?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<List<Category>> GetCategoriesWithSubCategoriesAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
}

public interface ISkillRepository : IRepository<Skill>
{
    Task<Skill?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<List<Skill>> GetByCategoryIdAsync(Guid categoryId, CancellationToken cancellationToken = default);
    Task<List<Skill>> SearchSkillsAsync(string searchTerm, CancellationToken cancellationToken = default);
}

public interface IAdvertisementRepository : IRepository<Advertisement>
{
    Task<Advertisement?> GetDetailedByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Advertisement?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<(List<Advertisement> Items, int TotalCount)> SearchAdvertisementsAsync(
        string? searchTerm, Guid? categoryId, Guid? skillId, string? location, decimal? minPrice, decimal? maxPrice,
        AdvertisementStatus? status, bool? isFeatured, string? sortBy, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<List<Advertisement>> GetByProfessionalIdAsync(Guid professionalProfileId, bool onlyPublished = true, CancellationToken cancellationToken = default);
    Task IncrementViewsCountAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IServiceRequestRepository : IRepository<ServiceRequest>
{
    Task<ServiceRequest?> GetDetailedByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(List<ServiceRequest> Items, int TotalCount)> GetCustomerRequestsAsync(
        Guid customerId, RequestStatus? status, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<(List<ServiceRequest> Items, int TotalCount)> GetProfessionalRequestsAsync(
        Guid professionalProfileId, RequestStatus? status, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}

public interface IConversationRepository : IRepository<Conversation>
{
    Task<Conversation?> GetDetailedByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Conversation?> GetByParticipantsAsync(Guid user1Id, Guid user2Id, CancellationToken cancellationToken = default);
    Task<List<Conversation>> GetUserConversationsAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface IMessageRepository : IRepository<Message>
{
    Task<(List<Message> Items, int TotalCount)> GetConversationMessagesAsync(
        Guid conversationId, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task MarkMessagesAsReadAsync(Guid conversationId, Guid readerUserId, CancellationToken cancellationToken = default);
    Task<int> GetUnreadMessageCountAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface IReviewRepository : IRepository<Review>
{
    Task<Review?> GetDetailedByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(List<Review> Items, int TotalCount)> GetProfessionalReviewsAsync(
        Guid professionalProfileId, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<bool> HasCustomerReviewedRequestAsync(Guid customerId, Guid serviceRequestId, CancellationToken cancellationToken = default);
}

public interface INotificationRepository : IRepository<Notification>
{
    Task<(List<Notification> Items, int TotalCount)> GetUserNotificationsAsync(
        Guid userId, bool? onlyUnread, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default);
    Task MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface ISupportTicketRepository : IRepository<SupportTicket>
{
    Task<SupportTicket?> GetDetailedByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(List<SupportTicket> Items, int TotalCount)> GetUserTicketsAsync(
        Guid userId, TicketStatus? status, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<(List<SupportTicket> Items, int TotalCount)> GetAllTicketsAsync(
    TicketStatus? status,
    TicketPriority? priority,
    Guid? assignedOperatorId,
    int pageNumber,
    int pageSize,
    Guid? currentStaffUserId = null,
    bool isStaffAdmin = false,
    CancellationToken cancellationToken = default);
}

public interface IReportRepository : IRepository<Report>
{
    Task<Report?> GetDetailedByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<(List<Report> Items, int TotalCount)> GetReportsAsync(
        ReportStatus? status, ReportTargetType? targetType, Guid? assignedToUserId, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}

public interface IFavoriteRepository
{
    Task<bool> IsProfessionalFavoritedAsync(Guid customerId, Guid professionalProfileId, CancellationToken cancellationToken = default);
    Task AddFavoriteProfessionalAsync(Guid customerId, Guid professionalProfileId, CancellationToken cancellationToken = default);
    Task RemoveFavoriteProfessionalAsync(Guid customerId, Guid professionalProfileId, CancellationToken cancellationToken = default);
    Task<List<FavoriteProfessional>> GetFavoriteProfessionalsAsync(Guid customerId, CancellationToken cancellationToken = default);

    Task<bool> IsAdvertisementFavoritedAsync(Guid customerId, Guid advertisementId, CancellationToken cancellationToken = default);
    Task AddFavoriteAdvertisementAsync(Guid customerId, Guid advertisementId, CancellationToken cancellationToken = default);
    Task RemoveFavoriteAdvertisementAsync(Guid customerId, Guid advertisementId, CancellationToken cancellationToken = default);
    Task<List<FavoriteAdvertisement>> GetFavoriteAdvertisementsAsync(Guid customerId, CancellationToken cancellationToken = default);
}

public interface IRefreshTokenRepository : IRepository<RefreshToken>
{
    Task<RefreshToken?> GetByTokenAsync(string token, CancellationToken cancellationToken = default);
    Task RevokeUserTokensAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface IAuditLogRepository : IRepository<AuditLog>
{
    Task<(List<AuditLog> Items, int TotalCount)> GetPagedLogsAsync(
        string? userId, string? entityName, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}

public interface IProfessionalVerificationRepository : IRepository<ProfessionalVerification>
{
    Task<(List<ProfessionalVerification> Items, int TotalCount)> GetPagedVerificationsAsync(
        VerificationStatus? status, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}
