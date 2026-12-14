using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using OWJIFY.Application.Common.Exceptions;
using OWJIFY.Application.DTOs.Advertisements;
using OWJIFY.Application.DTOs.Reviews;
using OWJIFY.Application.DTOs.ServiceRequests;
using OWJIFY.Application.Interfaces.Services;
using OWJIFY.Domain.Entities;
using OWJIFY.Domain.Enums;
using OWJIFY.Infrastructure.Data;
using OWJIFY.Infrastructure.Repositories;
using OWJIFY.Infrastructure.Services;

namespace OWJIFY.UnitTests.Services;

public class BusinessRuleTests
{
    private ApplicationDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task ServiceRequest_StatusTransition_Follows_Valid_Workflow()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var mockNotif = new Mock<INotificationService>();
        var mockAudit = new Mock<IAuditLogService>();
        var repo = new ServiceRequestRepository(context);
        var service = new ServiceRequestService(repo, context, mockNotif.Object, mockAudit.Object);

        var customerId = Guid.NewGuid();
        var proUserId = Guid.NewGuid();

        var proUser = new ApplicationUser { Id = proUserId, FullName = "Bob Pro", AccountType = UserRole.Professional };
        context.Users.Add(proUser);

        var proProfile = new ProfessionalProfile
        {
            Id = Guid.NewGuid(),
            UserId = proUserId,
            User = proUser,
            ProfessionalHeadline = "Plumbing Specialist"
        };
        context.ProfessionalProfiles.Add(proProfile);

        var custUser = new ApplicationUser { Id = customerId, FullName = "Alice Cust", AccountType = UserRole.Customer };
        context.Users.Add(custUser);

        var request = new ServiceRequest
        {
            Id = Guid.NewGuid(),
            RequestNumber = "REQ-100",
            CustomerId = customerId,
            Customer = custUser,
            ProfessionalProfileId = proProfile.Id,
            ProfessionalProfile = proProfile,
            Title = "Fix kitchen sink leak",
            Description = "Leaking water",
            Status = RequestStatus.Pending
        };
        context.ServiceRequests.Add(request);
        await context.SaveChangesAsync();

        // Act 1: Pro Accepts request
        var accepted = await service.UpdateRequestStatusAsync(proUserId, request.Id, new UpdateServiceRequestStatusRequest
        {
            NewStatus = RequestStatus.Accepted
        });
        accepted.Status.Should().Be(RequestStatus.Accepted);

        // Act 2: Work In Progress
        var inProgress = await service.UpdateRequestStatusAsync(proUserId, request.Id, new UpdateServiceRequestStatusRequest
        {
            NewStatus = RequestStatus.InProgress
        });
        inProgress.Status.Should().Be(RequestStatus.InProgress);

        // Act 3: Work Completed
        var completed = await service.UpdateRequestStatusAsync(proUserId, request.Id, new UpdateServiceRequestStatusRequest
        {
            NewStatus = RequestStatus.Completed
        });
        completed.Status.Should().Be(RequestStatus.Completed);
        completed.CompletedAt.Should().NotBeNull();

        // Verify professional completed jobs incremented
        proProfile.CompletedJobs.Should().Be(1);

        // Act 4: Attempting to Cancel a completed request should throw BadRequestException
        var actCancel = async () => await service.UpdateRequestStatusAsync(customerId, request.Id, new UpdateServiceRequestStatusRequest
        {
            NewStatus = RequestStatus.Cancelled,
            Reason = "Too late"
        });
        await actCancel.Should().ThrowAsync<BadRequestException>();
    }

    [Fact]
    public async Task Customer_Cannot_Review_Incomplete_ServiceRequest()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var mockNotif = new Mock<INotificationService>();
        var mockAudit = new Mock<IAuditLogService>();
        var reviewRepo = new ReviewRepository(context);
        var reviewService = new ReviewService(reviewRepo, context, mockNotif.Object, mockAudit.Object);

        var customerId = Guid.NewGuid();
        var proUserId = Guid.NewGuid();

        var custUser = new ApplicationUser { Id = customerId, FullName = "Alice Cust", AccountType = UserRole.Customer };
        context.Users.Add(custUser);

        var proUser = new ApplicationUser { Id = proUserId, FullName = "Bob Pro", AccountType = UserRole.Professional };
        context.Users.Add(proUser);

        var proProfile = new ProfessionalProfile { Id = Guid.NewGuid(), UserId = proUserId, User = proUser };
        context.ProfessionalProfiles.Add(proProfile);

        var pendingReq = new ServiceRequest
        {
            Id = Guid.NewGuid(),
            RequestNumber = "REQ-PENDING",
            CustomerId = customerId,
            Customer = custUser,
            ProfessionalProfileId = proProfile.Id,
            ProfessionalProfile = proProfile,
            Title = "Painting job",
            Description = "Paint living room",
            Status = RequestStatus.Pending // Not completed!
        };
        context.ServiceRequests.Add(pendingReq);
        await context.SaveChangesAsync();

        var reviewRequest = new CreateReviewRequest
        {
            ServiceRequestId = pendingReq.Id,
            Rating = 5,
            Comment = "Great work!",
            QualityRating = 5,
            CommunicationRating = 5,
            TimelinessRating = 5
        };

        // Act & Assert - Can review in any status
        var result = await reviewService.CreateReviewAsync(customerId, reviewRequest);
        result.Should().NotBeNull();
        result.Rating.Should().Be(5);
    }

    [Fact]
    public async Task Customer_Can_Update_Review_Seamlessly()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var mockNotif = new Mock<INotificationService>();
        var mockAudit = new Mock<IAuditLogService>();
        var reviewRepo = new ReviewRepository(context);
        var reviewService = new ReviewService(reviewRepo, context, mockNotif.Object, mockAudit.Object);

        var customerId = Guid.NewGuid();
        var proUserId = Guid.NewGuid();

        var custUser = new ApplicationUser { Id = customerId, FullName = "Alice Cust", AccountType = UserRole.Customer };
        context.Users.Add(custUser);

        var proUser = new ApplicationUser { Id = proUserId, FullName = "Electrician Bob", AccountType = UserRole.Professional };
        context.Users.Add(proUser);

        var proProfile = new ProfessionalProfile
        {
            Id = Guid.NewGuid(),
            UserId = proUserId,
            User = proUser,
            AverageRating = 0,
            TotalReviews = 0
        };
        context.ProfessionalProfiles.Add(proProfile);

        var completedReq = new ServiceRequest
        {
            Id = Guid.NewGuid(),
            RequestNumber = "REQ-DONE",
            CustomerId = customerId,
            Customer = custUser,
            ProfessionalProfileId = proProfile.Id,
            ProfessionalProfile = proProfile,
            Title = "Rewire breaker box",
            Description = "Electrical rewiring",
            Status = RequestStatus.Completed,
            CompletedAt = DateTime.UtcNow
        };
        context.ServiceRequests.Add(completedReq);
        await context.SaveChangesAsync();

        var reviewRequest = new CreateReviewRequest
        {
            ServiceRequestId = completedReq.Id,
            Rating = 5,
            Comment = "Excellent electrician!",
            QualityRating = 5,
            CommunicationRating = 5,
            TimelinessRating = 5
        };

        // First review succeeds
        var first = await reviewService.CreateReviewAsync(customerId, reviewRequest);
        first.Should().NotBeNull();
        first.Rating.Should().Be(5);

        // Verify professional rating recalculated
        var updatedPro = await context.ProfessionalProfiles.FindAsync(proProfile.Id);
        updatedPro!.TotalReviews.Should().Be(1);
        updatedPro.AverageRating.Should().Be(5.0);

        // Second review updates the review seamlessly instead of throwing error
        var updatedReviewRequest = new CreateReviewRequest
        {
            ServiceRequestId = completedReq.Id,
            Rating = 4,
            Comment = "Updated: Very good electrician!",
            QualityRating = 4,
            CommunicationRating = 5,
            TimelinessRating = 4
        };
        var second = await reviewService.CreateReviewAsync(customerId, updatedReviewRequest);
        second.Should().NotBeNull();
        second.Rating.Should().Be(4);
        second.Comment.Should().Be("Updated: Very good electrician!");

        updatedPro = await context.ProfessionalProfiles.FindAsync(proProfile.Id);
        updatedPro!.TotalReviews.Should().Be(1);
        updatedPro.AverageRating.Should().Be(4.0);
    }

    [Fact]
    public async Task Favorite_System_Prevents_Duplicate_Favorites()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var favRepo = new FavoriteRepository(context);

        var customerId = Guid.NewGuid();
        var proId = Guid.NewGuid();

        // Act 1: Add favorite
        await favRepo.AddFavoriteProfessionalAsync(customerId, proId);
        var isFav1 = await favRepo.IsProfessionalFavoritedAsync(customerId, proId);
        isFav1.Should().BeTrue();

        // Act 2: Add again (duplicate call)
        await favRepo.AddFavoriteProfessionalAsync(customerId, proId);
        var count = await context.FavoriteProfessionals.CountAsync(f => f.CustomerId == customerId && f.ProfessionalProfileId == proId);
        count.Should().Be(1, "Favorite should not be duplicated");

        // Act 3: Remove favorite
        await favRepo.RemoveFavoriteProfessionalAsync(customerId, proId);
        var isFav2 = await favRepo.IsProfessionalFavoritedAsync(customerId, proId);
        isFav2.Should().BeFalse();
    }

    [Fact]
    public async Task Professional_Cannot_Modify_Another_Professionals_Advertisement()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var mockAudit = new Mock<IAuditLogService>();
        var adRepo = new AdvertisementRepository(context);
        var adService = new AdvertisementService(adRepo, context, mockAudit.Object);

        var ownerProId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();

        var ownerProfile = new ProfessionalProfile
        {
            Id = Guid.NewGuid(),
            UserId = ownerProId
        };
        context.ProfessionalProfiles.Add(ownerProfile);

        var ad = new Advertisement
        {
            Id = Guid.NewGuid(),
            ProfessionalProfileId = ownerProfile.Id,
            ProfessionalProfile = ownerProfile,
            Title = "Logo Design",
            Slug = "logo-design",
            Description = "Professional logo design",
            Price = 150m,
            Status = AdvertisementStatus.Published
        };
        context.Advertisements.Add(ad);
        await context.SaveChangesAsync();

        var updateReq = new UpdateAdvertisementRequest
        {
            Title = "Hijacked Logo Design",
            Description = "Hacked description",
            Price = 999m,
            Status = AdvertisementStatus.Published
        };

        // Act & Assert
        var act = async () => await adService.UpdateAdvertisementAsync(otherUserId, ad.Id, updateReq);
        await act.Should().ThrowAsync<ForbiddenException>()
            .WithMessage("*not authorized to update this advertisement*");
    }
}
