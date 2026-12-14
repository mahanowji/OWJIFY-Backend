# OWJIFY Database Design Documentation

## 1. Relational Database Overview

The OWJIFY platform uses **Microsoft SQL Server** with **Entity Framework Core 8** as the Object-Relational Mapper (ORM). All tables, constraints, foreign keys, indexes, and precision settings are explicitly defined via Fluent API entity configurations.

---

## 2. Entity Relational Diagram (Conceptual)

```text
       +-----------------------+
       |    AspNetUsers        |
       |  (ApplicationUser)    |
       +-----------+-----------+
                   |
       +-----------+-----------+----------------------+--------------------+
       | 1:1                   | 1:1                  | 1:N                | 1:N
       v                       v                      v                    v
+--------------+     +-------------------+    +---------------+   +------------------+
| UserProfiles |     |ProfessionalProfile|    | ServiceRequest|   | Conversation     |
+--------------+     +---------+---------+    +-------+-------+   | Participant      |
                               |                      |           +--------+---------+
            +------------------+----+                 | 1:1                |
            | 1:N                   | 1:N             v                    v
            v                       v          +--------------+   +------------------+
    +---------------+       +---------------+  |   Reviews    |   |  Conversations   |
    | PortfolioItem |       | Advertisement |  +-------+------+   +--------+---------+
    +---------------+       +-------+-------+          |                   |
                                    |                  | 1:1               | 1:N
                                    | 1:N              v                   v
                            +---------------+  +--------------+   +------------------+
                            |  Ad Images    |  | ReviewReply  |   |    Messages      |
                            +---------------+  +--------------+   +--------+---------+
                                                                           | 1:N
                                                                           v
                                                                  +------------------+
                                                                  |MessageAttachments|
                                                                  +------------------+
```

---

## 3. Database Tables & Schema Specifications

### 1. `AspNetUsers` (ApplicationUser)
- `Id` (uniqueidentifier, PK)
- `FullName` (nvarchar(150), NOT NULL)
- `Email` (nvarchar(256), NOT NULL, Unique Index)
- `PhoneNumber` (nvarchar(max), NULL)
- `AvatarUrl` (nvarchar(500), NULL)
- `Bio` (nvarchar(1000), NULL)
- `Location` (nvarchar(200), NULL)
- `AccountType` (int, NOT NULL) [1=Customer, 2=Professional, 3=Operator, 4=Admin]
- `IsActive` (bit, NOT NULL, DEFAULT 1)
- `EmailConfirmed` (bit, NOT NULL)
- `CreatedAt` (datetime2, NOT NULL)
- `UpdatedAt` (datetime2, NULL)

### 2. `UserProfiles`
- `Id` (uniqueidentifier, PK)
- `UserId` (uniqueidentifier, FK -> AspNetUsers.Id, ON DELETE CASCADE)
- `FullName` (nvarchar(150), NOT NULL)
- `Email` (nvarchar(150), NOT NULL)
- `PhoneNumber` (nvarchar(30), NULL)
- `AvatarUrl` (nvarchar(500), NULL)
- `Bio` (nvarchar(1000), NULL)
- `Location` (nvarchar(200), NULL)
- `AccountType` (int, NOT NULL)
- `IsActive` (bit, NOT NULL)
- `IsEmailVerified` (bit, NOT NULL)

### 3. `ProfessionalProfiles`
- `Id` (uniqueidentifier, PK)
- `UserId` (uniqueidentifier, FK -> AspNetUsers.Id, ON DELETE CASCADE, Unique Index)
- `ProfessionalHeadline` (nvarchar(200), NULL)
- `ExperienceYears` (int, NOT NULL, DEFAULT 0)
- `Biography` (nvarchar(2000), NULL)
- `Location` (nvarchar(200), NULL)
- `HourlyRate` (decimal(18,2), NULL)
- `VerificationStatus` (int, NOT NULL) [0=Unverified, 1=Pending, 2=Verified, 3=Rejected]
- `AverageRating` (float, NOT NULL, DEFAULT 0.0)
- `TotalReviews` (int, NOT NULL, DEFAULT 0)
- `CompletedJobs` (int, NOT NULL, DEFAULT 0)
- `ProfessionalDescription` (nvarchar(4000), NULL)

### 4. `PortfolioItems`
- `Id` (uniqueidentifier, PK)
- `ProfessionalProfileId` (uniqueidentifier, FK -> ProfessionalProfiles.Id, ON DELETE CASCADE)
- `Title` (nvarchar(200), NOT NULL)
- `Description` (nvarchar(2000), NULL)
- `ImageUrl` (nvarchar(500), NOT NULL)
- `ProjectUrl` (nvarchar(500), NULL)
- `CompletedAt` (datetime2, NULL)
- `DisplayOrder` (int, NOT NULL, DEFAULT 0)

### 5. `Categories`
- `Id` (uniqueidentifier, PK)
- `Name` (nvarchar(100), NOT NULL)
- `Slug` (nvarchar(120), NOT NULL, Unique Index)
- `Description` (nvarchar(1000), NULL)
- `Icon` (nvarchar(100), NULL)
- `ImageUrl` (nvarchar(500), NULL)
- `IsActive` (bit, NOT NULL, DEFAULT 1)
- `DisplayOrder` (int, NOT NULL, DEFAULT 0)
- `ParentCategoryId` (uniqueidentifier, NULL, FK -> Categories.Id, ON DELETE RESTRICT)

### 6. `Skills`
- `Id` (uniqueidentifier, PK)
- `Name` (nvarchar(100), NOT NULL)
- `Slug` (nvarchar(120), NOT NULL, Unique Index)
- `CategoryId` (uniqueidentifier, FK -> Categories.Id, ON DELETE RESTRICT)
- `Description` (nvarchar(500), NULL)
- `IsActive` (bit, NOT NULL, DEFAULT 1)

### 7. `ProfessionalSkills`
- `ProfessionalProfileId` (uniqueidentifier, FK -> ProfessionalProfiles.Id, ON DELETE CASCADE)
- `SkillId` (uniqueidentifier, FK -> Skills.Id, ON DELETE CASCADE)
- `YearsOfExperience` (int, NOT NULL, DEFAULT 1)
- Composite Primary Key: `(ProfessionalProfileId, SkillId)`

### 8. `Advertisements`
- `Id` (uniqueidentifier, PK)
- `ProfessionalProfileId` (uniqueidentifier, FK -> ProfessionalProfiles.Id, ON DELETE CASCADE)
- `Title` (nvarchar(200), NOT NULL)
- `Slug` (nvarchar(250), NOT NULL, Unique Index)
- `Description` (nvarchar(4000), NOT NULL)
- `CategoryId` (uniqueidentifier, FK -> Categories.Id, ON DELETE RESTRICT)
- `Price` (decimal(18,2), NOT NULL)
- `PriceType` (int, NOT NULL) [1=Fixed, 2=Hourly, 3=StartingAt, 4=Negotiable]
- `Location` (nvarchar(200), NULL)
- `Status` (int, NOT NULL) [0=Draft, 1=Published, 2=Archived, 3=Suspended]
- `ViewsCount` (int, NOT NULL, DEFAULT 0)
- `IsFeatured` (bit, NOT NULL, DEFAULT 0)

### 9. `AdvertisementImages`
- `Id` (uniqueidentifier, PK)
- `AdvertisementId` (uniqueidentifier, FK -> Advertisements.Id, ON DELETE CASCADE)
- `ImageUrl` (nvarchar(500), NOT NULL)
- `IsPrimary` (bit, NOT NULL, DEFAULT 0)
- `DisplayOrder` (int, NOT NULL, DEFAULT 0)

### 10. `AdvertisementSkills`
- `AdvertisementId` (uniqueidentifier, FK -> Advertisements.Id, ON DELETE CASCADE)
- `SkillId` (uniqueidentifier, FK -> Skills.Id, ON DELETE CASCADE)
- Composite Primary Key: `(AdvertisementId, SkillId)`

### 11. `FavoriteProfessionals`
- `Id` (uniqueidentifier, PK)
- `CustomerId` (uniqueidentifier, FK -> AspNetUsers.Id, ON DELETE RESTRICT)
- `ProfessionalProfileId` (uniqueidentifier, FK -> ProfessionalProfiles.Id, ON DELETE CASCADE)
- Unique Index: `(CustomerId, ProfessionalProfileId)`

### 12. `FavoriteAdvertisements`
- `Id` (uniqueidentifier, PK)
- `CustomerId` (uniqueidentifier, FK -> AspNetUsers.Id, ON DELETE RESTRICT)
- `AdvertisementId` (uniqueidentifier, FK -> Advertisements.Id, ON DELETE CASCADE)
- Unique Index: `(CustomerId, AdvertisementId)`

### 13. `ServiceRequests`
- `Id` (uniqueidentifier, PK)
- `RequestNumber` (nvarchar(50), NOT NULL, Unique Index)
- `CustomerId` (uniqueidentifier, FK -> AspNetUsers.Id, ON DELETE RESTRICT)
- `ProfessionalProfileId` (uniqueidentifier, FK -> ProfessionalProfiles.Id, ON DELETE RESTRICT)
- `AdvertisementId` (uniqueidentifier, NULL, FK -> Advertisements.Id, ON DELETE SET NULL)
- `Title` (nvarchar(200), NOT NULL)
- `Description` (nvarchar(3000), NOT NULL)
- `Budget` (decimal(18,2), NULL)
- `PreferredDate` (datetime2, NULL)
- `Location` (nvarchar(200), NULL)
- `Status` (int, NOT NULL) [0=Pending, 1=Accepted, 2=Rejected, 3=InProgress, 4=Completed, 5=Cancelled]
- `RejectionReason` (nvarchar(1000), NULL)
- `CancellationReason` (nvarchar(1000), NULL)
- `CompletedAt` (datetime2, NULL)

### 14. `Conversations` & `ConversationParticipants`
- `Conversations.Id` (uniqueidentifier, PK)
- `Conversations.Title` (nvarchar(200), NULL)
- `Conversations.ServiceRequestId` (uniqueidentifier, NULL, FK -> ServiceRequests.Id, ON DELETE SET NULL)
- `ConversationParticipants.ConversationId` (FK -> Conversations.Id, ON DELETE CASCADE)
- `ConversationParticipants.UserId` (FK -> AspNetUsers.Id, ON DELETE RESTRICT)
- `ConversationParticipants.JoinedAt` (datetime2, NOT NULL)
- `ConversationParticipants.LastReadAt` (datetime2, NULL)
- Unique Index: `(ConversationId, UserId)`

### 15. `Messages` & `MessageAttachments`
- `Messages.Id` (uniqueidentifier, PK)
- `Messages.ConversationId` (FK -> Conversations.Id, ON DELETE CASCADE)
- `Messages.SenderId` (FK -> AspNetUsers.Id, ON DELETE RESTRICT)
- `Messages.Content` (nvarchar(4000), NOT NULL)
- `Messages.IsRead` (bit, NOT NULL, DEFAULT 0)
- `MessageAttachments.MessageId` (FK -> Messages.Id, ON DELETE CASCADE)
- `MessageAttachments.FileName` (nvarchar(255), NOT NULL)
- `MessageAttachments.FileUrl` (nvarchar(500), NOT NULL)
- `MessageAttachments.FileSize` (bigint, NOT NULL)
- `MessageAttachments.ContentType` (nvarchar(100), NULL)

### 16. `Reviews` & `ReviewReplies`
- `Reviews.Id` (uniqueidentifier, PK)
- `Reviews.ServiceRequestId` (uniqueidentifier, FK -> ServiceRequests.Id, ON DELETE RESTRICT, Unique Index)
- `Reviews.CustomerId` (FK -> AspNetUsers.Id, ON DELETE RESTRICT)
- `Reviews.ProfessionalProfileId` (FK -> ProfessionalProfiles.Id, ON DELETE RESTRICT)
- `Reviews.Rating` (int, NOT NULL, 1-5)
- `Reviews.QualityRating` (int, NOT NULL, 1-5)
- `Reviews.CommunicationRating` (int, NOT NULL, 1-5)
- `Reviews.TimelinessRating` (int, NOT NULL, 1-5)
- `Reviews.Comment` (nvarchar(2000), NOT NULL)
- `ReviewReplies.ReviewId` (FK -> Reviews.Id, ON DELETE CASCADE, Unique Index)
- `ReviewReplies.ProfessionalProfileId` (FK -> ProfessionalProfiles.Id, ON DELETE RESTRICT)
- `ReviewReplies.Content` (nvarchar(2000), NOT NULL)

### 17. `SupportTickets` & `SupportTicketMessages`
- `SupportTickets.TicketNumber` (nvarchar(50), NOT NULL, Unique Index)
- `SupportTickets.UserId` (FK -> AspNetUsers.Id, ON DELETE RESTRICT)
- `SupportTickets.Subject` (nvarchar(200), NOT NULL)
- `SupportTickets.Priority` (int, NOT NULL) [1=Low, 2=Normal, 3=High, 4=Urgent]
- `SupportTickets.Status` (int, NOT NULL) [1=Open, 2=InProgress, 3=WaitingForUser, 4=Resolved, 5=Closed]
- `SupportTickets.AssignedOperatorId` (FK -> AspNetUsers.Id, ON DELETE SET NULL)

### 18. `Reports`, `Notifications`, `RefreshTokens`, `AuditLogs`, `PlatformSettings`
- Full audit tracking with user IP, action, entity name, and JSON modification state.
- Refresh token rotation table with `JwtId`, `IsUsed`, `IsRevoked`, and `ReplacedByToken` columns.

---

## 4. Database Setup & Migration Instructions

To create or update the database schema:

```bash
# 1. Update ConnectionStrings in appsettings.json
# 2. Run EF Core database migration
dotnet ef database update --project src/OWJIFY.Infrastructure --startup-project src/OWJIFY.API
```
