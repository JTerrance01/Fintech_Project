# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**Freelancer Freedom** is a SaaS invoicing platform for freelancers with optimistic UI (zero-latency feel) and multi-tenant security. Tech stack: React 19 + .NET 10 + PostgreSQL + Hangfire.

## Architecture

Clean Architecture with strict dependency rules:
- **Core** → Domain entities, interfaces, exceptions (depends on nothing)
- **Application** → Use cases, DTOs, validators via MediatR (depends on Core)
- **Infrastructure** → EF Core, Stripe, QuestPDF (depends on Core, Application)
- **API** → Controllers, middleware, auth (depends on Core, Application)
- **Worker** → Hangfire background jobs (depends on Infrastructure)

```
FreelancerFreedom/
├── src/
│   ├── FreelancerFreedom.Core
│   ├── FreelancerFreedom.Application
│   ├── FreelancerFreedom.Infrastructure
│   ├── FreelancerFreedom.API
│   └── FreelancerFreedom.Worker
├── tests/
│   ├── FreelancerFreedom.UnitTests
│   └── FreelancerFreedom.IntegrationTests
└── frontend/                            # React 19 + Vite + TypeScript
```

## Common Commands

### Backend (.NET)
```bash
# Build
dotnet build

# Run API (development)
dotnet run --project src/FreelancerFreedom.API

# Run with hot reload
dotnet watch run --project src/FreelancerFreedom.API

# Run Hangfire Worker (separate terminal)
dotnet run --project src/FreelancerFreedom.Worker

# Run all tests
dotnet test

# Run specific test
dotnet test --filter "FullyQualifiedName~TestClassName.TestMethodName"

# Run with coverage
dotnet test --collect:"XPlat Code Coverage"
```

### EF Core Migrations
```bash
# Create migration
dotnet ef migrations add MigrationName --project src/FreelancerFreedom.Infrastructure --startup-project src/FreelancerFreedom.API

# Apply migrations
dotnet ef database update --project src/FreelancerFreedom.Infrastructure --startup-project src/FreelancerFreedom.API
```

### Frontend (React)
```bash
cd frontend

# Development server
npm run dev

# Production build
npm run build

# Type check
npm run type-check

# Lint
npm run lint

# Run tests
npm test
```

### Stripe CLI (webhook testing)
```bash
stripe listen --forward-to https://localhost:5001/api/webhooks/stripe
stripe trigger payment_intent.succeeded
```

## Critical Patterns

### Multi-Tenancy (CRITICAL)
All user data entities (`Invoice`, `Client`, `TimeEntry`, `RecurringProfile`) have `TenantId`. EF Core Global Query Filters automatically apply tenant isolation:
```csharp
modelBuilder.Entity<Invoice>().HasQueryFilter(x => x.TenantId == _currentTenantService.Id);
```
**Never bypass these filters.** Integration tests must prove User A cannot access User B's data.

### Optimistic UI
All status changes use React 19 `useOptimistic` hook. UI updates immediately, backend call is async, auto-revert on failure. This is the core product differentiator.

### State Management (Frontend)
- **Server State:** TanStack Query (React Query) - fetching, caching, mutations
- **Global State:** React Context - active timer, user session
- **Local State:** useState - forms, modals

## Key Technical Decisions

1. **QuestPDF** for PDF generation (pure C#, <2s requirement)
2. **Hangfire** with PostgreSQL storage for recurring invoice jobs (daily at 00:00 UTC)
3. **JWT** tokens with 15-min expiration, 7-day refresh tokens
4. **Stripe webhooks** use `payment_intent.succeeded` event (signature validation required)

## Documentation

- `docs/freelancer-freedom-prd.md` - Product requirements
- `docs/freelancer-freedom-architecture.md` - Architecture decisions
- `docs/plans/epic-*.md` - Implementation plans by epic
- `memory-bank/` - Project context files for AI assistants

## Local Development

Prerequisites: .NET 10 SDK, Node.js 20+, PostgreSQL 16 (Docker recommended)

Docker Compose for databases:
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

API runs at `https://localhost:5001`, Swagger at `/swagger`, Hangfire dashboard at `/hangfire`.
