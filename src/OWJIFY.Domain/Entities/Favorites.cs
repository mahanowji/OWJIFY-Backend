using System;
using OWJIFY.Domain.Common;

namespace OWJIFY.Domain.Entities;

public class FavoriteProfessional : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Guid ProfessionalProfileId { get; set; }

    public virtual ApplicationUser? Customer { get; set; }
    public virtual ProfessionalProfile? ProfessionalProfile { get; set; }
}

public class FavoriteAdvertisement : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Guid AdvertisementId { get; set; }

    public virtual ApplicationUser? Customer { get; set; }
    public virtual Advertisement? Advertisement { get; set; }
}
