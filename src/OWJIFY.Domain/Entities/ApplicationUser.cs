using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Identity;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Domain.Entities;

public class ApplicationUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? Location { get; set; }
    public string? AvatarUrl { get; set; }
    public UserRole AccountType { get; set; } = UserRole.Customer;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    public virtual UserProfile? Profile { get; set; }
    public virtual ProfessionalProfile? ProfessionalProfile { get; set; }
    public virtual ICollection<FavoriteProfessional> FavoriteProfessionals { get; set; } = new List<FavoriteProfessional>();
    public virtual ICollection<FavoriteAdvertisement> FavoriteAdvertisements { get; set; } = new List<FavoriteAdvertisement>();
    public virtual ICollection<ServiceRequest> CustomerRequests { get; set; } = new List<ServiceRequest>();
    public virtual ICollection<ConversationParticipant> Conversations { get; set; } = new List<ConversationParticipant>();
    public virtual ICollection<Message> SentMessages { get; set; } = new List<Message>();
    public virtual ICollection<Review> ReviewsWritten { get; set; } = new List<Review>();
    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public virtual ICollection<SupportTicket> SupportTickets { get; set; } = new List<SupportTicket>();
    public virtual ICollection<SupportTicketMessage> TicketMessages { get; set; } = new List<SupportTicketMessage>();
    public virtual ICollection<Report> ReportsSubmitted { get; set; } = new List<Report>();
    public virtual ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public virtual ICollection<FileRecord> UploadedFiles { get; set; } = new List<FileRecord>();
}

public class ApplicationRole : IdentityRole<Guid>
{
    public ApplicationRole() : base() { }
    public ApplicationRole(string roleName) : base(roleName) { }
    public string? Description { get; set; }
}
