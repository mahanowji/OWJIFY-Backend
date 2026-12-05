using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OWJIFY.Application.Common;
using OWJIFY.Application.Common.Exceptions;
using OWJIFY.Application.DTOs.Advertisements;
using OWJIFY.Application.DTOs.Favorites;
using OWJIFY.Application.DTOs.Profile;
using OWJIFY.Application.Interfaces.Repositories;
using OWJIFY.Application.Interfaces.Services;
using OWJIFY.Domain.Entities;
using OWJIFY.Domain.Enums;
using OWJIFY.Infrastructure.Data;

namespace OWJIFY.Infrastructure.Services;

public class AdvertisementService : IAdvertisementService
{
    private readonly IAdvertisementRepository _adRepo;
    private readonly ApplicationDbContext _context;
    private readonly IAuditLogService _auditLogService;

    public AdvertisementService(
        IAdvertisementRepository adRepo,
        ApplicationDbContext context,
        IAuditLogService auditLogService)
    {
        _adRepo = adRepo;
        _context = context;
        _auditLogService = auditLogService;
    }

    public async Task<PagedResult<AdvertisementDto>> SearchAdvertisementsAsync(AdvertisementFilterParams filters, CancellationToken cancellationToken = default)
    {
        var (items, total) = await _adRepo.SearchAdvertisementsAsync(
            filters.SearchTerm, filters.CategoryId, filters.SkillId, filters.Location,
            filters.MinPrice, filters.MaxPrice, filters.Status, filters.IsFeatured,
            filters.SortBy, filters.PageNumber, filters.PageSize, cancellationToken);

        var dtos = items.Select(MapToSummaryDto).ToList();
        return new PagedResult<AdvertisementDto>(dtos, total, filters.PageNumber, filters.PageSize);
    }

    public async Task<AdvertisementDetailDto> GetAdvertisementByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var ad = await _adRepo.GetDetailedByIdAsync(id, cancellationToken);
        if (ad == null)
            throw new NotFoundException(nameof(Advertisement), id);

        await _adRepo.IncrementViewsCountAsync(id, cancellationToken);
        return MapToDetailDto(ad);
    }

    public async Task<AdvertisementDetailDto> GetAdvertisementBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var ad = await _adRepo.GetBySlugAsync(slug, cancellationToken);
        if (ad == null)
            throw new NotFoundException(nameof(Advertisement), slug);

        await _adRepo.IncrementViewsCountAsync(ad.Id, cancellationToken);
        return MapToDetailDto(ad);
    }

    public async Task<List<AdvertisementDto>> GetMyAdvertisementsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var pro = await _context.ProfessionalProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (pro == null)
            throw new NotFoundException("Professional profile not found.");

        var ads = await _adRepo.GetByProfessionalIdAsync(pro.Id, onlyPublished: false, cancellationToken);
        return ads.Select(MapToSummaryDto).ToList();
    }

    public async Task<List<AdvertisementDto>> GetByProfessionalIdAsync(Guid professionalProfileId, CancellationToken cancellationToken = default)
    {
        var ads = await _adRepo.GetByProfessionalIdAsync(professionalProfileId, onlyPublished: true, cancellationToken);
        return ads.Select(MapToSummaryDto).ToList();
    }

    public async Task<AdvertisementDetailDto> CreateAdvertisementAsync(Guid userId, CreateAdvertisementRequest request, CancellationToken cancellationToken = default)
    {
        var pro = await _context.ProfessionalProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (pro == null)
            throw new BadRequestException("Only registered professionals can create advertisements.");

        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? request.Title.Trim().ToLower().Replace(" ", "-")
            : request.Slug.Trim().ToLower().Replace(" ", "-");

        if (await _context.Advertisements.AnyAsync(a => a.Slug == slug, cancellationToken))
            slug = $"{slug}-{Guid.NewGuid().ToString()[..6]}";

        var ad = new Advertisement
        {
            ProfessionalProfileId = pro.Id,
            Title = request.Title.Trim(),
            Slug = slug,
            Description = request.Description,
            CategoryId = request.CategoryId,
            Price = request.Price,
            PriceType = request.PriceType,
            Location = request.Location,
            Status = AdvertisementStatus.PendingReview, // Submitted for review by support/admin
            ViewsCount = 0,
            CreatedAt = DateTime.UtcNow
        };

        if (request.ImageUrls != null)
        {
            int order = 0;
            foreach (var img in request.ImageUrls.Where(u => !string.IsNullOrWhiteSpace(u)))
            {
                ad.Images.Add(new AdvertisementImage
                {
                    ImageUrl = img,
                    IsPrimary = order == 0,
                    DisplayOrder = order++
                });
            }
        }

        if (request.SkillIds != null)
        {
            foreach (var sId in request.SkillIds.Distinct())
            {
                ad.Skills.Add(new AdvertisementSkill { SkillId = sId });
            }
        }

        await _adRepo.AddAsync(ad, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(userId, null, "CreateAdvertisement", nameof(Advertisement), ad.Id.ToString());

        return await GetAdvertisementByIdAsync(ad.Id, cancellationToken);
    }

    public async Task<AdvertisementDetailDto> UpdateAdvertisementAsync(
        Guid userId,
        Guid advertisementId,
        UpdateAdvertisementRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var ad = await _context.Advertisements
                .Include(a => a.ProfessionalProfile)
                .Include(a => a.Images)
                .Include(a => a.Skills)
                .FirstOrDefaultAsync(a => a.Id == advertisementId, cancellationToken);

            if (ad == null)
                throw new NotFoundException(nameof(Advertisement), advertisementId);

            // Security check: must own or be admin
            var isOwner = ad.ProfessionalProfile?.UserId == userId;

            var isAdmin = await _context.UserRoles.AnyAsync(
                ur => ur.UserId == userId &&
                      _context.Roles.Any(r =>
                          r.Id == ur.RoleId &&
                          r.Name == UserRole.Admin.ToString()),
                cancellationToken);

            if (!isOwner && !isAdmin)
                throw new ForbiddenException(
                    "You are not authorized to update this advertisement.");

            // Business rules
            if (isOwner && !isAdmin)
            {
                if (ad.Status == AdvertisementStatus.PendingReview)
                {
                    throw new BadRequestException(
                        "This advertisement is currently under support review and cannot be modified until the review is complete.");
                }

                ad.Status = AdvertisementStatus.PendingReview;
                ad.RejectionReason = null;
            }
            else if (isAdmin)
            {
                ad.Status = request.Status;
            }

            // Update basic information
            ad.Title = request.Title.Trim();

            if (!string.IsNullOrWhiteSpace(request.Slug))
                ad.Slug = request.Slug.Trim().ToLower().Replace(" ", "-");

            ad.Description = request.Description;
            ad.CategoryId = request.CategoryId;
            ad.Price = request.Price;
            ad.PriceType = request.PriceType;
            ad.Location = request.Location;
            ad.UpdatedAt = DateTime.UtcNow;

            // Update Images
            // Update Images (in-place synchronization avoids concurrency/change-tracker conflicts)
            if (request.ImageUrls != null)
            {
                var newUrls = request.ImageUrls.Where(u => !string.IsNullOrWhiteSpace(u)).ToList();

                // 1. حذف مواردی که کاربر از لیست پاک کرده است
                var imagesToRemove = ad.Images
                    .Where(img => !newUrls.Contains(img.ImageUrl))
                    .ToList();

                foreach (var img in imagesToRemove)
                {
                    _context.AdvertisementImages.Remove(img);
                }

                // 2. به‌روزرسانی ترتیب و کاور برای عکس‌های موجود، و افزودن عکس‌های جدید
                int order = 0;
                foreach (var url in newUrls)
                {
                    var existing = ad.Images.FirstOrDefault(img => img.ImageUrl == url);
                    if (existing != null)
                    {
                        existing.DisplayOrder = order;
                        existing.IsPrimary = (order == 0);
                    }
                    else
                    {
                        ad.Images.Add(new AdvertisementImage
                        {
                            AdvertisementId = ad.Id,
                            ImageUrl = url,
                            IsPrimary = (order == 0),
                            DisplayOrder = order
                        });
                    }
                    order++;
                }
            }

            // Update Skills (in-place synchronization avoids composite key collisions)
            if (request.SkillIds != null)
            {
                var newSkillIds = request.SkillIds.Distinct().ToList();

                // 1. Remove skills no longer selected
                var skillsToRemove = ad.Skills
                    .Where(s => !newSkillIds.Contains(s.SkillId))
                    .ToList();

                foreach (var s in skillsToRemove)
                {
                    ad.Skills.Remove(s);
                    _context.AdvertisementSkills.Remove(s);
                }

                // 2. Add newly selected skills that aren't already attached
                var existingSkillIds = ad.Skills.Select(s => s.SkillId).ToHashSet();
                foreach (var sId in newSkillIds)
                {
                    if (!existingSkillIds.Contains(sId))
                    {
                        ad.Skills.Add(new AdvertisementSkill
                        {
                            AdvertisementId = ad.Id,
                            SkillId = sId
                        });
                    }
                }
            }

            await _context.SaveChangesAsync(cancellationToken);

            await _auditLogService.LogAsync(
                userId,
                null,
                "UpdateAdvertisement",
                nameof(Advertisement),
                ad.Id.ToString());

            return await GetAdvertisementByIdAsync(ad.Id, cancellationToken);
        }
        catch (NotFoundException)
        {
            throw;
        }
        catch (ForbiddenException)
        {
            throw;
        }
        catch (BadRequestException)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Log exception
            // _logger.LogError(ex,
            //     "Error updating advertisement {AdvertisementId} for user {UserId}",
            //     advertisementId, userId);

            throw new Exception(
                "An error occurred while updating the advertisement.", ex);
        }
    }

    public async Task DeleteAdvertisementAsync(Guid userId, Guid advertisementId, CancellationToken cancellationToken = default)
    {
        var ad = await _context.Advertisements
            .Include(a => a.ProfessionalProfile)
            .FirstOrDefaultAsync(a => a.Id == advertisementId, cancellationToken);

        if (ad == null)
            throw new NotFoundException(nameof(Advertisement), advertisementId);

        var isOwner = ad.ProfessionalProfile?.UserId == userId;
        var isAdmin = await _context.UserRoles.AnyAsync(ur => ur.UserId == userId && _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == UserRole.Admin.ToString()), cancellationToken);

        if (!isOwner && !isAdmin)
            throw new ForbiddenException("You are not authorized to delete this advertisement.");

        _context.Advertisements.Remove(ad);
        await _context.SaveChangesAsync(cancellationToken);
        await _auditLogService.LogAsync(userId, null, "DeleteAdvertisement", nameof(Advertisement), advertisementId.ToString());
    }

    public async Task ChangeAdvertisementStatusAsync(Guid userId, Guid advertisementId, AdvertisementStatus newStatus, string? rejectionReason = null, CancellationToken cancellationToken = default)
    {
        var ad = await _context.Advertisements
            .Include(a => a.ProfessionalProfile)
            .FirstOrDefaultAsync(a => a.Id == advertisementId, cancellationToken);

        if (ad == null)
            throw new NotFoundException(nameof(Advertisement), advertisementId);

        var isOwner = ad.ProfessionalProfile?.UserId == userId;
        var isStaff = await _context.UserRoles.AnyAsync(ur => ur.UserId == userId && _context.Roles.Any(r => r.Id == ur.RoleId && (r.Name == UserRole.Admin.ToString() || r.Name == UserRole.Operator.ToString())), cancellationToken);

        if (!isOwner && !isStaff)
            throw new ForbiddenException("You are not authorized to update this advertisement's status.");

        ad.Status = newStatus;
        if (newStatus == AdvertisementStatus.Rejected)
        {
            ad.RejectionReason = rejectionReason;
        }
        else if (newStatus == AdvertisementStatus.Published)
        {
            ad.RejectionReason = null;
        }

        ad.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(userId, null, "ChangeAdvertisementStatus", nameof(Advertisement), ad.Id.ToString(), $"Status changed to {newStatus}{(string.IsNullOrWhiteSpace(rejectionReason) ? "" : $" - Reason: {rejectionReason}")}");
    }

    private static AdvertisementDto MapToSummaryDto(Advertisement a)
    {
        return new AdvertisementDto
        {
            Id = a.Id,
            ProfessionalProfileId = a.ProfessionalProfileId,
            ProfessionalName = a.ProfessionalProfile?.User?.FullName ?? string.Empty,
            ProfessionalAvatarUrl = a.ProfessionalProfile?.User?.AvatarUrl,
            ProfessionalRating = a.ProfessionalProfile?.AverageRating ?? 0.0,
            Title = a.Title,
            Slug = a.Slug,
            Description = a.Description,
            CategoryId = a.CategoryId,
            CategoryName = a.Category?.Name ?? string.Empty,
            Price = a.Price,
            PriceType = a.PriceType,
            Location = a.Location,
            Status = a.Status,
            RejectionReason = a.RejectionReason,
            ViewsCount = a.ViewsCount,
            IsFeatured = a.IsFeatured,
            CreatedAt = a.CreatedAt,
            PrimaryImageUrl = a.Images.FirstOrDefault(i => i.IsPrimary)?.ImageUrl ?? a.Images.FirstOrDefault()?.ImageUrl,
            ImageUrls = a.Images.OrderBy(i => i.DisplayOrder).Select(i => i.ImageUrl).ToList(),
            Skills = a.Skills.Select(s => s.Skill?.Name ?? string.Empty).Where(n => !string.IsNullOrEmpty(n)).ToList()
        };
    }

    private static AdvertisementDetailDto MapToDetailDto(Advertisement a)
    {
        var summary = MapToSummaryDto(a);
        return new AdvertisementDetailDto
        {
            Id = summary.Id,
            ProfessionalProfileId = summary.ProfessionalProfileId,
            ProfessionalName = summary.ProfessionalName,
            ProfessionalAvatarUrl = summary.ProfessionalAvatarUrl,
            ProfessionalRating = summary.ProfessionalRating,
            Title = summary.Title,
            Slug = summary.Slug,
            Description = summary.Description,
            CategoryId = summary.CategoryId,
            CategoryName = summary.CategoryName,
            Price = summary.Price,
            PriceType = summary.PriceType,
            Location = summary.Location,
            Status = summary.Status,
            RejectionReason = summary.RejectionReason,
            ViewsCount = summary.ViewsCount,
            IsFeatured = summary.IsFeatured,
            CreatedAt = summary.CreatedAt,
            PrimaryImageUrl = summary.PrimaryImageUrl,
            ImageUrls = summary.ImageUrls,
            Skills = summary.Skills,
            Images = a.Images.OrderBy(i => i.DisplayOrder).Select(i => new AdvertisementImageDto
            {
                Id = i.Id,
                ImageUrl = i.ImageUrl,
                IsPrimary = i.IsPrimary,
                DisplayOrder = i.DisplayOrder
            }).ToList(),
            SkillDetails = a.Skills.Select(s => new AdvertisementSkillDto
            {
                SkillId = s.SkillId,
                SkillName = s.Skill?.Name ?? string.Empty
            }).ToList()
        };
    }
}

public class FavoriteService : IFavoriteService
{
    private readonly IFavoriteRepository _favoriteRepo;
    private readonly IAdvertisementService _adService;

    public FavoriteService(IFavoriteRepository favoriteRepo, IAdvertisementService adService)
    {
        _favoriteRepo = favoriteRepo;
        _adService = adService;
    }

    public async Task<bool> ToggleFavoriteProfessionalAsync(Guid customerId, Guid professionalProfileId, CancellationToken cancellationToken = default)
    {
        var isFavorited = await _favoriteRepo.IsProfessionalFavoritedAsync(customerId, professionalProfileId, cancellationToken);
        if (isFavorited)
        {
            await _favoriteRepo.RemoveFavoriteProfessionalAsync(customerId, professionalProfileId, cancellationToken);
            return false;
        }
        else
        {
            await _favoriteRepo.AddFavoriteProfessionalAsync(customerId, professionalProfileId, cancellationToken);
            return true;
        }
    }

    public async Task<bool> ToggleFavoriteAdvertisementAsync(Guid customerId, Guid advertisementId, CancellationToken cancellationToken = default)
    {
        var isFavorited = await _favoriteRepo.IsAdvertisementFavoritedAsync(customerId, advertisementId, cancellationToken);
        if (isFavorited)
        {
            await _favoriteRepo.RemoveFavoriteAdvertisementAsync(customerId, advertisementId, cancellationToken);
            return false;
        }
        else
        {
            await _favoriteRepo.AddFavoriteAdvertisementAsync(customerId, advertisementId, cancellationToken);
            return true;
        }
    }

    public async Task<List<FavoriteProfessionalDto>> GetFavoriteProfessionalsAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var items = await _favoriteRepo.GetFavoriteProfessionalsAsync(customerId, cancellationToken);
        return items.Select(f => new FavoriteProfessionalDto
        {
            Id = f.Id,
            ProfessionalProfileId = f.ProfessionalProfileId,
            CreatedAt = f.CreatedAt,
            Professional = new ProfessionalProfileDto
            {
                Id = f.ProfessionalProfile!.Id,
                UserId = f.ProfessionalProfile.UserId,
                FullName = f.ProfessionalProfile.User?.FullName ?? string.Empty,
                Email = f.ProfessionalProfile.User?.Email ?? string.Empty,
                PhoneNumber = f.ProfessionalProfile.User?.PhoneNumber,
                AvatarUrl = f.ProfessionalProfile.User?.AvatarUrl,
                ProfessionalHeadline = f.ProfessionalProfile.ProfessionalHeadline,
                ExperienceYears = f.ProfessionalProfile.ExperienceYears,
                Biography = f.ProfessionalProfile.Biography,
                Location = f.ProfessionalProfile.Location,
                HourlyRate = f.ProfessionalProfile.HourlyRate,
                VerificationStatus = f.ProfessionalProfile.VerificationStatus,
                AverageRating = f.ProfessionalProfile.AverageRating,
                TotalReviews = f.ProfessionalProfile.TotalReviews,
                CompletedJobs = f.ProfessionalProfile.CompletedJobs,
                CreatedAt = f.ProfessionalProfile.CreatedAt,
                Skills = f.ProfessionalProfile.Skills.Select(s => new ProfessionalSkillDto
                {
                    SkillId = s.SkillId,
                    SkillName = s.Skill?.Name ?? string.Empty,
                    YearsOfExperience = s.YearsOfExperience
                }).ToList()
            }
        }).ToList();
    }

    public async Task<List<FavoriteAdvertisementDto>> GetFavoriteAdvertisementsAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var items = await _favoriteRepo.GetFavoriteAdvertisementsAsync(customerId, cancellationToken);
        return items.Select(f => new FavoriteAdvertisementDto
        {
            Id = f.Id,
            AdvertisementId = f.AdvertisementId,
            CreatedAt = f.CreatedAt,
            Advertisement = new AdvertisementDto
            {
                Id = f.Advertisement!.Id,
                ProfessionalProfileId = f.Advertisement.ProfessionalProfileId,
                ProfessionalName = f.Advertisement.ProfessionalProfile?.User?.FullName ?? string.Empty,
                ProfessionalAvatarUrl = f.Advertisement.ProfessionalProfile?.User?.AvatarUrl,
                ProfessionalRating = f.Advertisement.ProfessionalProfile?.AverageRating ?? 0.0,
                Title = f.Advertisement.Title,
                Slug = f.Advertisement.Slug,
                Description = f.Advertisement.Description,
                CategoryId = f.Advertisement.CategoryId,
                CategoryName = f.Advertisement.Category?.Name ?? string.Empty,
                Price = f.Advertisement.Price,
                PriceType = f.Advertisement.PriceType,
                Location = f.Advertisement.Location,
                Status = f.Advertisement.Status,
                ViewsCount = f.Advertisement.ViewsCount,
                CreatedAt = f.Advertisement.CreatedAt,
                PrimaryImageUrl = f.Advertisement.Images.FirstOrDefault()?.ImageUrl
            }
        }).ToList();
    }

    public async Task<bool> IsProfessionalFavoritedAsync(Guid customerId, Guid professionalProfileId, CancellationToken cancellationToken = default)
    {
        return await _favoriteRepo.IsProfessionalFavoritedAsync(customerId, professionalProfileId, cancellationToken);
    }

    public async Task<bool> IsAdvertisementFavoritedAsync(Guid customerId, Guid advertisementId, CancellationToken cancellationToken = default)
    {
        return await _favoriteRepo.IsAdvertisementFavoritedAsync(customerId, advertisementId, cancellationToken);
    }
}
