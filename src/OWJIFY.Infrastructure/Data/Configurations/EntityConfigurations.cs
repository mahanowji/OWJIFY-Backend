using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OWJIFY.Domain.Entities;

namespace OWJIFY.Infrastructure.Data.Configurations;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(u => u.FullName).HasMaxLength(150).IsRequired();
        builder.Property(u => u.Bio).HasMaxLength(1000);
        builder.Property(u => u.Location).HasMaxLength(200);
        builder.Property(u => u.AvatarUrl).HasMaxLength(500);

        builder.HasOne(u => u.Profile)
            .WithOne(p => p.User)
            .HasForeignKey<UserProfile>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(u => u.ProfessionalProfile)
            .WithOne(p => p.User)
            .HasForeignKey<ProfessionalProfile>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.FullName).HasMaxLength(150).IsRequired();
        builder.Property(p => p.Email).HasMaxLength(150).IsRequired();
        builder.Property(p => p.PhoneNumber).HasMaxLength(30);
        builder.Property(p => p.Bio).HasMaxLength(1000);
        builder.Property(p => p.Location).HasMaxLength(200);
        builder.Property(p => p.AvatarUrl).HasMaxLength(500);
    }
}

public class ProfessionalProfileConfiguration : IEntityTypeConfiguration<ProfessionalProfile>
{
    public void Configure(EntityTypeBuilder<ProfessionalProfile> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.ProfessionalHeadline).HasMaxLength(200);
        builder.Property(p => p.Location).HasMaxLength(200);
        builder.Property(p => p.Biography).HasMaxLength(2000);
        builder.Property(p => p.ProfessionalDescription).HasMaxLength(4000);
        builder.Property(p => p.HourlyRate).HasColumnType("decimal(18,2)");
        builder.Property(p => p.AverageRating).HasDefaultValue(0.0);

        builder.HasIndex(p => p.UserId).IsUnique();
    }
}

public class PortfolioItemConfiguration : IEntityTypeConfiguration<PortfolioItem>
{
    public void Configure(EntityTypeBuilder<PortfolioItem> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Title).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(2000);
        builder.Property(p => p.ImageUrl).HasMaxLength(500).IsRequired();
        builder.Property(p => p.ProjectUrl).HasMaxLength(500);

        builder.HasOne(p => p.ProfessionalProfile)
            .WithMany(pro => pro.PortfolioItems)
            .HasForeignKey(p => p.ProfessionalProfileId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Name).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Slug).HasMaxLength(120).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(1000);
        builder.Property(c => c.Icon).HasMaxLength(100);
        builder.Property(c => c.ImageUrl).HasMaxLength(500);

        builder.HasIndex(c => c.Slug).IsUnique();

        builder.HasOne(c => c.ParentCategory)
            .WithMany(p => p.SubCategories)
            .HasForeignKey(c => c.ParentCategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SkillConfiguration : IEntityTypeConfiguration<Skill>
{
    public void Configure(EntityTypeBuilder<Skill> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Name).HasMaxLength(100).IsRequired();
        builder.Property(s => s.Slug).HasMaxLength(120).IsRequired();
        builder.Property(s => s.Description).HasMaxLength(500);

        builder.HasIndex(s => s.Slug).IsUnique();

        builder.HasOne(s => s.Category)
            .WithMany(c => c.Skills)
            .HasForeignKey(s => s.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ProfessionalSkillConfiguration : IEntityTypeConfiguration<ProfessionalSkill>
{
    public void Configure(EntityTypeBuilder<ProfessionalSkill> builder)
    {
        builder.HasKey(ps => new { ps.ProfessionalProfileId, ps.SkillId });

        builder.HasOne(ps => ps.ProfessionalProfile)
            .WithMany(p => p.Skills)
            .HasForeignKey(ps => ps.ProfessionalProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ps => ps.Skill)
            .WithMany(s => s.ProfessionalSkills)
            .HasForeignKey(ps => ps.SkillId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class AdvertisementConfiguration : IEntityTypeConfiguration<Advertisement>
{
    public void Configure(EntityTypeBuilder<Advertisement> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Title).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Slug).HasMaxLength(250).IsRequired();
        builder.Property(a => a.Description).HasMaxLength(4000).IsRequired();
        builder.Property(a => a.Price).HasColumnType("decimal(18,2)");
        builder.Property(a => a.Location).HasMaxLength(200);
        builder.Property(a => a.RejectionReason).HasMaxLength(1000).IsRequired(false);

        builder.HasIndex(a => a.Slug).IsUnique();

        builder.HasOne(a => a.ProfessionalProfile)
            .WithMany(p => p.Advertisements)
            .HasForeignKey(a => a.ProfessionalProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.Category)
            .WithMany(c => c.Advertisements)
            .HasForeignKey(a => a.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class AdvertisementImageConfiguration : IEntityTypeConfiguration<AdvertisementImage>
{
    public void Configure(EntityTypeBuilder<AdvertisementImage> builder)
    {
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Property(i => i.ImageUrl).HasMaxLength(500).IsRequired();

        builder.HasOne(i => i.Advertisement)
            .WithMany(a => a.Images)
            .HasForeignKey(i => i.AdvertisementId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class AdvertisementSkillConfiguration : IEntityTypeConfiguration<AdvertisementSkill>
{
    public void Configure(EntityTypeBuilder<AdvertisementSkill> builder)
    {
        builder.HasKey(ask => new { ask.AdvertisementId, ask.SkillId });

        builder.HasOne(ask => ask.Advertisement)
            .WithMany(a => a.Skills)
            .HasForeignKey(ask => ask.AdvertisementId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ask => ask.Skill)
            .WithMany(s => s.AdvertisementSkills)
            .HasForeignKey(ask => ask.SkillId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class FavoriteConfiguration : IEntityTypeConfiguration<FavoriteProfessional>, IEntityTypeConfiguration<FavoriteAdvertisement>
{
    public void Configure(EntityTypeBuilder<FavoriteProfessional> builder)
    {
        builder.HasKey(f => f.Id);
        builder.HasIndex(f => new { f.CustomerId, f.ProfessionalProfileId }).IsUnique();

        builder.HasOne(f => f.Customer)
            .WithMany(c => c.FavoriteProfessionals)
            .HasForeignKey(f => f.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.ProfessionalProfile)
            .WithMany(p => p.FavoritedByCustomers)
            .HasForeignKey(f => f.ProfessionalProfileId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<FavoriteAdvertisement> builder)
    {
        builder.HasKey(f => f.Id);
        builder.HasIndex(f => new { f.CustomerId, f.AdvertisementId }).IsUnique();

        builder.HasOne(f => f.Customer)
            .WithMany(c => c.FavoriteAdvertisements)
            .HasForeignKey(f => f.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.Advertisement)
            .WithMany(a => a.FavoritedByCustomers)
            .HasForeignKey(f => f.AdvertisementId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ServiceRequestConfiguration : IEntityTypeConfiguration<ServiceRequest>
{
    public void Configure(EntityTypeBuilder<ServiceRequest> builder)
    {
        builder.HasKey(sr => sr.Id);
        builder.Property(sr => sr.RequestNumber).HasMaxLength(50).IsRequired();
        builder.Property(sr => sr.Title).HasMaxLength(200).IsRequired();
        builder.Property(sr => sr.Description).HasMaxLength(3000).IsRequired();
        builder.Property(sr => sr.Budget).HasColumnType("decimal(18,2)");
        builder.Property(sr => sr.Location).HasMaxLength(200);
        builder.Property(sr => sr.RejectionReason).HasMaxLength(1000);
        builder.Property(sr => sr.CancellationReason).HasMaxLength(1000);

        builder.HasIndex(sr => sr.RequestNumber).IsUnique();

        builder.HasOne(sr => sr.Customer)
            .WithMany(c => c.CustomerRequests)
            .HasForeignKey(sr => sr.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(sr => sr.ProfessionalProfile)
            .WithMany(p => p.ReceivedRequests)
            .HasForeignKey(sr => sr.ProfessionalProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(sr => sr.Advertisement)
            .WithMany(a => a.ServiceRequests)
            .HasForeignKey(sr => sr.AdvertisementId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class MessagingConfiguration : IEntityTypeConfiguration<Conversation>, IEntityTypeConfiguration<ConversationParticipant>, IEntityTypeConfiguration<Message>, IEntityTypeConfiguration<MessageAttachment>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Title).HasMaxLength(200);

        builder.HasOne(c => c.ServiceRequest)
            .WithOne(sr => sr.Conversation)
            .HasForeignKey<Conversation>(c => c.ServiceRequestId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<ConversationParticipant> builder)
    {
        builder.HasKey(cp => cp.Id);
        builder.HasIndex(cp => new { cp.ConversationId, cp.UserId }).IsUnique();

        builder.HasOne(cp => cp.Conversation)
            .WithMany(c => c.Participants)
            .HasForeignKey(cp => cp.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(cp => cp.User)
            .WithMany(u => u.Conversations)
            .HasForeignKey(cp => cp.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Content).HasMaxLength(4000);

        builder.HasOne(m => m.Conversation)
            .WithMany(c => c.Messages)
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(m => m.Sender)
            .WithMany(u => u.SentMessages)
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<MessageAttachment> builder)
    {
        builder.HasKey(ma => ma.Id);
        builder.Property(ma => ma.FileName).HasMaxLength(255).IsRequired();
        builder.Property(ma => ma.FileUrl).HasMaxLength(500).IsRequired();
        builder.Property(ma => ma.ContentType).HasMaxLength(100);

        builder.HasOne(ma => ma.Message)
            .WithMany(m => m.Attachments)
            .HasForeignKey(ma => ma.MessageId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ReviewConfiguration : IEntityTypeConfiguration<Review>, IEntityTypeConfiguration<ReviewReply>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Comment).HasMaxLength(2000).IsRequired();

        builder.HasIndex(r => r.ServiceRequestId).IsUnique();

        builder.HasOne(r => r.ServiceRequest)
            .WithOne(sr => sr.Review)
            .HasForeignKey<Review>(r => r.ServiceRequestId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Customer)
            .WithMany(c => c.ReviewsWritten)
            .HasForeignKey(r => r.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.ProfessionalProfile)
            .WithMany(p => p.Reviews)
            .HasForeignKey(r => r.ProfessionalProfileId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ReviewReply> builder)
    {
        builder.HasKey(rr => rr.Id);
        builder.Property(rr => rr.Content).HasMaxLength(2000).IsRequired();

        builder.HasIndex(rr => rr.ReviewId).IsUnique();

        builder.HasOne(rr => rr.Review)
            .WithOne(r => r.Reply)
            .HasForeignKey<ReviewReply>(rr => rr.ReviewId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(rr => rr.ProfessionalProfile)
            .WithMany()
            .HasForeignKey(rr => rr.ProfessionalProfileId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SupportTicketConfiguration : IEntityTypeConfiguration<SupportTicket>, IEntityTypeConfiguration<SupportTicketMessage>
{
    public void Configure(EntityTypeBuilder<SupportTicket> builder)
    {
        builder.HasKey(st => st.Id);
        builder.Property(st => st.TicketNumber).HasMaxLength(50).IsRequired();
        builder.Property(st => st.Subject).HasMaxLength(200).IsRequired();

        builder.HasIndex(st => st.TicketNumber).IsUnique();

        builder.HasOne(st => st.User)
            .WithMany(u => u.SupportTickets)
            .HasForeignKey(st => st.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(st => st.AssignedOperator)
            .WithMany()
            .HasForeignKey(st => st.AssignedOperatorId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<SupportTicketMessage> builder)
    {
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Content).HasMaxLength(4000).IsRequired();
        builder.Property(m => m.AttachmentUrl).HasMaxLength(500);

        builder.HasOne(m => m.Ticket)
            .WithMany(t => t.Messages)
            .HasForeignKey(m => m.TicketId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(m => m.Sender)
            .WithMany(u => u.TicketMessages)
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.TargetId).HasMaxLength(100).IsRequired();
        builder.Property(r => r.Reason).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Details).HasMaxLength(2000).IsRequired();
        builder.Property(r => r.ModeratorNotes).HasMaxLength(2000);

        builder.HasOne(r => r.Reporter)
            .WithMany(u => u.ReportsSubmitted)
            .HasForeignKey(r => r.ReporterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.AssignedToUser)
            .WithMany()
            .HasForeignKey(r => r.AssignedToUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class SystemConfigurations : IEntityTypeConfiguration<Notification>, IEntityTypeConfiguration<FileRecord>, IEntityTypeConfiguration<ProfessionalVerification>, IEntityTypeConfiguration<RefreshToken>, IEntityTypeConfiguration<AuditLog>, IEntityTypeConfiguration<PlatformSetting>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Title).HasMaxLength(150).IsRequired();
        builder.Property(n => n.Message).HasMaxLength(1000).IsRequired();
        builder.Property(n => n.ReferenceId).HasMaxLength(100);
        builder.Property(n => n.ReferenceType).HasMaxLength(50);

        builder.HasOne(n => n.User)
            .WithMany(u => u.Notifications)
            .HasForeignKey(n => n.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<FileRecord> builder)
    {
        builder.HasKey(f => f.Id);
        builder.Property(f => f.FileName).HasMaxLength(255).IsRequired();
        builder.Property(f => f.StoredFileName).HasMaxLength(255).IsRequired();
        builder.Property(f => f.FilePath).HasMaxLength(500).IsRequired();
        builder.Property(f => f.ContentType).HasMaxLength(100).IsRequired();
        builder.Property(f => f.FileCategory).HasMaxLength(50).IsRequired();

        builder.HasOne(f => f.UploadedByUser)
            .WithMany(u => u.UploadedFiles)
            .HasForeignKey(f => f.UploadedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<ProfessionalVerification> builder)
    {
        builder.HasKey(pv => pv.Id);
        builder.Property(pv => pv.DocumentType).HasMaxLength(100).IsRequired();
        builder.Property(pv => pv.DocumentUrl).HasMaxLength(500).IsRequired();
        builder.Property(pv => pv.ReviewNotes).HasMaxLength(1000);

        builder.HasOne(pv => pv.ProfessionalProfile)
            .WithMany(p => p.VerificationRequests)
            .HasForeignKey(pv => pv.ProfessionalProfileId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(pv => pv.ReviewedByUser)
            .WithMany()
            .HasForeignKey(pv => pv.ReviewedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }

    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.HasKey(rt => rt.Id);
        builder.Property(rt => rt.Token).HasMaxLength(500).IsRequired();
        builder.Property(rt => rt.JwtId).HasMaxLength(100).IsRequired();

        builder.HasIndex(rt => rt.Token).IsUnique();

        builder.HasOne(rt => rt.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(rt => rt.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.HasKey(al => al.Id);
        builder.Property(al => al.Action).HasMaxLength(100).IsRequired();
        builder.Property(al => al.EntityName).HasMaxLength(100).IsRequired();
        builder.Property(al => al.EntityId).HasMaxLength(100).IsRequired();
        builder.Property(al => al.UserEmail).HasMaxLength(150);
        builder.Property(al => al.IpAddress).HasMaxLength(50);
    }

    public void Configure(EntityTypeBuilder<PlatformSetting> builder)
    {
        builder.HasKey(ps => ps.Id);
        builder.Property(ps => ps.Key).HasMaxLength(100).IsRequired();
        builder.Property(ps => ps.Value).HasMaxLength(4000).IsRequired();
        builder.Property(ps => ps.Description).HasMaxLength(500);

        builder.HasIndex(ps => ps.Key).IsUnique();
    }
}
