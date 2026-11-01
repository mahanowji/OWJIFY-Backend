using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OWJIFY.Application.Common;
using OWJIFY.Application.Common.Exceptions;
using OWJIFY.Application.DTOs.Admin;
using OWJIFY.Application.DTOs.Categories;
using OWJIFY.Application.DTOs.Files;
using OWJIFY.Application.DTOs.Profile;
using OWJIFY.Application.Interfaces.Repositories;
using OWJIFY.Application.Interfaces.Services;
using OWJIFY.Domain.Entities;
using OWJIFY.Domain.Enums;
using OWJIFY.Infrastructure.Data;

namespace OWJIFY.Infrastructure.Services;

public class ProfileService : IProfileService
{
    private readonly ApplicationDbContext _context;
    private readonly IAuditLogService _auditLogService;

    public ProfileService(ApplicationDbContext context, IAuditLogService auditLogService)
    {
        _context = context;
        _auditLogService = auditLogService;
    }

    public async Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.Profile)
            .Include(u => u.ProfessionalProfile)
                .ThenInclude(p => p!.Skills).ThenInclude(ps => ps.Skill).ThenInclude(s => s!.Category)
            .Include(u => u.ProfessionalProfile)
                .ThenInclude(p => p!.PortfolioItems)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null)
            throw new NotFoundException(nameof(ApplicationUser), userId);

        return MapToUserProfileDto(user);
    }

    public async Task<UserProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.Profile)
            .Include(u => u.ProfessionalProfile)
                .ThenInclude(p => p!.Skills).ThenInclude(ps => ps.Skill)
            .Include(u => u.ProfessionalProfile)
                .ThenInclude(p => p!.PortfolioItems)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null)
            throw new NotFoundException(nameof(ApplicationUser), userId);

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = request.PhoneNumber;
        user.Bio = request.Bio;
        user.Location = request.Location;
        if (!string.IsNullOrEmpty(request.AvatarUrl))
        {
            user.AvatarUrl = request.AvatarUrl;
        }

        if (user.Profile != null)
        {
            user.Profile.FullName = user.FullName;
            user.Profile.PhoneNumber = user.PhoneNumber;
            user.Profile.Bio = user.Bio;
            user.Profile.Location = user.Location;
            if (!string.IsNullOrEmpty(request.AvatarUrl))
                user.Profile.AvatarUrl = request.AvatarUrl;
        }

        await _context.SaveChangesAsync(cancellationToken);
        await _auditLogService.LogAsync(userId, user.Email, "UpdateProfile", nameof(UserProfile), userId.ToString());

        return MapToUserProfileDto(user);
    }

    public async Task<string> UpdateAvatarAsync(Guid userId, string avatarUrl, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users.Include(u => u.Profile).FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user == null)
            throw new NotFoundException(nameof(ApplicationUser), userId);

        user.AvatarUrl = avatarUrl;
        if (user.Profile != null)
            user.Profile.AvatarUrl = avatarUrl;

        await _context.SaveChangesAsync(cancellationToken);
        return avatarUrl;
    }

    public async Task<ProfessionalProfileDto> UpdateProfessionalProfileAsync(Guid userId, UpdateProfessionalProfileRequest request, CancellationToken cancellationToken = default)
    {
        var pro = await _context.ProfessionalProfiles
            .Include(p => p.User)
            .Include(p => p.Skills).ThenInclude(s => s.Skill)
            .Include(p => p.PortfolioItems)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        if (pro == null)
            throw new NotFoundException("Professional profile not found for user.");

        pro.ProfessionalHeadline = request.ProfessionalHeadline;
        pro.ExperienceYears = request.ExperienceYears;
        pro.Biography = request.Biography;
        pro.Location = request.Location;
        pro.HourlyRate = request.HourlyRate;
        pro.ProfessionalDescription = request.ProfessionalDescription;

        await _context.SaveChangesAsync(cancellationToken);
        await _auditLogService.LogAsync(userId, pro.User?.Email, "UpdateProfessionalProfile", nameof(ProfessionalProfile), pro.Id.ToString());

        return MapToProfessionalProfileDto(pro);
    }

    public async Task<List<PortfolioItemDto>> GetPortfolioItemsAsync(Guid professionalProfileId, CancellationToken cancellationToken = default)
    {
        return await _context.PortfolioItems
            .Where(pi => pi.ProfessionalProfileId == professionalProfileId)
            .OrderBy(pi => pi.DisplayOrder)
            .Select(pi => new PortfolioItemDto
            {
                Id = pi.Id,
                ProfessionalProfileId = pi.ProfessionalProfileId,
                Title = pi.Title,
                Description = pi.Description,
                ImageUrl = pi.ImageUrl,
                ProjectUrl = pi.ProjectUrl,
                CompletedAt = pi.CompletedAt,
                DisplayOrder = pi.DisplayOrder,
                CreatedAt = pi.CreatedAt
            }).ToListAsync(cancellationToken);
    }

    public async Task<PortfolioItemDto> AddPortfolioItemAsync(Guid userId, CreatePortfolioItemRequest request, CancellationToken cancellationToken = default)
    {
        var pro = await _context.ProfessionalProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (pro == null)
            throw new NotFoundException("Professional profile not found.");

        var item = new PortfolioItem
        {
            ProfessionalProfileId = pro.Id,
            Title = request.Title,
            Description = request.Description,
            ImageUrl = request.ImageUrl,
            ProjectUrl = request.ProjectUrl,
            CompletedAt = request.CompletedAt,
            DisplayOrder = request.DisplayOrder
        };

        _context.PortfolioItems.Add(item);
        await _context.SaveChangesAsync(cancellationToken);

        return new PortfolioItemDto
        {
            Id = item.Id,
            ProfessionalProfileId = item.ProfessionalProfileId,
            Title = item.Title,
            Description = item.Description,
            ImageUrl = item.ImageUrl,
            ProjectUrl = item.ProjectUrl,
            CompletedAt = item.CompletedAt,
            DisplayOrder = item.DisplayOrder,
            CreatedAt = item.CreatedAt
        };
    }

    public async Task<PortfolioItemDto> UpdatePortfolioItemAsync(Guid userId, Guid portfolioId, UpdatePortfolioItemRequest request, CancellationToken cancellationToken = default)
    {
        var item = await _context.PortfolioItems
            .Include(pi => pi.ProfessionalProfile)
            .FirstOrDefaultAsync(pi => pi.Id == portfolioId, cancellationToken);

        if (item == null)
            throw new NotFoundException(nameof(PortfolioItem), portfolioId);

        if (item.ProfessionalProfile?.UserId != userId)
            throw new ForbiddenException("You cannot edit portfolio items belonging to another professional.");

        item.Title = request.Title;
        item.Description = request.Description;
        item.ImageUrl = request.ImageUrl;
        item.ProjectUrl = request.ProjectUrl;
        item.CompletedAt = request.CompletedAt;
        item.DisplayOrder = request.DisplayOrder;

        await _context.SaveChangesAsync(cancellationToken);

        return new PortfolioItemDto
        {
            Id = item.Id,
            ProfessionalProfileId = item.ProfessionalProfileId,
            Title = item.Title,
            Description = item.Description,
            ImageUrl = item.ImageUrl,
            ProjectUrl = item.ProjectUrl,
            CompletedAt = item.CompletedAt,
            DisplayOrder = item.DisplayOrder,
            CreatedAt = item.CreatedAt
        };
    }

    public async Task DeletePortfolioItemAsync(Guid userId, Guid portfolioId, CancellationToken cancellationToken = default)
    {
        var item = await _context.PortfolioItems
            .Include(pi => pi.ProfessionalProfile)
            .FirstOrDefaultAsync(pi => pi.Id == portfolioId, cancellationToken);

        if (item == null)
            throw new NotFoundException(nameof(PortfolioItem), portfolioId);

        if (item.ProfessionalProfile?.UserId != userId)
            throw new ForbiddenException("You cannot delete portfolio items belonging to another professional.");

        _context.PortfolioItems.Remove(item);
        await _context.SaveChangesAsync(cancellationToken);
    }

    private static UserProfileDto MapToUserProfileDto(ApplicationUser user)
    {
        return new UserProfileDto
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            AvatarUrl = user.AvatarUrl,
            Bio = user.Bio,
            Location = user.Location,
            AccountType = user.AccountType,
            IsActive = user.IsActive,
            IsEmailVerified = user.EmailConfirmed,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            ProfessionalProfile = user.ProfessionalProfile != null ? MapToProfessionalProfileDto(user.ProfessionalProfile) : null
        };
    }

    private static ProfessionalProfileDto MapToProfessionalProfileDto(ProfessionalProfile p)
    {
        return new ProfessionalProfileDto
        {
            Id = p.Id,
            UserId = p.UserId,
            FullName = p.User?.FullName ?? string.Empty,
            Email = p.User?.Email ?? string.Empty,
            PhoneNumber = p.User?.PhoneNumber,
            AvatarUrl = p.User?.AvatarUrl,
            ProfessionalHeadline = p.ProfessionalHeadline,
            ExperienceYears = p.ExperienceYears,
            Biography = p.Biography,
            Location = p.Location ?? p.User?.Location,
            HourlyRate = p.HourlyRate,
            VerificationStatus = p.VerificationStatus,
            AverageRating = p.AverageRating,
            TotalReviews = p.TotalReviews,
            CompletedJobs = p.CompletedJobs,
            ProfessionalDescription = p.ProfessionalDescription,
            CreatedAt = p.CreatedAt,
            Skills = p.Skills.Select(s => new ProfessionalSkillDto
            {
                SkillId = s.SkillId,
                SkillName = s.Skill?.Name ?? string.Empty,
                SkillSlug = s.Skill?.Slug,
                CategoryId = s.Skill?.CategoryId ?? Guid.Empty,
                CategoryName = s.Skill?.Category?.Name ?? string.Empty,
                YearsOfExperience = s.YearsOfExperience
            }).ToList(),
            PortfolioItems = p.PortfolioItems.OrderBy(pi => pi.DisplayOrder).Select(pi => new PortfolioItemDto
            {
                Id = pi.Id,
                ProfessionalProfileId = pi.ProfessionalProfileId,
                Title = pi.Title,
                Description = pi.Description,
                ImageUrl = pi.ImageUrl,
                ProjectUrl = pi.ProjectUrl,
                CompletedAt = pi.CompletedAt,
                DisplayOrder = pi.DisplayOrder,
                CreatedAt = pi.CreatedAt
            }).ToList()
        };
    }
}

public class ProfessionalService : IProfessionalService
{
    private readonly IProfessionalProfileRepository _profileRepo;
    private readonly ApplicationDbContext _context;
    private readonly IAuditLogService _auditLogService;

    public ProfessionalService(
        IProfessionalProfileRepository profileRepo,
        ApplicationDbContext context,
        IAuditLogService auditLogService)
    {
        _profileRepo = profileRepo;
        _context = context;
        _auditLogService = auditLogService;
    }

    public async Task<PagedResult<ProfessionalProfileDto>> SearchProfessionalsAsync(
        string? searchTerm, Guid? categoryId, Guid? skillId, string? city, int? minExperience, double? minRating,
        string? sortBy, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        var (items, total) = await _profileRepo.SearchProfessionalsAsync(
            searchTerm, categoryId, skillId, city, minExperience, minRating, sortBy, pageNumber, pageSize, cancellationToken);

        var dtos = items.Select(MapToDto).ToList();
        return new PagedResult<ProfessionalProfileDto>(dtos, total, pageNumber, pageSize);
    }

    public async Task<ProfessionalProfileDto> GetProfessionalByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var pro = await _profileRepo.GetDetailedByIdAsync(id, cancellationToken);
        if (pro == null)
            throw new NotFoundException(nameof(ProfessionalProfile), id);

        return MapToDto(pro);
    }

    public async Task<ProfessionalProfileDto> GetProfessionalByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var pro = await _profileRepo.GetByUserIdAsync(userId, cancellationToken);
        if (pro == null)
            throw new NotFoundException("Professional profile not found for user.");

        return MapToDto(pro);
    }

    public async Task<List<ProfessionalProfileDto>> GetFeaturedProfessionalsAsync(int count = 6, CancellationToken cancellationToken = default)
    {
        var pros = await _profileRepo.GetFeaturedAsync(count, cancellationToken);
        return pros.Select(MapToDto).ToList();
    }

    public async Task<List<ProfessionalProfileDto>> GetRecentlyJoinedProfessionalsAsync(int count = 6, CancellationToken cancellationToken = default)
    {
        var pros = await _profileRepo.GetRecentlyJoinedAsync(count, cancellationToken);
        return pros.Select(MapToDto).ToList();
    }

    public async Task<ProfessionalVerificationDto> SubmitVerificationAsync(Guid userId, SubmitVerificationRequest request, CancellationToken cancellationToken = default)
    {
        var pro = await _profileRepo.GetByUserIdAsync(userId, cancellationToken);
        if (pro == null)
            throw new NotFoundException("Professional profile not found.");

        var verification = new ProfessionalVerification
        {
            ProfessionalProfileId = pro.Id,
            DocumentType = request.DocumentType,
            DocumentUrl = request.DocumentUrl,
            Status = VerificationStatus.Pending,
            SubmittedAt = DateTime.UtcNow
        };

        _context.ProfessionalVerifications.Add(verification);
        pro.VerificationStatus = VerificationStatus.Pending;
        await _context.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(userId, pro.User?.Email, "SubmitVerification", nameof(ProfessionalVerification), verification.Id.ToString());

        return new ProfessionalVerificationDto
        {
            Id = verification.Id,
            ProfessionalProfileId = pro.Id,
            ProfessionalName = pro.User?.FullName ?? string.Empty,
            DocumentType = verification.DocumentType,
            DocumentUrl = verification.DocumentUrl,
            Status = verification.Status,
            SubmittedAt = verification.SubmittedAt
        };
    }

    public async Task AssignSkillsAsync(Guid userId, List<AssignSkillRequest> skills, CancellationToken cancellationToken = default)
    {
        var pro = await _profileRepo.GetByUserIdAsync(userId, cancellationToken);
        if (pro == null)
            throw new NotFoundException("Professional profile not found.");

        foreach (var req in skills)
        {
            var existing = await _context.ProfessionalSkills
                .FirstOrDefaultAsync(ps => ps.ProfessionalProfileId == pro.Id && ps.SkillId == req.SkillId, cancellationToken);

            if (existing == null)
            {
                _context.ProfessionalSkills.Add(new ProfessionalSkill
                {
                    ProfessionalProfileId = pro.Id,
                    SkillId = req.SkillId,
                    YearsOfExperience = req.YearsOfExperience
                });
            }
            else
            {
                existing.YearsOfExperience = req.YearsOfExperience;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveSkillAsync(Guid userId, Guid skillId, CancellationToken cancellationToken = default)
    {
        var pro = await _profileRepo.GetByUserIdAsync(userId, cancellationToken);
        if (pro == null)
            throw new NotFoundException("Professional profile not found.");

        var existing = await _context.ProfessionalSkills
            .FirstOrDefaultAsync(ps => ps.ProfessionalProfileId == pro.Id && ps.SkillId == skillId, cancellationToken);

        if (existing != null)
        {
            _context.ProfessionalSkills.Remove(existing);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    private static ProfessionalProfileDto MapToDto(ProfessionalProfile p)
    {
        return new ProfessionalProfileDto
        {
            Id = p.Id,
            UserId = p.UserId,
            FullName = p.User?.FullName ?? string.Empty,
            Email = p.User?.Email ?? string.Empty,
            PhoneNumber = p.User?.PhoneNumber,
            AvatarUrl = p.User?.AvatarUrl,
            ProfessionalHeadline = p.ProfessionalHeadline,
            ExperienceYears = p.ExperienceYears,
            Biography = p.Biography,
            Location = p.Location ?? p.User?.Location,
            HourlyRate = p.HourlyRate,
            VerificationStatus = p.VerificationStatus,
            AverageRating = p.AverageRating,
            TotalReviews = p.TotalReviews,
            CompletedJobs = p.CompletedJobs,
            ProfessionalDescription = p.ProfessionalDescription,
            CreatedAt = p.CreatedAt,
            Skills = p.Skills.Select(s => new ProfessionalSkillDto
            {
                SkillId = s.SkillId,
                SkillName = s.Skill?.Name ?? string.Empty,
                SkillSlug = s.Skill?.Slug,
                CategoryId = s.Skill?.CategoryId ?? Guid.Empty,
                CategoryName = s.Skill?.Category?.Name ?? string.Empty,
                YearsOfExperience = s.YearsOfExperience
            }).ToList(),
            PortfolioItems = p.PortfolioItems.OrderBy(pi => pi.DisplayOrder).Select(pi => new PortfolioItemDto
            {
                Id = pi.Id,
                ProfessionalProfileId = pi.ProfessionalProfileId,
                Title = pi.Title,
                Description = pi.Description,
                ImageUrl = pi.ImageUrl,
                ProjectUrl = pi.ProjectUrl,
                CompletedAt = pi.CompletedAt,
                DisplayOrder = pi.DisplayOrder,
                CreatedAt = pi.CreatedAt
            }).ToList()
        };
    }
}
