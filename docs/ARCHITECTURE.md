# OWJIFY Architecture Documentation

## 1. Architectural Philosophy: Clean Architecture

The OWJIFY backend is engineered following the principles of **Clean Architecture** (Robert C. Martin). The architecture enforces a strict unidirectional dependency rule: **inner layers have no knowledge of outer layers**, ensuring decoupling from database technologies, UI frameworks, and third-party infrastructure.

```
       +---------------------------------------------------------+
       |                       OWJIFY.API                        |
       |  (Controllers, Middleware, SignalR Hubs, Swagger, DI)   |
       +----------------------------+----------------------------+
                                    |
                                    v
       +----------------------------+----------------------------+
       |                 OWJIFY.Infrastructure                   |
       |  (EF Core, SQL Server, Repositories, JWT, File Storage) |
       +----------------------------+----------------------------+
                                    |
                                    v
       +----------------------------+----------------------------+
       |                  OWJIFY.Application                     |
       |   (Use Cases, DTOs, Contracts, FluentValidation, Enums) |
       +----------------------------+----------------------------+
                                    |
                                    v
       +---------------------------------------------------------+
       |                     OWJIFY.Domain                       |
       |           (Entities, Enums, Domain Exceptions)          |
       +---------------------------------------------------------+
```

---

## 2. Layer Responsibilities & Breakdown

### Layer 1: OWJIFY.Domain
- **Independence**: Zero external dependencies (only Microsoft.Extensions.Identity.Stores for `IdentityUser<Guid>` abstraction).
- **Core Models**:
  - `ApplicationUser`: Represents identity user with profile navigations, role type, and account states.
  - `UserProfile`: Core profile details (FullName, Bio, Location, AvatarUrl, Contact Info).
  - `ProfessionalProfile`: Extended details for professionals (Headline, ExperienceYears, HourlyRate, VerificationStatus, Rating, CompletedJobs).
  - `Category` & `Skill`: Normalized taxonomy tree for services.
  - `Advertisement`: Published services with pricing, images, and skill tags.
  - `ServiceRequest`: Hiring state machine with customer, professional, budget, status.
  - `Conversation`, `Message`, `MessageAttachment`: Direct messaging domain models.
  - `Review` & `ReviewReply`: Rating aggregation entity.
  - `SupportTicket` & `SupportTicketMessage`: Helpdesk system.
  - `Report`: Moderation entity for bad behavior, fraud, or spam.
  - `Notification`: Push and in-app event model.
  - `RefreshToken`: Security model for token rotation.
  - `AuditLog`: Administrative compliance tracking.

### Layer 2: OWJIFY.Application
- **Independence**: Depends exclusively on `OWJIFY.Domain`.
- **Contracts**:
  - `IRepository<T>` and specialized repository contracts (`IUserRepository`, `IAdvertisementRepository`, `IServiceRequestRepository`, etc.).
  - Business service interfaces (`IAuthService`, `IProfileService`, `IProfessionalService`, `IServiceRequestService`, `IConversationService`, etc.).
  - Real-time notifier abstractions (`IChatRealtimeNotifier`, `INotificationRealtimeNotifier`).
- **Data Transfer Objects (DTOs)**:
  - Strongly-typed request and response contracts formatted precisely for frontend consumption.
  - Avoids leaking database entities and cyclic JSON references.
- **Validation**:
  - Comprehensive FluentValidation rules executed before business logic execution.
- **Exceptions**:
  - `NotFoundException`, `ValidationException`, `ForbiddenException`, `BadRequestException`, `UnauthorizedException`.

### Layer 3: OWJIFY.Infrastructure
- **Independence**: Implements interfaces defined in `Application` and accesses `Domain`.
- **Data Persistence**:
  - `ApplicationDbContext` with EF Core 8.
  - Fluent API entity configurations separated into distinct configuration classes in `Data/Configurations/`.
  - Migrations targeting Microsoft SQL Server with resilient connection retry strategies.
  - `IDesignTimeDbContextFactory` supporting CLI migrations independently of runtime configurations.
- **Security & Authentication**:
  - ASP.NET Core Identity with password hashing and lockout protection.
  - `IJwtTokenGenerator`: HMAC-SHA256 tokens with JTI tracking and refresh token rotation.
- **Storage & Communication**:
  - `LocalFileStorageService`: Centralized file storage with extension validation, MIME type checks, and directory traversal defense.
  - `EmailService`: Asynchronous email dispatcher abstraction.
  - `AuditLogService`: Persistent administrative action auditing.
- **Seed Data**:
  - `DbInitializer`: Automatic role, account, category, skill, advertisement, service request, and review initialization.

### Layer 4: OWJIFY.API
- **Independence**: Assembles Application and Infrastructure via Dependency Injection.
- **Controllers**:
  - RESTful API controllers organized under `/api/v1/`.
  - Thin controllers that delegate all business logic to application services.
- **Real-Time Communication**:
  - `ChatHub`: SignalR hub at `/hubs/chat` for live bidirectional messaging with group security checks.
  - `NotificationHub`: SignalR hub at `/hubs/notifications` for instant alerts.
- **Middleware & Pipeline**:
  - `GlobalExceptionHandlingMiddleware`: Unifies all API errors into predictable `{ success: false, message, errors }` format with appropriate HTTP status codes (400, 401, 403, 404, 500).
  - Static file middleware mapping `/uploads` for avatars, portfolio images, and attachments.
  - CORS policy allowing configured frontend origins with credentials.
- **Documentation**:
  - Swagger/OpenAPI with Bearer authentication support and full XML schemas.

---

## 3. Security Architecture

1. **Privilege Escalation Prevention**:
   - Registration endpoints strictly disallow self-assignment of `Admin` or `Operator` roles.
   - Profile update endpoints reject role or account type alterations.
   - Dedicated `ConvertToProfessionalAsync` handles the customer-to-professional transition with explicit validation and profile initialization.
2. **IDOR & Authorization Protection**:
   - Every service checks ownership against `CurrentUserId`.
   - Conversations verify participant membership before retrieving messages or joining SignalR groups.
   - Advertisements, reviews, and service requests strictly verify caller identity or administrative role.
3. **Token Management & Refresh Token Rotation**:
   - Refresh tokens are single-use; when used, they are marked as `IsUsed` and replaced by a newly minted refresh token.
   - Replay attacks on an already-used refresh token trigger revocation of all tokens for the compromised account.
4. **File Upload Security**:
   - Whitelist of permitted file extensions (`.jpg`, `.jpeg`, `.png`, `.gif`, `.webp`, `.pdf`, `.doc`, `.docx`, `.zip`).
   - File size caps (15MB maximum).
   - Random GUID filenames prevent file overwriting and directory traversal.
