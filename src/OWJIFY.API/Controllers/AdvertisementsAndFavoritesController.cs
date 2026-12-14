using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OWJIFY.Application.DTOs.Advertisements;
using OWJIFY.Application.Interfaces.Services;
using OWJIFY.Domain.Enums;

namespace OWJIFY.API.Controllers;

public class AdvertisementsController : BaseApiController
{
    private readonly IAdvertisementService _adService;

    public AdvertisementsController(IAdvertisementService adService)
    {
        _adService = adService;
    }

    [HttpGet]
    public async Task<IActionResult> SearchAdvertisements([FromQuery] AdvertisementFilterParams filters, CancellationToken cancellationToken)
    {
        var result = await _adService.SearchAdvertisementsAsync(filters, cancellationToken);
        return OkResponse(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var ad = await _adService.GetAdvertisementByIdAsync(id, cancellationToken);
        return OkResponse(ad);
    }

    [HttpGet("slug/{slug}")]
    public async Task<IActionResult> GetBySlug(string slug, CancellationToken cancellationToken)
    {
        var ad = await _adService.GetAdvertisementBySlugAsync(slug, cancellationToken);
        return OkResponse(ad);
    }

    [Authorize(Roles = "Professional")]
    [HttpGet("my")]
    public async Task<IActionResult> GetMyAdvertisements(CancellationToken cancellationToken)
    {
        var ads = await _adService.GetMyAdvertisementsAsync(CurrentUserId, cancellationToken);
        return OkResponse(ads);
    }

    [HttpGet("professional/{professionalProfileId:guid}")]
    public async Task<IActionResult> GetByProfessional(Guid professionalProfileId, CancellationToken  cancellationToken)
    {
        var ads = await _adService.GetByProfessionalIdAsync(professionalProfileId, cancellationToken);
        return OkResponse(ads);
    }

    [Authorize(Roles = "Professional")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAdvertisementRequest request, CancellationToken cancellationToken)
    {
        var ad = await _adService.CreateAdvertisementAsync(CurrentUserId, request, cancellationToken);
        return OkResponse(ad, "Advertisement created successfully.");
    }

    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAdvertisementRequest request, CancellationToken cancellationToken)
    {
        var ad = await _adService.UpdateAdvertisementAsync(CurrentUserId, id, request, cancellationToken);
        return OkResponse(ad, "Advertisement updated successfully.");
    }

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _adService.DeleteAdvertisementAsync(CurrentUserId, id, cancellationToken);
        return OkResponse("Advertisement deleted successfully.");
    }

    [Authorize]
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> ChangeStatus(Guid id, [FromBody] ChangeAdvertisementStatusRequest request, CancellationToken cancellationToken)
    {
        await _adService.ChangeAdvertisementStatusAsync(CurrentUserId, id, request.Status, request.RejectionReason, cancellationToken);
        return OkResponse("Advertisement status updated successfully.");
    }
}

public class FavoritesController : BaseApiController
{
    private readonly IFavoriteService _favoriteService;

    public FavoritesController(IFavoriteService favoriteService)
    {
        _favoriteService = favoriteService;
    }

    [Authorize]
    [HttpPost("professionals/{professionalProfileId:guid}")]
    public async Task<IActionResult> ToggleFavoriteProfessional(Guid professionalProfileId, CancellationToken cancellationToken)
    {
        var isFavorited = await _favoriteService.ToggleFavoriteProfessionalAsync(CurrentUserId, professionalProfileId, cancellationToken);
        return OkResponse(new { isFavorited }, isFavorited ? "Professional added to favorites." : "Professional removed from favorites.");
    }

    [Authorize]
    [HttpGet("professionals")]
    public async Task<IActionResult> GetFavoriteProfessionals(CancellationToken cancellationToken)
    {
        var list = await _favoriteService.GetFavoriteProfessionalsAsync(CurrentUserId, cancellationToken);
        return OkResponse(list);
    }

    [Authorize]
    [HttpGet("professionals/{professionalProfileId:guid}/check")]
    public async Task<IActionResult> IsProfessionalFavorited(Guid professionalProfileId, CancellationToken cancellationToken)
    {
        var isFavorited = await _favoriteService.IsProfessionalFavoritedAsync(CurrentUserId, professionalProfileId, cancellationToken);
        return OkResponse(new { isFavorited });
    }

    [Authorize]
    [HttpPost("advertisements/{advertisementId:guid}")]
    public async Task<IActionResult> ToggleFavoriteAdvertisement(Guid advertisementId, CancellationToken cancellationToken)
    {
        var isFavorited = await _favoriteService.ToggleFavoriteAdvertisementAsync(CurrentUserId, advertisementId, cancellationToken);
        return OkResponse(new { isFavorited }, isFavorited ? "Advertisement added to favorites." : "Advertisement removed from favorites.");
    }

    [Authorize]
    [HttpGet("advertisements")]
    public async Task<IActionResult> GetFavoriteAdvertisements(CancellationToken cancellationToken)
    {
        var list = await _favoriteService.GetFavoriteAdvertisementsAsync(CurrentUserId, cancellationToken);
        return OkResponse(list);
    }

    [Authorize]
    [HttpGet("advertisements/{advertisementId:guid}/check")]
    public async Task<IActionResult> IsAdvertisementFavorited(Guid advertisementId, CancellationToken cancellationToken)
    {
        var isFavorited = await _favoriteService.IsAdvertisementFavoritedAsync(CurrentUserId, advertisementId, cancellationToken);
        return OkResponse(new { isFavorited });
    }
}
