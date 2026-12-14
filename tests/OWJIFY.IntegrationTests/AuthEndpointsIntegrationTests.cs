
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using OWJIFY.Application.Common.Exceptions;
using OWJIFY.Application.DTOs.Auth;
using OWJIFY.Application.Interfaces.Services;
using OWJIFY.Domain.Entities;
using OWJIFY.Domain.Enums;
using OWJIFY.Infrastructure.Data;
using OWJIFY.Infrastructure.Services;

namespace OWJIFY.UnitTests.Services;

public class AuthServiceTests
{
    private TestFixture CreateFixture()
    {
        return new TestFixture();
    }


    [Fact]
    public async Task Register_WithValidData_ShouldSendVerificationEmail()
    {
        // Arrange
        using var fixture = CreateFixture();

        var request = new RegisterRequest
        {
            FullName = "John Doe",
            Email = "john@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!",
            AccountType = UserRole.Customer
        };

        fixture.UserManager
            .Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync((ApplicationUser?)null);

        // Act
        await fixture.Service.RegisterAsync(request);

        // Assert
        var cacheKey = $"EmailVerification_{request.Email.Trim().ToUpperInvariant()}";

        var exists = fixture.MemoryCache.TryGetValue(
            cacheKey,
            out PendingRegistration? pendingRegistration);

        exists.Should().BeTrue();

        pendingRegistration.Should().NotBeNull();
        pendingRegistration!.Email.Should().Be(request.Email);
        pendingRegistration.FullName.Should().Be(request.FullName);
        pendingRegistration.AccountType.Should().Be(UserRole.Customer);

        pendingRegistration.VerificationCode.Should().HaveLength(6);

        fixture.EmailService.Verify(
            x => x.SendEmailConfirmationAsync(
                request.Email,
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Register_WithExistingEmail_ShouldThrowBadRequestException()
    {
        // Arrange
        using var fixture = CreateFixture();

        var request = new RegisterRequest
        {
            FullName = "John Doe",
            Email = "john@example.com",
            Password = "Password123!",
            ConfirmPassword = "Password123!",
            AccountType = UserRole.Customer
        };

        fixture.UserManager
            .Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync(new ApplicationUser
            {
                Id = Guid.NewGuid(),
                Email = request.Email
            });

        // Act
        var act = async () => await fixture.Service.RegisterAsync(request);

        // Assert
        await act.Should().ThrowAsync<BadRequestException>()
            .WithMessage("*already exists*");

        fixture.EmailService.Verify(
            x => x.SendEmailConfirmationAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Register_WithDifferentPasswords_ShouldThrowBadRequestException()
    {
        // Arrange
        using var fixture = CreateFixture();

        var request = new RegisterRequest
        {
            FullName = "John Doe",
            Email = "john@example.com",
            Password = "Password123!",
            ConfirmPassword = "DifferentPassword123!",
            AccountType = UserRole.Customer
        };

        fixture.UserManager
            .Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync((ApplicationUser?)null);

        // Act
        var act = async () => await fixture.Service.RegisterAsync(request);

        // Assert
        await act.Should().ThrowAsync<BadRequestException>()
            .WithMessage("*do not match*");

        fixture.EmailService.Verify(
            x => x.SendEmailConfirmationAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    // ==========================================
    // LOGIN TESTS
    // ==========================================

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnAuthResponse()
    {
        // Arrange
        using var fixture = CreateFixture();

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "john@example.com",
            UserName = "john@example.com",
            FullName = "John Doe",
            AccountType = UserRole.Customer,
            IsActive = true
        };

        var request = new LoginRequest
        {
            Email = "john@example.com",
            Password = "Password123!",
            RememberMe = false
        };

        fixture.UserManager
            .Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync(user);

        fixture.UserManager
            .Setup(x => x.CheckPasswordAsync(user, request.Password))
            .ReturnsAsync(true);

        fixture.UserManager
            .Setup(x => x.GetRolesAsync(user))
            .ReturnsAsync(new List<string>
            {
                UserRole.Customer.ToString()
            });

        fixture.JwtGenerator
            .Setup(x => x.GenerateAccessToken(
                user,
                UserRole.Customer.ToString(),
                null))
            .Returns((
                "access-token",
                "jwt-id",
                DateTime.UtcNow.AddMinutes(15)));

        fixture.JwtGenerator
            .Setup(x => x.GenerateRefreshToken())
            .Returns("refresh-token");

        // Act
        var response = await fixture.Service.LoginAsync(request);

        // Assert
        response.Should().NotBeNull();
        response.UserId.Should().Be(user.Id);
        response.Email.Should().Be(user.Email);
        response.FullName.Should().Be(user.FullName);
        response.Role.Should().Be(UserRole.Customer.ToString());

        response.AccessToken.Should().Be("access-token");
        response.RefreshToken.Should().Be("refresh-token");

        response.AccessTokenExpiresAt.Should().BeAfter(DateTime.UtcNow);

        var savedRefreshToken = await fixture.Context.RefreshTokens
            .FirstOrDefaultAsync(x => x.UserId == user.Id);

        savedRefreshToken.Should().NotBeNull();
        savedRefreshToken!.Token.Should().Be("refresh-token");
    }

    [Fact]
    public async Task Login_WithInvalidPassword_ShouldThrowBadRequestException()
    {
        // Arrange
        using var fixture = CreateFixture();

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "john@example.com",
            IsActive = true
        };

        var request = new LoginRequest
        {
            Email = "john@example.com",
            Password = "WrongPassword123!"
        };

        fixture.UserManager
            .Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync(user);

        fixture.UserManager
            .Setup(x => x.CheckPasswordAsync(user, request.Password))
            .ReturnsAsync(false);

        // Act
        var act = async () => await fixture.Service.LoginAsync(request);

        // Assert
        await act.Should().ThrowAsync<BadRequestException>()
            .WithMessage("*Invalid email or password*");
    }

    [Fact]
    public async Task Login_WithNonExistingEmail_ShouldThrowBadRequestException()
    {
        // Arrange
        using var fixture = CreateFixture();

        var request = new LoginRequest
        {
            Email = "unknown@example.com",
            Password = "Password123!"
        };

        fixture.UserManager
            .Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync((ApplicationUser?)null);

        // Act
        var act = async () => await fixture.Service.LoginAsync(request);

        // Assert
        await act.Should().ThrowAsync<BadRequestException>()
            .WithMessage("*Invalid email or password*");
    }

    [Fact]
    public async Task Login_WithInactiveAccount_ShouldThrowBadRequestException()
    {
        // Arrange
        using var fixture = CreateFixture();

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "john@example.com",
            IsActive = false
        };

        var request = new LoginRequest
        {
            Email = "john@example.com",
            Password = "Password123!"
        };

        fixture.UserManager
            .Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync(user);

        fixture.UserManager
            .Setup(x => x.CheckPasswordAsync(user, request.Password))
            .ReturnsAsync(true);

        // Act
        var act = async () => await fixture.Service.LoginAsync(request);

        // Assert
        await act.Should().ThrowAsync<BadRequestException>()
            .WithMessage("*deactivated*");
    }

    // ==========================================
    // TEST FIXTURE
    // ==========================================

    private sealed class TestFixture : IDisposable
    {
        public ApplicationDbContext Context { get; }

        public Mock<UserManager<ApplicationUser>> UserManager { get; }

        public Mock<RoleManager<ApplicationRole>> RoleManager { get; }

        public Mock<IJwtTokenGenerator> JwtGenerator { get; }

        public Mock<IAuditLogService> AuditLogService { get; }

        public Mock<IEmailService> EmailService { get; }

        public MemoryCache MemoryCache { get; }

        public AuthService Service { get; }

        public TestFixture()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            Context = new ApplicationDbContext(options);

            var userStore = new Mock<IUserStore<ApplicationUser>>();

            UserManager = new Mock<UserManager<ApplicationUser>>(
                userStore.Object,
                Options.Create(new IdentityOptions()),
                new PasswordHasher<ApplicationUser>(),
                Array.Empty<IUserValidator<ApplicationUser>>(),
                Array.Empty<IPasswordValidator<ApplicationUser>>(),
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                null!,
                Mock.Of<ILogger<UserManager<ApplicationUser>>>());

            var roleStore = new Mock<IRoleStore<ApplicationRole>>();

            RoleManager = new Mock<RoleManager<ApplicationRole>>(
                roleStore.Object,
                Array.Empty<IRoleValidator<ApplicationRole>>(),
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                Mock.Of<ILogger<RoleManager<ApplicationRole>>>());

            JwtGenerator = new Mock<IJwtTokenGenerator>();

            AuditLogService = new Mock<IAuditLogService>();

            EmailService = new Mock<IEmailService>();

            MemoryCache = new MemoryCache(new MemoryCacheOptions());

            Service = new AuthService(
                UserManager.Object,
                RoleManager.Object,
                Context,
                JwtGenerator.Object,
                AuditLogService.Object,
                MemoryCache,
                EmailService.Object);
        }

        public void Dispose()
        {
            Context.Dispose();
            MemoryCache.Dispose();
        }
    }
}
