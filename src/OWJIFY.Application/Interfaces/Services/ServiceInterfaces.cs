using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using OWJIFY.Application.Common;
using OWJIFY.Application.DTOs.Admin;
using OWJIFY.Application.DTOs.Advertisements;
using OWJIFY.Application.DTOs.Auth;
using OWJIFY.Application.DTOs.Categories;
using OWJIFY.Application.DTOs.Conversations;
using OWJIFY.Application.DTOs.Dashboard;
using OWJIFY.Application.DTOs.Favorites;
using OWJIFY.Application.DTOs.Files;
using OWJIFY.Application.DTOs.Notifications;
using OWJIFY.Application.DTOs.Profile;
using OWJIFY.Application.DTOs.Reports;
using OWJIFY.Application.DTOs.Reviews;
using OWJIFY.Application.DTOs.ServiceRequests;
using OWJIFY.Application.DTOs.Support;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Application.Interfaces.Services;

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    string? Role { get; }
    bool IsAuthenticated { get; }
    string? IpAddress { get; }
}

public interface IAuthService
{

    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);
    Task RevokeTokenAsync(string token, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default);
    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> ConvertToProfessionalAsync(Guid userId, ConvertToProfessionalRequest request, CancellationToken cancellationToken = default);
    Task<UserProfileDto> GetCurrentUserProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken = default);
}

public interface IProfileService
{
    Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
    Task<string> UpdateAvatarAsync(Guid userId, string avatarUrl, CancellationToken cancellationToken = default);
    Task<ProfessionalProfileDto> UpdateProfessionalProfileAsync(Guid userId, UpdateProfessionalProfileRequest request, CancellationToken cancellationToken = default);
    Task<List<PortfolioItemDto>> GetPortfolioItemsAsync(Guid professionalProfileId, CancellationToken cancellationToken = default);
    Task<PortfolioItemDto> AddPortfolioItemAsync(Guid userId, CreatePortfolioItemRequest request, CancellationToken cancellationToken = default);
    Task<PortfolioItemDto> UpdatePortfolioItemAsync(Guid userId, Guid portfolioId, UpdatePortfolioItemRequest request, CancellationToken cancellationToken = default);
    Task DeletePortfolioItemAsync(Guid userId, Guid portfolioId, CancellationToken cancellationToken = default);
}

public interface IProfessionalService
{
    Task<PagedResult<ProfessionalProfileDto>> SearchProfessionalsAsync(
        string? searchTerm, Guid? categoryId, Guid? skillId, string? city, int? minExperience, double? minRating,
        string? sortBy, int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<ProfessionalProfileDto> GetProfessionalByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ProfessionalProfileDto> GetProfessionalByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<ProfessionalProfileDto>> GetFeaturedProfessionalsAsync(int count = 6, CancellationToken cancellationToken = default);
    Task<List<ProfessionalProfileDto>> GetRecentlyJoinedProfessionalsAsync(int count = 6, CancellationToken cancellationToken = default);
    Task<ProfessionalVerificationDto> SubmitVerificationAsync(Guid userId, SubmitVerificationRequest request, CancellationToken cancellationToken = default);
    Task AssignSkillsAsync(Guid userId, List<AssignSkillRequest> skills, CancellationToken cancellationToken = default);
    Task RemoveSkillAsync(Guid userId, Guid skillId, CancellationToken cancellationToken = default);
}

public interface ICategoryService
{
    Task<List<CategoryDto>> GetAllCategoriesAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<CategoryDto> GetCategoryByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<CategoryDto> GetCategoryBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<CategoryDto> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default);
    Task<CategoryDto> UpdateCategoryAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken = default);
    Task DeleteCategoryAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ISkillService
{
    Task<List<SkillDto>> GetAllSkillsAsync(Guid? categoryId = null, CancellationToken cancellationToken = default);
    Task<SkillDto> GetSkillByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<SkillDto>> SearchSkillsAsync(string searchTerm, CancellationToken cancellationToken = default);
    Task<SkillDto> CreateSkillAsync(CreateSkillRequest request, CancellationToken cancellationToken = default);
    Task<SkillDto> UpdateSkillAsync(Guid id, UpdateSkillRequest request, CancellationToken cancellationToken = default);
    Task DeleteSkillAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IAdvertisementService
{
    Task<PagedResult<AdvertisementDto>> SearchAdvertisementsAsync(AdvertisementFilterParams filters, CancellationToken cancellationToken = default);
    Task<AdvertisementDetailDto> GetAdvertisementByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<AdvertisementDetailDto> GetAdvertisementBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<List<AdvertisementDto>> GetMyAdvertisementsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<List<AdvertisementDto>> GetByProfessionalIdAsync(Guid professionalProfileId, CancellationToken cancellationToken = default);
    Task<AdvertisementDetailDto> CreateAdvertisementAsync(Guid userId, CreateAdvertisementRequest request, CancellationToken cancellationToken = default);
    Task<AdvertisementDetailDto> UpdateAdvertisementAsync(Guid userId, Guid advertisementId, UpdateAdvertisementRequest request, CancellationToken cancellationToken = default);
    Task DeleteAdvertisementAsync(Guid userId, Guid advertisementId, CancellationToken cancellationToken = default);
    Task ChangeAdvertisementStatusAsync(Guid userId, Guid advertisementId, AdvertisementStatus newStatus, string? rejectionReason = null, CancellationToken cancellationToken = default);
}

public interface IFavoriteService
{
    Task<bool> ToggleFavoriteProfessionalAsync(Guid customerId, Guid professionalProfileId, CancellationToken cancellationToken = default);
    Task<bool> ToggleFavoriteAdvertisementAsync(Guid customerId, Guid advertisementId, CancellationToken cancellationToken = default);
    Task<List<FavoriteProfessionalDto>> GetFavoriteProfessionalsAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<List<FavoriteAdvertisementDto>> GetFavoriteAdvertisementsAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<bool> IsProfessionalFavoritedAsync(Guid customerId, Guid professionalProfileId, CancellationToken cancellationToken = default);
    Task<bool> IsAdvertisementFavoritedAsync(Guid customerId, Guid advertisementId, CancellationToken cancellationToken = default);
}

public interface IServiceRequestService
{
    Task<ServiceRequestDto> CreateRequestAsync(Guid customerId, CreateServiceRequestRequest request, CancellationToken cancellationToken = default);
    Task<ServiceRequestDto> GetRequestByIdAsync(Guid userId, Guid requestId, CancellationToken cancellationToken = default);
    Task<PagedResult<ServiceRequestDto>> GetCustomerRequestsAsync(Guid customerId, ServiceRequestFilterParams filter, CancellationToken cancellationToken = default);
    Task<PagedResult<ServiceRequestDto>> GetProfessionalRequestsAsync(Guid userId, ServiceRequestFilterParams filter, CancellationToken cancellationToken = default);
    Task<ServiceRequestDto> UpdateRequestStatusAsync(Guid userId, Guid requestId, UpdateServiceRequestStatusRequest request, CancellationToken cancellationToken = default);
    Task DeleteRequestAsync(Guid userId, Guid requestId, CancellationToken cancellationToken = default);
}

public interface IConversationService
{
    Task<List<ConversationDto>> GetUserConversationsAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<ConversationDto> GetConversationByIdAsync(Guid userId, Guid conversationId, CancellationToken cancellationToken = default);
    Task<ConversationDto> CreateOrGetConversationAsync(Guid currentUserId, CreateConversationRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<MessageDto>> GetMessagesAsync(Guid userId, Guid conversationId, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<MessageDto> SendMessageAsync(Guid userId, SendMessageRequest request, CancellationToken cancellationToken = default);
    Task DeleteMessageAsync(Guid userId, Guid messageId, CancellationToken cancellationToken = default);
    Task DeleteConversationForUserAsync(Guid userId, Guid conversationId, CancellationToken cancellationToken = default);
    Task MarkMessagesAsReadAsync(Guid userId, Guid conversationId, CancellationToken cancellationToken = default);
    Task<int> GetUnreadMessageCountAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface IReviewService
{
    Task<ReviewDto> CreateReviewAsync(Guid customerId, CreateReviewRequest request, CancellationToken cancellationToken = default);
    Task<ReviewDto> UpdateReviewAsync(Guid customerId, Guid reviewId, UpdateReviewRequest request, CancellationToken cancellationToken = default);
    Task DeleteReviewAsync(Guid userId, Guid reviewId, CancellationToken cancellationToken = default);
    Task<PagedResult<ReviewDto>> GetProfessionalReviewsAsync(Guid professionalProfileId, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<PagedResult<ReviewDto>> GetAdvertisementReviewsAsync(Guid advertisementId, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<ReviewReplyDto> ReplyToReviewAsync(Guid userId, Guid reviewId, CreateReviewReplyRequest request, CancellationToken cancellationToken = default);
    Task<RatingStatisticsDto> GetRatingStatisticsAsync(Guid professionalProfileId, CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    Task<PagedResult<NotificationDto>> GetUserNotificationsAsync(Guid userId, bool? onlyUnread, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default);
    Task MarkAsReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken = default);
    Task MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken = default);
    Task DeleteNotificationAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken = default);
    Task CreateNotificationAsync(Guid userId, string title, string message, NotificationType type, string? refId = null, string? refType = null, CancellationToken cancellationToken = default);
}

public interface ISupportTicketService
{
    Task<SupportTicketDto> CreateTicketAsync(Guid userId, CreateSupportTicketRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<SupportTicketDto>> GetUserTicketsAsync(Guid userId, TicketFilterParams filter, CancellationToken cancellationToken = default);
    Task<PagedResult<SupportTicketDto>> GetAllTicketsAsync(TicketFilterParams filter, CancellationToken cancellationToken = default);
    Task<PagedResult<SupportTicketDto>> GetOperatorTicketsAsync(Guid operatorId, TicketFilterParams filter, CancellationToken cancellationToken = default);
    Task<SupportTicketDto> GetTicketByIdAsync(Guid userId, Guid ticketId, CancellationToken cancellationToken = default);
    Task<SupportTicketMessageDto> AddMessageAsync(Guid userId, Guid ticketId, AddTicketMessageRequest request, CancellationToken cancellationToken = default);
    Task<SupportTicketDto> UpdateTicketStatusAsync(Guid userId, Guid ticketId, UpdateTicketStatusRequest request, CancellationToken cancellationToken = default);
    Task<SupportTicketDto> AssignTicketAsync(Guid ticketId, AssignTicketRequest request, CancellationToken cancellationToken = default);
    Task<SupportTicketDto> UnassignTicketAsync(Guid ticketId, CancellationToken cancellationToken = default);
    Task DeleteMessageAsync(Guid userId, Guid ticketId, Guid messageId, CancellationToken cancellationToken = default);
}

public interface IReportService
{
    Task<ReportDto> CreateReportAsync(Guid reporterId, CreateReportRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<ReportDto>> GetUserReportsAsync(Guid reporterId, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<PagedResult<ReportDto>> GetAllReportsAsync(ReportFilterParams filter, CancellationToken cancellationToken = default);
    Task<ReportDto> GetReportByIdAsync(Guid reportId, CancellationToken cancellationToken = default);
    Task<ReportDto> UpdateReportStatusAsync(Guid moderatorId, Guid reportId, UpdateReportStatusRequest request, CancellationToken cancellationToken = default);
}

public interface IDashboardService
{
    Task<CustomerDashboardDto> GetCustomerDashboardAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<ProfessionalDashboardDto> GetProfessionalDashboardAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<OperatorDashboardDto> GetOperatorDashboardAsync(Guid? operatorId = null, CancellationToken cancellationToken = default);
    Task<AdminDashboardDto> GetAdminDashboardAsync(CancellationToken cancellationToken = default);
}

public interface IAdminService
{
    Task<PagedResult<AdminUserDto>> GetUsersAsync(string? searchTerm, UserRole? role, bool? isActive, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task UpdateUserRoleAsync(Guid targetUserId, UpdateUserRoleRequest request, CancellationToken cancellationToken = default);
    Task UpdateUserStatusAsync(Guid targetUserId, UpdateUserStatusRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<ProfessionalVerificationDto>> GetVerificationsAsync(VerificationStatus? status, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<ProfessionalVerificationDto> ReviewVerificationAsync(Guid adminId, Guid verificationId, ReviewVerificationRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(Guid? userId, string? entityName, PaginationParams pagination, CancellationToken cancellationToken = default);
    Task<List<PlatformSettingDto>> GetSettingsAsync(CancellationToken cancellationToken = default);
    Task<PlatformSettingDto> UpdateSettingAsync(string key, UpdatePlatformSettingRequest request, CancellationToken cancellationToken = default);
}

public interface IFileStorageService
{
    Task<FileUploadResultDto> SaveFileAsync(Stream stream, string fileName, string contentType, string category, Guid? userId = null, CancellationToken cancellationToken = default);
    Task DeleteFileAsync(string fileUrl, CancellationToken cancellationToken = default);
}

public interface IEmailService
{
    Task SendEmailConfirmationAsync(string to, string subject, string body, CancellationToken cancellationToken = default);
}

public interface IAuditLogService
{
    Task LogAsync(Guid? userId, string? userEmail, string action, string entityName, string entityId, string? changes = null, string? ipAddress = null, CancellationToken cancellationToken = default);
}

public interface IChatRealtimeNotifier
{
    Task SendMessageToConversationAsync(Guid conversationId, MessageDto message);
    Task NotifyConversationUpdatedAsync(Guid conversationId, ConversationDto conversation);
}

public interface INotificationRealtimeNotifier
{
    Task SendNotificationToUserAsync(Guid userId, NotificationDto notification);
}

