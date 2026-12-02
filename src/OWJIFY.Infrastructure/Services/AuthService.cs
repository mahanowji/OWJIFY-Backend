using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using OWJIFY.Application.Common.Exceptions;
using OWJIFY.Application.DTOs.Auth;
using OWJIFY.Application.DTOs.Profile;
using OWJIFY.Application.Interfaces.Services;
using OWJIFY.Domain.Entities;
using OWJIFY.Domain.Enums;
using OWJIFY.Infrastructure.Data;
using System.Security.Claims;
using System.Security.Cryptography;

namespace OWJIFY.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly ApplicationDbContext _context;
    private readonly IJwtTokenGenerator _jwtGenerator;
    private readonly IAuditLogService _auditLogService;
    private readonly IMemoryCache _memoryCache;
    private readonly IEmailService _emailService;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        ApplicationDbContext context,
        IJwtTokenGenerator jwtGenerator,
        IAuditLogService auditLogService,
        IMemoryCache memoryCache,
        IEmailService emailService)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _context = context;
        _jwtGenerator = jwtGenerator;
        _auditLogService = auditLogService;
        _memoryCache = memoryCache;
        _emailService = emailService;
    }

    public async Task RegisterAsync(RegisterRequest request,CancellationToken cancellationToken = default)
    {
        if (request.AccountType != UserRole.Customer &&
            request.AccountType != UserRole.Professional)
        {
            throw new BadRequestException(
                "Self-registration is only allowed for Customer or Professional accounts.");
        }

        var existingUser = await _userManager.FindByEmailAsync(request.Email);

        if (existingUser != null)
        {
            throw new BadRequestException(
                "An account with this email address already exists.");
        }


        if (request.Password != request.ConfirmPassword)
        {
            throw new BadRequestException(
                "Password and ConfirmPassword do not match.");
        }


        var verificationCode = RandomNumberGenerator
            .GetInt32(100000, 1000000)
            .ToString();

        var cacheKey = $"EmailVerification_{request.Email.Trim().ToUpperInvariant()}";

        _memoryCache.Set(
            cacheKey,
            new PendingRegistration
            {
                FullName = request.FullName.Trim(),
                Email = request.Email.Trim(),
                Password = request.Password,
                AccountType = request.AccountType,
                VerificationCode = verificationCode
            },
            TimeSpan.FromMinutes(5));

        await _emailService.SendEmailConfirmationAsync(
            request.Email,
            "OWJIFY - Email Verification",
            $"Your OWJIFY verification code is: {verificationCode}",
            cancellationToken);
    }


    public async Task<AuthResponse> ConfirmEmailAsync(
        ConfirmEmailRequest request,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = $"EmailVerification_{request.Email.Trim().ToUpperInvariant()}";

        if (!_memoryCache.TryGetValue(cacheKey, out PendingRegistration? pendingRegistration)
            || pendingRegistration == null)
        {
            throw new BadRequestException(
                "Verification code has expired or registration was not found.");
        }

        if (pendingRegistration.VerificationCode != request.VerificationCode)
        {
            throw new BadRequestException("Invalid verification code.");
        }

        var existingUser = await _userManager.FindByEmailAsync(
            pendingRegistration.Email);

        if (existingUser != null)
        {
            _memoryCache.Remove(cacheKey);

            throw new BadRequestException(
                "An account with this email address already exists.");
        }

        // Get EF Core execution strategy
        var strategy = _context.Database.CreateExecutionStrategy();

        // Execute the entire transaction through the execution strategy
        var response = await strategy.ExecuteAsync(async () =>
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                var user = new ApplicationUser
                {
                    Id = Guid.NewGuid(),
                    UserName = pendingRegistration.Email,
                    Email = pendingRegistration.Email,
                    FullName = pendingRegistration.FullName,
                    AccountType = pendingRegistration.AccountType,
                    IsActive = true,
                    EmailConfirmed = true,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _userManager.CreateAsync(
                    user,
                    pendingRegistration.Password);

                if (!result.Succeeded)
                {
                    var errors = string.Join(
                        "; ",
                        result.Errors.Select(e => e.Description));

                    throw new BadRequestException(
                        $"Registration failed: {errors}");
                }

                var roleName = pendingRegistration.AccountType.ToString();

                if (!await _roleManager.RoleExistsAsync(roleName))
                {
                    var roleResult = await _roleManager.CreateAsync(
                        new ApplicationRole(roleName));

                    if (!roleResult.Succeeded)
                    {
                        var errors = string.Join(
                            "; ",
                            roleResult.Errors.Select(e => e.Description));

                        throw new BadRequestException(
                            $"Role creation failed: {errors}");
                    }
                }

                var roleResultForUser = await _userManager.AddToRoleAsync(
                    user,
                    roleName);

                if (!roleResultForUser.Succeeded)
                {
                    var errors = string.Join(
                        "; ",
                        roleResultForUser.Errors.Select(e => e.Description));

                    throw new BadRequestException(
                        $"Assigning role failed: {errors}");
                }

                var profile = new UserProfile
                {
                    UserId = user.Id,
                    FullName = user.FullName,
                    Email = user.Email,
                    AccountType = user.AccountType,
                    IsActive = true,
                    IsEmailVerified = true
                };

                _context.UserProfiles.Add(profile);

                Guid? professionalProfileId = null;

                if (pendingRegistration.AccountType == UserRole.Professional)
                {
                    var proProfile = new ProfessionalProfile
                    {
                        UserId = user.Id,
                        ProfessionalHeadline = "New Professional",
                        ExperienceYears = 0,
                        VerificationStatus = VerificationStatus.Unverified
                    };

                    _context.ProfessionalProfiles.Add(proProfile);

                    professionalProfileId = proProfile.Id;
                }

                await _context.SaveChangesAsync(cancellationToken);

                var (token, jwtId, expiresAt) =
                    _jwtGenerator.GenerateAccessToken(
                        user,
                        roleName,
                        professionalProfileId);

                var refreshToken = await CreateRefreshTokenAsync(
                    user.Id,
                    jwtId,
                    cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return new AuthResponse
                {
                    UserId = user.Id,
                    Email = user.Email,
                    FullName = user.FullName,
                    Role = roleName,
                    AvatarUrl = user.AvatarUrl,
                    AccessToken = token,
                    RefreshToken = refreshToken.Token,
                    AccessTokenExpiresAt = expiresAt,
                    RefreshTokenExpiresAt = refreshToken.ExpiryDate,
                    ProfessionalProfileId = professionalProfileId
                };
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });

        // Remove pending registration after successful transaction
        _memoryCache.Remove(cacheKey);

        await _auditLogService.LogAsync(
            response.UserId,
            response.Email,
            "UserRegistered",
            nameof(ApplicationUser),
            response.UserId.ToString(),
            $"Registered as {response.Role}");

        return response;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            throw new BadRequestException("Invalid email or password.");
        }

        if (!user.IsActive)
        {
            throw new BadRequestException("Your account has been deactivated. Please contact support.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var primaryRole = roles.FirstOrDefault() ?? user.AccountType.ToString();

        var proProfile = await _context.ProfessionalProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id, cancellationToken);
        var proId = proProfile?.Id;

        var (token, jwtId, expiresAt) = _jwtGenerator.GenerateAccessToken(user, primaryRole, proId);
        var refreshToken = await CreateRefreshTokenAsync(user.Id, jwtId, cancellationToken, request.RememberMe ? 30 : 7);

        await _auditLogService.LogAsync(user.Id, user.Email, "UserLogin", nameof(ApplicationUser), user.Id.ToString());

        return new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            Role = primaryRole,
            AvatarUrl = user.AvatarUrl,
            AccessToken = token,
            RefreshToken = refreshToken.Token,
            AccessTokenExpiresAt = expiresAt,
            RefreshTokenExpiresAt = refreshToken.ExpiryDate,
            ProfessionalProfileId = proId
        };
    }

    public async Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        var principal = _jwtGenerator.GetPrincipalFromExpiredToken(request.AccessToken);
        if (principal == null)
        {
            throw new BadRequestException("Invalid access token.");
        }

        var jti = principal.Claims.FirstOrDefault(c => c.Type == System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti)?.Value;
        var userIdStr = principal.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrEmpty(jti) || !Guid.TryParse(userIdStr, out var userId))
        {
            throw new BadRequestException("Invalid token claims.");
        }

        var storedToken = await _context.RefreshTokens.FirstOrDefaultAsync(r => r.Token == request.RefreshToken, cancellationToken);
        if (storedToken == null)
        {
            throw new BadRequestException("Refresh token does not exist.");
        }

        if (storedToken.IsUsed)
        {
            // Possible token reuse attack - revoke all user tokens
            var userTokens = await _context.RefreshTokens.Where(r => r.UserId == userId).ToListAsync(cancellationToken);
            foreach (var t in userTokens) t.IsRevoked = true;
            await _context.SaveChangesAsync(cancellationToken);
            throw new BadRequestException("Refresh token has already been used. Security violation detected.");
        }

        if (storedToken.IsRevoked)
        {
            throw new BadRequestException("Refresh token has been revoked.");
        }

        if (storedToken.ExpiryDate < DateTime.Now)
        {
            throw new BadRequestException("Refresh token has expired.");
        }

        if (storedToken.JwtId != jti)
        {
            throw new BadRequestException("Refresh token does not match the access token.");
        }

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null || !user.IsActive)
        {
            throw new BadRequestException("User not found or inactive.");
        }

        // Token rotation: mark old as used
        storedToken.IsUsed = true;

        var roles = await _userManager.GetRolesAsync(user);
        var primaryRole = roles.FirstOrDefault() ?? user.AccountType.ToString();

        var proProfile = await _context.ProfessionalProfiles.FirstOrDefaultAsync(p => p.UserId == user.Id, cancellationToken);
        var proId = proProfile?.Id;

        var (newToken, newJwtId, expiresAt) = _jwtGenerator.GenerateAccessToken(user, primaryRole, proId);
        var newRefreshToken = await CreateRefreshTokenAsync(user.Id, newJwtId, cancellationToken);
        storedToken.ReplacedByToken = newRefreshToken.Token;

        await _context.SaveChangesAsync(cancellationToken);

        return new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            Role = primaryRole,
            AvatarUrl = user.AvatarUrl,
            AccessToken = newToken,
            RefreshToken = newRefreshToken.Token,
            AccessTokenExpiresAt = expiresAt,
            RefreshTokenExpiresAt = newRefreshToken.ExpiryDate,
            ProfessionalProfileId = proId
        };
    }

    public async Task RevokeTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        var storedToken = await _context.RefreshTokens.FirstOrDefaultAsync(r => r.Token == token, cancellationToken);
        if (storedToken != null)
        {
            storedToken.IsRevoked = true;
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new NotFoundException(nameof(ApplicationUser), userId);
        }

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new BadRequestException($"Password change failed: {errors}");
        }

        await _auditLogService.LogAsync(user.Id, user.Email, "ChangePassword", nameof(ApplicationUser), user.Id.ToString());
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();
        var user = await _userManager.FindByEmailAsync(email);
        if (user == null)
        {
            throw new NotFoundException("No account found with this email address.");
        }

        var tempPassword = $"Owjify@{RandomNumberGenerator.GetInt32(100000, 1000000)}";

        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        var resetResult = await _userManager.ResetPasswordAsync(user, resetToken, tempPassword);
        if (!resetResult.Succeeded)
        {
            await _userManager.RemovePasswordAsync(user);
            var addResult = await _userManager.AddPasswordAsync(user, tempPassword);
            if (!addResult.Succeeded)
            {
                var errors = string.Join(", ", addResult.Errors.Select(e => e.Description));
                throw new BadRequestException($"Failed to update password: {errors}");
            }
        }

        await _emailService.SendEmailConfirmationAsync(
            user.Email!,
            "OWJIFY - Temporary Password",
            $"Hello {user.FullName},\n\nYour temporary password for OWJIFY is:\n\n{tempPassword}\n\nPlease use this temporary password to log in to your account. After logging in, you can update your password from your account profile settings.\n\nBest regards,\nOWJIFY Team",
            cancellationToken);

        await _auditLogService.LogAsync(user.Id, user.Email, "ForgotPasswordReset", nameof(ApplicationUser), user.Id.ToString(), "Temporary password generated and sent via email.");
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user == null)
        {
            throw new BadRequestException("Invalid password reset request.");
        }

        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new BadRequestException($"Password reset failed: {errors}");
        }

        await _auditLogService.LogAsync(user.Id, user.Email, "ResetPasswordSuccess", nameof(ApplicationUser), user.Id.ToString());
    }

    public async Task<AuthResponse> ConvertToProfessionalAsync(Guid userId, ConvertToProfessionalRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new NotFoundException(nameof(ApplicationUser), userId);
        }

        if (user.AccountType == UserRole.Professional)
        {
            throw new BadRequestException("Account is already a Professional account.");
        }

        // Update user account type
        user.AccountType = UserRole.Professional;
        await _userManager.UpdateAsync(user);

        // Update role
        await _userManager.RemoveFromRoleAsync(user, UserRole.Customer.ToString());
        if (!await _roleManager.RoleExistsAsync(UserRole.Professional.ToString()))
        {
            await _roleManager.CreateAsync(new ApplicationRole(UserRole.Professional.ToString()));
        }
        await _userManager.AddToRoleAsync(user, UserRole.Professional.ToString());

        // Update or create UserProfile
        var userProfile = await _context.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (userProfile != null)
        {
            userProfile.AccountType = UserRole.Professional;
        }

        // Create or get ProfessionalProfile
        var proProfile = await _context.ProfessionalProfiles.FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (proProfile == null)
        {
            proProfile = new ProfessionalProfile
            {
                UserId = user.Id,
                ProfessionalHeadline = request.ProfessionalHeadline,
                ExperienceYears = request.ExperienceYears,
                Biography = request.Biography,
                Location = request.Location,
                HourlyRate = request.HourlyRate,
                ProfessionalDescription = request.ProfessionalDescription,
                VerificationStatus = VerificationStatus.Unverified
            };
            _context.ProfessionalProfiles.Add(proProfile);
            await _context.SaveChangesAsync(cancellationToken);
        }
        else
        {
            proProfile.ProfessionalHeadline = request.ProfessionalHeadline;
            proProfile.ExperienceYears = request.ExperienceYears;
            proProfile.Biography = request.Biography;
            proProfile.Location = request.Location;
            proProfile.HourlyRate = request.HourlyRate;
            proProfile.ProfessionalDescription = request.ProfessionalDescription;
            await _context.SaveChangesAsync(cancellationToken);
        }

        // Assign skills if provided
        if (request.SkillIds != null && request.SkillIds.Count > 0)
        {
            foreach (var sId in request.SkillIds)
            {
                if (!await _context.ProfessionalSkills.AnyAsync(ps => ps.ProfessionalProfileId == proProfile.Id && ps.SkillId == sId, cancellationToken))
                {
                    _context.ProfessionalSkills.Add(new ProfessionalSkill
                    {
                        ProfessionalProfileId = proProfile.Id,
                        SkillId = sId,
                        YearsOfExperience = request.ExperienceYears
                    });
                }
            }
            await _context.SaveChangesAsync(cancellationToken);
        }

        await _auditLogService.LogAsync(user.Id, user.Email, "ConvertToProfessional", nameof(ApplicationUser), user.Id.ToString(), "Converted from Customer to Professional");

        // Issue new token with Professional role
        var (token, jwtId, expiresAt) = _jwtGenerator.GenerateAccessToken(user, UserRole.Professional.ToString(), proProfile.Id);
        var refreshToken = await CreateRefreshTokenAsync(user.Id, jwtId, cancellationToken);

        return new AuthResponse
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            Role = UserRole.Professional.ToString(),
            AvatarUrl = user.AvatarUrl,
            AccessToken = token,
            RefreshToken = refreshToken.Token,
            AccessTokenExpiresAt = expiresAt,
            RefreshTokenExpiresAt = refreshToken.ExpiryDate,
            ProfessionalProfileId = proProfile.Id
        };
    }

    public async Task<UserProfileDto> GetCurrentUserProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users
            .Include(u => u.Profile)
            .Include(u => u.ProfessionalProfile)
                .ThenInclude(p => p!.Skills)
                    .ThenInclude(ps => ps.Skill)
                        .ThenInclude(s => s!.Category)
            .Include(u => u.ProfessionalProfile)
                .ThenInclude(p => p!.PortfolioItems)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user == null)
        {
            throw new NotFoundException(nameof(ApplicationUser), userId);
        }

        var roles = await _userManager.GetRolesAsync(user);
        var primaryRole = roles.FirstOrDefault();
        var dto = MapToUserProfileDto(user);

        if (!string.IsNullOrEmpty(primaryRole) && Enum.TryParse<UserRole>(primaryRole, true, out var parsedRole))
        {
            dto.AccountType = parsedRole;
        }

        return dto;
    }

    private async Task<RefreshToken> CreateRefreshTokenAsync(Guid userId, string jwtId, CancellationToken cancellationToken, int days = 7)
    {
        var refreshToken = new RefreshToken
        {
            UserId = userId,
            Token = _jwtGenerator.GenerateRefreshToken(),
            JwtId = jwtId,
            ExpiryDate = DateTime.UtcNow.AddDays(days),
            CreatedAt = DateTime.UtcNow
        };

        _context.RefreshTokens.Add(refreshToken);
        await _context.SaveChangesAsync(cancellationToken);

        return refreshToken;
    }

    private static UserProfileDto MapToUserProfileDto(ApplicationUser user)
    {
        var dto = new UserProfileDto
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
            UpdatedAt = user.UpdatedAt
        };

        if (user.ProfessionalProfile != null)
        {
            var p = user.ProfessionalProfile;
            dto.ProfessionalProfile = new ProfessionalProfileDto
            {
                Id = p.Id,
                UserId = p.UserId,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                AvatarUrl = user.AvatarUrl,
                ProfessionalHeadline = p.ProfessionalHeadline,
                ExperienceYears = p.ExperienceYears,
                Biography = p.Biography,
                Location = p.Location ?? user.Location,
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

        return dto;
    }
}
