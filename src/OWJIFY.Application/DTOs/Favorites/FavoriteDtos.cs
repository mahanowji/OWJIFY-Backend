using System;
using OWJIFY.Application.DTOs.Advertisements;
using OWJIFY.Application.DTOs.Profile;

namespace OWJIFY.Application.DTOs.Favorites;

public class FavoriteProfessionalDto
{
    public Guid Id { get; set; }
    public Guid ProfessionalProfileId { get; set; }
    public ProfessionalProfileDto Professional { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}

public class FavoriteAdvertisementDto
{
    public Guid Id { get; set; }
    public Guid AdvertisementId { get; set; }
    public AdvertisementDto Advertisement { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}
