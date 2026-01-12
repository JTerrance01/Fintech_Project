# Technical Context: Freelancer Freedom

## Technology Stack

### Frontend

- **Framework:** React 19 (via Vite)
  - Chosen for SPA capabilities to maintain persistent "Global Timer" state across navigation
- **Language:** TypeScript
- **Build Tool:** Vite (fast HMR, optimized builds)
- **Styling:** Tailwind CSS
- **State Management:**
  - **Server State:** TanStack Query (React Query) v5
  - **Global State:** React Context API (TimerContext, AuthContext)
  - **Optimistic UI:** TanStack Query mutations with optimistic updates
- **Routing:** React Router v6
- **Forms:** React Hook Form + Zod validation
- **HTTP Client:** Axios with interceptors for JWT refresh
- **Date Handling:** date-fns
- **Notifications:** Sonner (toast notifications)
- **Payment UI:** Stripe Elements (@stripe/react-stripe-js)

### Backend

- **Framework:** .NET 10 (ASP.NET Core Web API)
- **Language:** C# 13
- **Database:** PostgreSQL 16
- **ORM:** Entity Framework Core 9
- **Background Jobs:** Hangfire with PostgreSQL storage
- **Authentication:** ASP.NET Identity with JWT Bearer tokens
- **Token Management:** JWT with 15-min expiration, 7-day refresh tokens
- **PDF Generation:** QuestPDF (pure C#, fluent API)
- **Email:** Dual service pattern:
  - `DevEmailService` - Logs to console (development)
  - `EmailService` - SMTP (production)
- **Payment Processing:** Stripe .NET SDK (Stripe.net)
  - PaymentIntent API for payment creation
  - Webhook handling for payment confirmation
  - BalanceTransaction for fee tracking
- **Logging:** Serilog with structured logging
- **API Documentation:** Swagger/OpenAPI
- **Rate Limiting:** ASP.NET Core Rate Limiting middleware
- **CQRS:** MediatR for command/query separation
- **Validation:** FluentValidation for request DTOs

### Infrastructure

- **Database:** PostgreSQL 16
- **File Storage:** Local filesystem (PDFs generated on-demand)
- **Hosting:** TBD (Azure App Service or Docker containers)
- **CI/CD:** GitHub Actions
- **Version Control:** Git with remote named `Fintech_Project`

## Development Setup

### Prerequisites

- .NET 10 SDK
- Node.js 20+ (for Vite + React)
- PostgreSQL 16 (local or Docker)
- Stripe CLI (for webhook testing)

### Local Development Environment

#### Backend Setup

```bash
# Clone repository
git clone <repo-url>
cd FreelancerFreedom

# Restore dependencies
dotnet restore

# Update connection string in appsettings.Development.json
# Run migrations
dotnet ef database update --project src/FreelancerFreedom.Infrastructure --startup-project src/FreelancerFreedom.API

# Run API
dotnet run --project src/FreelancerFreedom.API

# Run Hangfire Worker (separate terminal)
dotnet run --project src/FreelancerFreedom.Worker
```

#### Frontend Setup

```bash
cd frontend
npm install
npm run dev
```

#### Docker Compose (PostgreSQL)

```yaml
services:
  postgres:
    image: postgres:16
    environment:
      POSTGRES_DB: freelancer_freedom
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: dev_password
    ports:
      - "5432:5432"
```

### Environment Variables

#### Backend (.NET)

```
ConnectionStrings__DefaultConnection=Host=localhost;Database=freelancer_freedom;Username=postgres;Password=dev_password
Jwt__Secret=<secret-key>
Jwt__Issuer=https://localhost:5001
Jwt__Audience=https://localhost:5001
App__FrontendUrl=http://localhost:5173
Application__BaseUrl=http://localhost:5173
Stripe__SecretKey=sk_test_...
Stripe__PublishableKey=pk_test_...
Stripe__WebhookSecret=whsec_...
SmtpSettings__Host=smtp.example.com
SmtpSettings__Port=587
SmtpSettings__Username=...
SmtpSettings__Password=...
SmtpSettings__FromEmail=invoices@example.com
SmtpSettings__FromName=Freelancer Freedom
```

#### Frontend (React)

```
VITE_API_BASE_URL=https://localhost:5001/api
VITE_STRIPE_PUBLISHABLE_KEY=pk_test_...
```

## Technical Constraints

### Performance Requirements

- **Optimistic UI:** 0ms perceived latency for status updates
- **PDF Generation:** < 2 seconds per invoice (achieved with QuestPDF)
- **API Response Time:** < 200ms for read operations, < 500ms for writes
- **Page Load:** < 1 second for dashboard (initial load)

### Security Requirements

- **Multi-Tenancy:** EF Core Global Query Filters enforce tenant isolation
- **Authentication:** JWT tokens with 15-minute expiration, 7-day refresh tokens
- **HTTPS Only:** No HTTP traffic in production
- **CORS:** Strict origin policy (frontend domain only)
- **Rate Limiting:**
  - Public endpoints: 10 requests/minute per IP
  - PDF generation: 5 requests/minute per IP
- **Webhook Validation:** Stripe signature verification mandatory
- **XSS Prevention:** HTML encoding in email bodies
- **Payment Idempotency:** Check both InvoiceId AND PaymentIntentId

### Scalability Considerations

- **Database Indexing:** Indexes on `TenantId`, `Status`, `NextRunDate`, `PublicGuid` (unique)
- **Connection Pooling:** EF Core connection pool configured for 100 connections
- **Background Jobs:** Hangfire scales horizontally (multiple worker instances)
- **Stateless API:** No session state in API (allows horizontal scaling)

### Data Retention

- **Invoices:** Retained indefinitely (legal requirement)
- **Time Entries:** Retained for 7 years
- **Payments:** Retained indefinitely (financial records)
- **Logs:** 90 days in database, 1 year in archive

## Dependencies

### Backend (.NET)

```xml
<PackageReference Include="Microsoft.EntityFrameworkCore" Version="9.0.*" />
<PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="9.0.*" />
<PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="10.0.*" />
<PackageReference Include="Microsoft.AspNetCore.Identity.EntityFrameworkCore" Version="10.0.*" />
<PackageReference Include="Hangfire.AspNetCore" Version="1.8.*" />
<PackageReference Include="Hangfire.PostgreSql" Version="1.20.*" />
<PackageReference Include="QuestPDF" Version="2024.*" />
<PackageReference Include="Stripe.net" Version="45.*" />
<PackageReference Include="Serilog.AspNetCore" Version="8.*" />
<PackageReference Include="MediatR" Version="12.*" />
<PackageReference Include="FluentValidation.AspNetCore" Version="11.*" />
```

**Known Vulnerability:** NU1903 warnings for Newtonsoft.Json 11.0.1 (transitive from QuestPDF). Low risk as it's only used for PDF generation, not user input processing.

### Frontend (Node.js)

```json
{
  "dependencies": {
    "react": "^19.0.0",
    "react-dom": "^19.0.0",
    "react-router-dom": "^6.22.0",
    "@tanstack/react-query": "^5.17.0",
    "react-hook-form": "^7.49.0",
    "zod": "^3.22.0",
    "axios": "^1.6.0",
    "@stripe/stripe-js": "^2.4.0",
    "@stripe/react-stripe-js": "^2.4.0",
    "date-fns": "^3.0.0",
    "sonner": "^1.3.0"
  },
  "devDependencies": {
    "@vitejs/plugin-react": "^4.2.0",
    "typescript": "^5.3.0",
    "tailwindcss": "^3.4.0",
    "vite": "^5.0.0"
  }
}
```

## Tool Usage Patterns

### Entity Framework Core Migrations

```bash
# Create new migration
dotnet ef migrations add MigrationName --project src/FreelancerFreedom.Infrastructure --startup-project src/FreelancerFreedom.API

# Apply migrations
dotnet ef database update --project src/FreelancerFreedom.Infrastructure --startup-project src/FreelancerFreedom.API

# Rollback migration
dotnet ef database update PreviousMigrationName --project src/FreelancerFreedom.Infrastructure --startup-project src/FreelancerFreedom.API
```

### Stripe CLI (Webhook Testing)

```bash
# Forward webhooks to local API
stripe listen --forward-to https://localhost:5001/api/webhooks/stripe

# Trigger test events
stripe trigger payment_intent.succeeded
stripe trigger payment_intent.payment_failed
```

### Hangfire Dashboard

- Accessible at `https://localhost:5001/hangfire`
- Protected by authentication middleware
- View job queue, failures, retries, recurring jobs
- RecurringInvoiceJob runs daily at 00:00 UTC

### Testing

```bash
# Run all tests
dotnet test

# Run with coverage
dotnet test --collect:"XPlat Code Coverage"

# Frontend tests
cd frontend
npm test
```

## Common Development Commands

### Backend

```bash
# Build
dotnet build

# Run
dotnet run --project src/FreelancerFreedom.API

# Watch mode (hot reload)
dotnet watch run --project src/FreelancerFreedom.API

# Run Worker (background jobs)
dotnet run --project src/FreelancerFreedom.Worker

# Clean
dotnet clean
```

### Frontend

```bash
# Development server
npm run dev

# Production build
npm run build

# Preview production build
npm run preview

# Type check
npm run type-check

# Lint
npm run lint
```

### Git Commands

```bash
# Push to remote (note: remote is named Fintech_Project, not origin)
git push -u Fintech_Project branch-name

# Check remotes
git remote -v
```

## API Documentation

- Swagger UI available at `https://localhost:5001/swagger`
- OpenAPI spec at `https://localhost:5001/swagger/v1/swagger.json`

## Configuration Files

### AppSettings Structure

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "..."
  },
  "Jwt": {
    "Secret": "...",
    "Issuer": "...",
    "Audience": "...",
    "ExpirationMinutes": 15,
    "RefreshTokenExpirationDays": 7
  },
  "App": {
    "FrontendUrl": "http://localhost:5173"
  },
  "Application": {
    "BaseUrl": "http://localhost:5173"
  },
  "Stripe": {
    "SecretKey": "sk_test_...",
    "PublishableKey": "pk_test_...",
    "WebhookSecret": "whsec_..."
  },
  "SmtpSettings": {
    "Host": "...",
    "Port": 587,
    "Username": "...",
    "Password": "...",
    "FromEmail": "...",
    "FromName": "..."
  }
}
```

### Rate Limiting Configuration (Program.cs)

```csharp
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("PublicEndpoints", limiterOptions =>
    {
        limiterOptions.PermitLimit = 10;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
    });
    options.AddFixedWindowLimiter("PdfGeneration", limiterOptions =>
    {
        limiterOptions.PermitLimit = 5;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
    });
});
```

## Database Schema

### Core Entities

- **User** - ASP.NET Identity user (TenantId = UserId for freelancers)
- **Client** - Customer records with name, email, rate
- **Invoice** - Invoice header with status, PublicGuid, line items
- **InvoiceLineItem** - Individual line items with description, quantity, rate
- **TimeEntry** - Tracked time with client, duration, billed status
- **RecurringProfile** - Recurring invoice configuration with interval
- **Payment** - Payment records with Stripe IDs, fees, receipt URL

### Key Indexes

- `IX_Invoices_TenantId` - Multi-tenant filtering
- `IX_Invoices_PublicGuid` - Unique, public invoice lookup
- `IX_TimeEntries_TenantId_IsBilled` - Unbilled time entries
- `IX_RecurringProfiles_NextRunDate` - Hangfire job filtering
- `IX_Payments_StripePaymentIntentId` - Idempotency checks
