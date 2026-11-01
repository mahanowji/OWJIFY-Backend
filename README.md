# OWJIFY – Complete Backend Platform with ASP.NET Core & Clean Architecture

OWJIFY is an enterprise-grade professional services marketplace platform where customers discover verified professionals, browse categorized service advertisements, publish service requests, communicate via real-time messaging, hire professionals, submit ratings and reviews, and manage comprehensive dashboards.

---

## 1. Architectural Overview

The backend is built adhering strictly to **Clean Architecture** with four decoupled layers:

```text
OWJIFY/
│
├── src/
│   ├── OWJIFY.Domain/           # Entities, Enums, Domain Rules & Exceptions (Zero external dependencies)
│   ├── OWJIFY.Application/      # Use cases, DTOs, Repository/Service Interfaces, FluentValidation
│   ├── OWJIFY.Infrastructure/   # EF Core 8, SQL Server, Identity, Repositories, Migrations, JWT, File Storage
│   └── OWJIFY.API/              # Controllers, SignalR Hubs, Middleware, Exception Handling, Swagger
│
├── tests/
│   ├── OWJIFY.UnitTests/        # Validators, Domain Invariants, Business Rules, State Machines
│   └── OWJIFY.IntegrationTests/ # End-to-end API workflows with WebApplicationFactory
│
├── docs/
│   ├── ARCHITECTURE.md          # Architectural decisions & layer breakdown
│   ├── DATABASE_DESIGN.md       # Relational database schema, ER diagrams & indexes
│   ├── API_ENDPOINTS.md         # Full REST API endpoint reference
│   ├── FRONTEND_API_INTEGRATION.md # React connection, Axios interceptor, SignalR guide
│   └── BUSINESS_RULES.md        # State transitions, permissions & calculation rules
│
├── OWJIFY.sln                   # Visual Studio / .NET Solution
└── README.md                    # System guide and setup instructions
```

---

## 2. Technology Stack

| Technology | Purpose |
|---|---|
| **ASP.NET Core Web API 8.0 (LTS)** | Backend framework & HTTP REST endpoints |
| **C# 12** | Modern language features |
| **Microsoft SQL Server** | Primary relational database |
| **Entity Framework Core 8** | ORM, Fluent API configurations, migrations |
| **ASP.NET Core Identity** | Secure credential management, password hashing, roles |
| **JWT Bearer Authentication** | Stateless API access tokens with HMAC-SHA256 |
| **Refresh Token Rotation** | Secure single-use rotating refresh tokens |
| **SignalR** | Real-time chat messaging and live notification dispatch |
| **FluentValidation** | Strict declarative model validation |
| **Serilog** | Structured logging to console and rolling daily log files |
| **Swagger / OpenAPI** | Interactive API documentation with Bearer authentication |
| **xUnit, FluentAssertions, Moq** | Automated unit and integration testing suite |

---

## 3. Getting Started & Running the Application

### Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or higher
- [Microsoft SQL Server](https://www.microsoft.com/sql-server) (or LocalDB / SQL Server Express / Docker container)
- Optional: `dotnet-ef` tool (`dotnet tool install --global dotnet-ef`)

### Database Configuration

Update the connection string in `src/OWJIFY.API/appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost,1433;Database=OWJIFY_Db;User Id=sa;Password=Your_Strong_Password123!;TrustServerCertificate=True;MultipleActiveResultSets=true"
}
```

*Note: In `Development` mode, the app is preconfigured to use in-memory database fallback if SQL Server is not available, allowing instant local testing out of the box.*

### Running EF Core Migrations

```bash
# From the solution root:
dotnet ef database update --project src/OWJIFY.Infrastructure --startup-project src/OWJIFY.API
```

### Starting the Web API

```bash
cd src/OWJIFY.API
dotnet run
```

Once running:
- **Swagger Documentation**: Open `http://localhost:5000/` or `https://localhost:5001/` in your browser.
- **REST API Base URL**: `http://localhost:5000/api/v1`
- **SignalR Chat Hub**: `http://localhost:5000/hubs/chat`
- **SignalR Notifications Hub**: `http://localhost:5000/hubs/notifications`

---

## 4. Development Seed Credentials

The system automatically initializes roles and sample users on startup:

| Account Role | Email Address | Password | Name & Description |
|---|---|---|---|
| **Admin** | `admin@owjify.com` | `Admin123!` | System Administrator (Full platform control) |
| **Operator** | `operator@owjify.com` | `Operator123!` | Support Operator (Ticket & moderation management) |
| **Customer** | `customer@owjify.com` | `Customer123!` | Sarah Jenkins (Customer with active requests) |
| **Professional** | `pro@owjify.com` | `Pro123!` | David Miller (.NET & React Specialist, 5.0 Rating) |

---

## 5. Automated Tests

Execute all unit and integration tests:

```bash
dotnet test
```

Test coverage includes:
- Registration validation (email, password match, preventing self-registration as Admin/Operator)
- Login authentication and password rejection
- Token refresh & rotation
- Role authorization policies
- Customer-to-Professional conversion workflow
- Service request state machine transitions (Pending -> Accepted -> InProgress -> Completed)
- Review eligibility (only completed requests can be reviewed; duplicate reviews prevented)
- Automatic rating aggregation recalculation
- Favorite duplicate prevention
- Advertisement ownership checks
- Admin and Operator security boundaries

---

## 6. Key Implemented Modules

1. **Authentication & Identity**: JWT issuance, secure refresh token rotation, password reset, and Customer-to-Professional role conversion.
2. **Profiles**: Detailed profiles, portfolio items, avatar uploads, and professional biographies.
3. **Marketplace Discovery**: Multi-faceted server-side search across categories, skills, cities, ratings, and experience.
4. **Advertisements**: Service listings with pricing models (Fixed, Hourly, StartingAt), image galleries, and skill tags.
5. **Hiring Workflow**: Formal service request lifecycle from inquiry to completion.
6. **Real-Time Messaging**: SignalR-powered conversations with group authorization and attachment support.
7. **Reviews & Ratings**: Review submissions strictly tied to completed jobs with automatic rating metric recalculation.
8. **Helpdesk & Support**: Support ticket threads with priority levels and operator assignments.
9. **Moderation**: Content and user reporting system for platform safety.
10. **Role-Tailored Dashboards**: Real-time analytical statistics for Customers, Professionals, Operators, and Admins.
11. **Secure File Management**: Centralized file storage with extension whitelisting, size limits, and path traversal defense.
