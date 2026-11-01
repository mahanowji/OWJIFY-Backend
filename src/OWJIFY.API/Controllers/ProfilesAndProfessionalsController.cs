using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OWJIFY.Application.DTOs.Categories;
using OWJIFY.Application.DTOs.Files;
using OWJIFY.Application.DTOs.Profile;
using OWJIFY.Application.Interfaces.Services;

namespace OWJIFY.API.Controllers;

public class ProfilesController : BaseApiController
{
    private readonly IProfileService _profileService;

    public ProfilesController(IProfileService profileService)
    {
        _profileService = profileService;
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetMyProfile(CancellationToken cancellationToken)
    {
        var profile = await _profileService.GetProfileAsync(CurrentUserId, cancellationToken);
        return OkResponse(profile);
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var updated = await _profileService.UpdateProfileAsync(CurrentUserId, request, cancellationToken);
        return OkResponse(updated, "Profile updated successfully.");
    }

    [Authorize]
    [HttpPost("avatar")]
    public async Task<IActionResult> UpdateAvatar([FromBody] string avatarUrl, CancellationToken cancellationToken)
    {
        var url = await _profileService.UpdateAvatarAsync(CurrentUserId, avatarUrl, cancellationToken);
        return OkResponse(new { avatarUrl = url }, "Avatar updated successfully.");
    }

    [Authorize(Roles = "Professional,Admin")]
    [HttpPut("professional")]
    public async Task<IActionResult> UpdateProfessionalProfile([FromBody] UpdateProfessionalProfileRequest request, CancellationToken cancellationToken)
    {
        var pro = await _profileService.UpdateProfessionalProfileAsync(CurrentUserId, request, cancellationToken);
        return OkResponse(pro, "Professional profile updated successfully.");
    }

    [HttpGet("{userId:guid}")]
    public async Task<IActionResult> GetProfileByUserId(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await _profileService.GetProfileAsync(userId, cancellationToken);
        return OkResponse(profile);
    }

    [HttpGet("professional/{professionalProfileId:guid}/portfolio")]
    public async Task<IActionResult> GetPortfolioItems(Guid professionalProfileId, CancellationToken cancellationToken)
    {
        var items = await _profileService.GetPortfolioItemsAsync(professionalProfileId, cancellationToken);
        return OkResponse(items);
    }

    [Authorize(Roles = "Professional,Admin")]
    [HttpPost("portfolio")]
    public async Task<IActionResult> AddPortfolioItem([FromBody] CreatePortfolioItemRequest request, CancellationToken cancellationToken)
    {
        var item = await _profileService.AddPortfolioItemAsync(CurrentUserId, request, cancellationToken);
        return OkResponse(item, "Portfolio item added successfully.");
    }

    [Authorize(Roles = "Professional,Admin")]
    [HttpPut("portfolio/{id:guid}")]
    public async Task<IActionResult> UpdatePortfolioItem(Guid id, [FromBody] UpdatePortfolioItemRequest request, CancellationToken cancellationToken)
    {
        var item = await _profileService.UpdatePortfolioItemAsync(CurrentUserId, id, request, cancellationToken);
        return OkResponse(item, "Portfolio item updated successfully.");
    }

    [Authorize(Roles = "Professional,Admin")]
    [HttpDelete("portfolio/{id:guid}")]
    public async Task<IActionResult> DeletePortfolioItem(Guid id, CancellationToken cancellationToken)
    {
        await _profileService.DeletePortfolioItemAsync(CurrentUserId, id, cancellationToken);
        return OkResponse("Portfolio item deleted successfully.");
    }
}

public class ProfessionalsController : BaseApiController
{
    private readonly IProfessionalService _professionalService;

    public ProfessionalsController(IProfessionalService professionalService)
    {
        _professionalService = professionalService;
    }

    [HttpGet]
    public async Task<IActionResult> SearchProfessionals(
        [FromQuery] string? searchTerm,
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? skillId,
        [FromQuery] string? city,
        [FromQuery] int? minExperience,
        [FromQuery] double? minRating,
        [FromQuery] string? sortBy,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await _professionalService.SearchProfessionalsAsync(
            searchTerm, categoryId, skillId, city, minExperience, minRating, sortBy, pageNumber, pageSize, cancellationToken);

        return OkResponse(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var pro = await _professionalService.GetProfessionalByIdAsync(id, cancellationToken);
        return OkResponse(pro);
    }

    [HttpGet("user/{userId:guid}")]
    public async Task<IActionResult> GetByUserId(Guid userId, CancellationToken cancellationToken)
    {
        var pro = await _professionalService.GetProfessionalByUserIdAsync(userId, cancellationToken);
        return OkResponse(pro);
    }

    [HttpGet("featured")]
    public async Task<IActionResult> GetFeatured([FromQuery] int count = 6, CancellationToken cancellationToken = default)
    {
        var pros = await _professionalService.GetFeaturedProfessionalsAsync(count, cancellationToken);
        return OkResponse(pros);
    }

    [HttpGet("recently-joined")]
    public async Task<IActionResult> GetRecentlyJoined([FromQuery] int count = 6, CancellationToken cancellationToken = default)
    {
        var pros = await _professionalService.GetRecentlyJoinedProfessionalsAsync(count, cancellationToken);
        return OkResponse(pros);
    }

    [Authorize(Roles = "Professional")]
    [HttpPost("verify")]
    public async Task<IActionResult> SubmitVerification([FromBody] SubmitVerificationRequest request, CancellationToken cancellationToken)
    {
        var res = await _professionalService.SubmitVerificationAsync(CurrentUserId, request, cancellationToken);
        return OkResponse(res, "Verification submitted successfully.");
    }

    [Authorize(Roles = "Professional")]
    [HttpPost("skills")]
    public async Task<IActionResult> AssignSkills([FromBody] List<AssignSkillRequest> skills, CancellationToken cancellationToken)
    {
        await _professionalService.AssignSkillsAsync(CurrentUserId, skills, cancellationToken);
        return OkResponse("Skills updated successfully.");
    }

    [Authorize(Roles = "Professional")]
    [HttpDelete("skills/{skillId:guid}")]
    public async Task<IActionResult> RemoveSkill(Guid skillId, CancellationToken cancellationToken)
    {
        await _professionalService.RemoveSkillAsync(CurrentUserId, skillId, cancellationToken);
        return OkResponse("Skill removed successfully.");
    }
}
