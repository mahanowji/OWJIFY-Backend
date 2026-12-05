using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OWJIFY.Domain.Entities;
using OWJIFY.Domain.Enums;

namespace OWJIFY.Infrastructure.Data;

public static class DbInitializer
{
    public static async Task SeedDatabaseAsync(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager)
    {
        // Ensure database tables exist
        if (context.Database.IsRelational())
        {
            await context.Database.MigrateAsync();

            try
            {
                // Auto-repair missing RejectionReason column if database was initialized before this property was added
                await context.Database.ExecuteSqlRawAsync(@"
                    IF EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Advertisements')
                    BEGIN
                        IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'Advertisements' AND COLUMN_NAME = 'RejectionReason')
                        BEGIN
                            ALTER TABLE [Advertisements] ADD [RejectionReason] nvarchar(1000) NULL;
                        END
                    END
                ");
            }
            catch
            {
                // Ignore for non-SQL Server providers or in-memory test databases
            }
        }
        else
        {
            await context.Database.EnsureCreatedAsync();
        }

        // 1. Seed Roles
        var roles = new[] { UserRole.Admin.ToString(), UserRole.Operator.ToString(), UserRole.Customer.ToString(), UserRole.Professional.ToString() };
        foreach (var roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new ApplicationRole(roleName) { Description = $"{roleName} platform role" });
            }
        }

        // 2. Seed Admin User
        var adminEmail = "admin@owjify.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "System Administrator",
                AccountType = UserRole.Admin,
                IsActive = true,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };
            await userManager.CreateAsync(adminUser, "Admin123!");
            await userManager.AddToRoleAsync(adminUser, UserRole.Admin.ToString());

            context.UserProfiles.Add(new UserProfile
            {
                UserId = adminUser.Id,
                FullName = adminUser.FullName,
                Email = adminUser.Email,
                AccountType = UserRole.Admin,
                IsActive = true,
                IsEmailVerified = true
            });
        }

        // 3. Seed Operator User
        var opEmail = "operator@owjify.com";
        var opUser = await userManager.FindByEmailAsync(opEmail);
        if (opUser == null)
        {
            opUser = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = opEmail,
                Email = opEmail,
                FullName = "Support Operator",
                AccountType = UserRole.Operator,
                IsActive = true,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };
            await userManager.CreateAsync(opUser, "Operator123!");
            await userManager.AddToRoleAsync(opUser, UserRole.Operator.ToString());

            context.UserProfiles.Add(new UserProfile
            {
                UserId = opUser.Id,
                FullName = opUser.FullName,
                Email = opUser.Email,
                AccountType = UserRole.Operator,
                IsActive = true,
                IsEmailVerified = true
            });
        }

        // 4. Seed Customer User
        var custEmail = "customer@owjify.com";
        var custUser = await userManager.FindByEmailAsync(custEmail);
        if (custUser == null)
        {
            custUser = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = custEmail,
                Email = custEmail,
                FullName = "Sarah Jenkins",
                PhoneNumber = "+1-555-0199",
                Location = "New York, USA",
                Bio = "Product manager looking for top-tier freelancers and development services.",
                AccountType = UserRole.Customer,
                IsActive = true,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow.AddMonths(-2)
            };
            await userManager.CreateAsync(custUser, "Customer123!");
            await userManager.AddToRoleAsync(custUser, UserRole.Customer.ToString());

            context.UserProfiles.Add(new UserProfile
            {
                UserId = custUser.Id,
                FullName = custUser.FullName,
                Email = custUser.Email,
                PhoneNumber = custUser.PhoneNumber,
                Location = custUser.Location,
                Bio = custUser.Bio,
                AccountType = UserRole.Customer,
                IsActive = true,
                IsEmailVerified = true
            });
        }

        // 5. Seed Professional User
        var proEmail = "pro@owjify.com";
        var proUser = await userManager.FindByEmailAsync(proEmail);
        ProfessionalProfile? proProfile = null;
        if (proUser == null)
        {
            proUser = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = proEmail,
                Email = proEmail,
                FullName = "David Miller",
                PhoneNumber = "+1-555-0144",
                Location = "San Francisco, USA",
                Bio = "Senior Full Stack & Cloud Architect with 10+ years building mission-critical enterprise systems.",
                AccountType = UserRole.Professional,
                IsActive = true,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow.AddMonths(-6)
            };
            await userManager.CreateAsync(proUser, "Pro123!");
            await userManager.AddToRoleAsync(proUser, UserRole.Professional.ToString());

            context.UserProfiles.Add(new UserProfile
            {
                UserId = proUser.Id,
                FullName = proUser.FullName,
                Email = proUser.Email,
                PhoneNumber = proUser.PhoneNumber,
                Location = proUser.Location,
                Bio = proUser.Bio,
                AccountType = UserRole.Professional,
                IsActive = true,
                IsEmailVerified = true
            });

            proProfile = new ProfessionalProfile
            {
                UserId = proUser.Id,
                ProfessionalHeadline = "Senior Full Stack Architect | .NET & React Specialist",
                ExperienceYears = 10,
                Biography = "I have helped dozens of startups and enterprises design and implement high-performance, resilient backends with ASP.NET Core and modern frontends with React and TypeScript.",
                ProfessionalDescription = "Full stack application development, API design, Clean Architecture, cloud migrations, database optimization, and real-time solutions.",
                Location = "San Francisco, CA",
                HourlyRate = 85.00m,
                VerificationStatus = VerificationStatus.Verified,
                AverageRating = 5.0,
                TotalReviews = 1,
                CompletedJobs = 1,
                CreatedAt = DateTime.UtcNow.AddMonths(-6)
            };
            context.ProfessionalProfiles.Add(proProfile);
            await context.SaveChangesAsync();
        }
        else
        {
            proProfile = await context.ProfessionalProfiles.FirstOrDefaultAsync(p => p.UserId == proUser.Id);
        }

        // 6. Seed Categories
        if (!context.Categories.Any())
        {
            var devCategory = new Category
            {
                Name = "Web & Mobile Development",
                Slug = "web-mobile-development",
                Description = "Custom web development, mobile apps, backend architecture, and APIs.",
                Icon = "Code",
                IsActive = true,
                DisplayOrder = 1
            };
            var designCategory = new Category
            {
                Name = "Design & Creative",
                Slug = "design-creative",
                Description = "UI/UX design, brand identity, logo design, and graphic illustration.",
                Icon = "Palette",
                IsActive = true,
                DisplayOrder = 2
            };
            var marketingCategory = new Category
            {
                Name = "Digital Marketing",
                Slug = "digital-marketing",
                Description = "Search Engine Optimization, social media campaigns, and analytics.",
                Icon = "TrendingUp",
                IsActive = true,
                DisplayOrder = 3
            };
            var writingCategory = new Category
            {
                Name = "Writing & Translation",
                Slug = "writing-translation",
                Description = "Copywriting, technical documentation, content strategy, and translation.",
                Icon = "FileText",
                IsActive = true,
                DisplayOrder = 4
            };

            context.Categories.AddRange(devCategory, designCategory, marketingCategory, writingCategory);
            await context.SaveChangesAsync();

            // 7. Seed Skills
            var dotNetSkill = new Skill { Name = "ASP.NET Core", Slug = "aspnet-core", CategoryId = devCategory.Id, Description = "Enterprise .NET APIs and microservices", IsActive = true };
            var reactSkill = new Skill { Name = "React", Slug = "react", CategoryId = devCategory.Id, Description = "Modern React web applications and hooks", IsActive = true };
            var tsSkill = new Skill { Name = "TypeScript", Slug = "typescript", CategoryId = devCategory.Id, Description = "Type-safe modern web frontend development", IsActive = true };
            var sqlSkill = new Skill { Name = "SQL Server", Slug = "sql-server", CategoryId = devCategory.Id, Description = "Relational database modeling and query tuning", IsActive = true };
            var figmaSkill = new Skill { Name = "Figma", Slug = "figma", CategoryId = designCategory.Id, Description = "UI/UX component systems and prototyping", IsActive = true };
            var uiDesignSkill = new Skill { Name = "UI/UX Design", Slug = "ui-ux-design", CategoryId = designCategory.Id, Description = "User experience research and interface design", IsActive = true };

            context.Skills.AddRange(dotNetSkill, reactSkill, tsSkill, sqlSkill, figmaSkill, uiDesignSkill);
            await context.SaveChangesAsync();

            // Link skills to David Miller
            if (proProfile != null)
            {
                context.ProfessionalSkills.AddRange(
                    new ProfessionalSkill { ProfessionalProfileId = proProfile.Id, SkillId = dotNetSkill.Id, YearsOfExperience = 10 },
                    new ProfessionalSkill { ProfessionalProfileId = proProfile.Id, SkillId = reactSkill.Id, YearsOfExperience = 8 },
                    new ProfessionalSkill { ProfessionalProfileId = proProfile.Id, SkillId = tsSkill.Id, YearsOfExperience = 7 },
                    new ProfessionalSkill { ProfessionalProfileId = proProfile.Id, SkillId = sqlSkill.Id, YearsOfExperience = 10 }
                );

                // Add Portfolio Item
                context.PortfolioItems.Add(new PortfolioItem
                {
                    ProfessionalProfileId = proProfile.Id,
                    Title = "FinTech SaaS Platform Architecture",
                    Description = "Designed and delivered a scalable, multi-tenant financial SaaS platform with ASP.NET Core and React.",
                    ImageUrl = "https://images.unsplash.com/photo-1551288049-bebda4e38f71?w=800&auto=format&fit=crop",
                    ProjectUrl = "https://example.com/fintech",
                    DisplayOrder = 1
                });

                // Add Advertisement
                var ad = new Advertisement
                {
                    ProfessionalProfileId = proProfile.Id,
                    Title = "Full Stack ASP.NET Core & React Web Development",
                    Slug = "full-stack-aspnet-core-react-web-development",
                    Description = "Get a production-ready, highly secure web application built with clean architecture, ASP.NET Core Web API backend, and a modern responsive React frontend.",
                    CategoryId = devCategory.Id,
                    Price = 1200.00m,
                    PriceType = PriceType.Fixed,
                    Location = "Remote / San Francisco",
                    Status = AdvertisementStatus.Published,
                    ViewsCount = 142,
                    IsFeatured = true,
                    CreatedAt = DateTime.UtcNow.AddMonths(-1)
                };

                ad.Images.Add(new AdvertisementImage
                {
                    ImageUrl = "https://images.unsplash.com/photo-1460925895917-afdab827c52f?w=800&auto=format&fit=crop",
                    IsPrimary = true,
                    DisplayOrder = 1
                });
                ad.Skills.Add(new AdvertisementSkill { SkillId = dotNetSkill.Id });
                ad.Skills.Add(new AdvertisementSkill { SkillId = reactSkill.Id });
                ad.Skills.Add(new AdvertisementSkill { SkillId = sqlSkill.Id });

                context.Advertisements.Add(ad);
                await context.SaveChangesAsync();

                // 8. Add Service Request & Review
                if (custUser != null)
                {
                    var sampleReq = new ServiceRequest
                    {
                        RequestNumber = "REQ-20261015-D81A02",
                        CustomerId = custUser.Id,
                        ProfessionalProfileId = proProfile.Id,
                        AdvertisementId = ad.Id,
                        Title = "Marketplace Backend Integration",
                        Description = "Need clean architecture backend with ASP.NET Core for our marketplace frontend.",
                        Budget = 1200.00m,
                        Location = "Remote",
                        Status = RequestStatus.Completed,
                        CreatedAt = DateTime.UtcNow.AddDays(-20),
                        CompletedAt = DateTime.UtcNow.AddDays(-5)
                    };
                    context.ServiceRequests.Add(sampleReq);
                    await context.SaveChangesAsync();

                    var review = new Review
                    {
                        ServiceRequestId = sampleReq.Id,
                        CustomerId = custUser.Id,
                        ProfessionalProfileId = proProfile.Id,
                        Rating = 5,
                        Comment = "David did an exceptional job! The Clean Architecture design was pristine, all requirements were met ahead of schedule, and the API documentation made integration seamless.",
                        QualityRating = 5,
                        CommunicationRating = 5,
                        TimelinessRating = 5,
                        CreatedAt = DateTime.UtcNow.AddDays(-4)
                    };
                    context.Reviews.Add(review);
                    await context.SaveChangesAsync();

                    var reply = new ReviewReply
                    {
                        ReviewId = review.Id,
                        ProfessionalProfileId = proProfile.Id,
                        Content = "Thank you so much Sarah! It was a pleasure collaborating on this project.",
                        CreatedAt = DateTime.UtcNow.AddDays(-3)
                    };
                    context.ReviewReplies.Add(reply);

                    // Add support ticket
                    var ticket = new SupportTicket
                    {
                        TicketNumber = "TCK-20261020-A1B2C3",
                        UserId = custUser.Id,
                        Subject = "Inquiry regarding billing invoice formats",
                        Priority = TicketPriority.Normal,
                        Status = TicketStatus.Open,
                        CreatedAt = DateTime.UtcNow.AddDays(-3)
                    };
                    ticket.Messages.Add(new SupportTicketMessage
                    {
                        SenderId = custUser.Id,
                        Content = "Hello support team, I would like to inquire if invoices can include VAT identification numbers for our accounting team.",
                        IsStaffReply = false,
                        CreatedAt = DateTime.UtcNow.AddDays(-3)
                    });
                    context.SupportTickets.Add(ticket);

                    await context.SaveChangesAsync();
                }
            }
        }

        // 9. Seed Platform Settings
        if (!context.PlatformSettings.Any())
        {
            context.PlatformSettings.AddRange(
                new PlatformSetting { Key = "SiteName", Value = "OWJIFY", Description = "Marketplace Platform Name" },
                new PlatformSetting { Key = "ContactEmail", Value = "support@owjify.com", Description = "Primary support and contact email address" },
                new PlatformSetting { Key = "PlatformFeePercentage", Value = "10", Description = "Standard commission percentage on completed services" },
                new PlatformSetting { Key = "AllowUserRegistration", Value = "true", Description = "Enable or disable public account registration" }
            );
            await context.SaveChangesAsync();
        }
    }
}
