# Active Context: Freelancer Freedom

## Current Work Focus
**Status:** Epic 5 Complete - Ready for Epic 6
**Date:** January 11, 2026
**Branch:** epic-5 (pushed to remote)

Epics 1-5 are complete with all code review fixes applied. The application now has full invoicing, time tracking, recurring profiles, and Stripe payment integration.

## Recent Changes

### Epic 5: Automation & Payments (Just Completed)
- **Recurring Invoice Profiles:** CRUD with Weekly/Monthly/Annually intervals
- **Stripe Integration:** PaymentIntent creation, Stripe Elements in frontend
- **Webhook Handler:** payment_intent.succeeded with idempotency checks
- **Hangfire Job:** Daily recurring invoice generation at 00:00 UTC
- **Fee Tracking:** GrossAmount, StripeFee, NetAmount per payment
- **Code Review Fixes Applied:**
  - Payment idempotency checks both InvoiceId AND PaymentIntentId
  - Webhook returns 500 for transient errors, 200 for domain errors
  - Consolidated GetChargeDetailsAsync (single Stripe API call)
  - StartDate removed from UpdateRecurringProfileRequest
  - Frontend types aligned with backend

### Epic 4: Time Tracking (Complete)
- Global timer component with React Context
- Timer persistence in localStorage
- Time entry CRUD with billed/unbilled filtering
- Convert unbilled time entries to invoice

### Epic 3: Public View & PDF Engine (Complete)
- QuestPDF for professional invoice PDFs
- Public invoice page at `/pay/:publicGuid`
- Email delivery with PDF attachment
- Rate limiting on public endpoints

### Epics 1-2: Foundation & Core Invoicing (Complete)
- Clean Architecture project structure
- JWT authentication with refresh tokens
- Multi-tenant security with EF Core Global Query Filters
- Client and Invoice CRUD with optimistic UI

## Next Steps

### Immediate Priority: Epic 6 - Polish & Production Readiness
The next epic to implement includes:

1. **User Profile Management**
   - Edit profile (name, business info)
   - Upload business logo for invoices
   - Timezone settings

2. **Settings Page**
   - Business information configuration
   - Invoice defaults (tax rate, payment terms)
   - Email notification preferences

3. **Multi-Currency Support**
   - Currency selection per invoice
   - Exchange rate handling

4. **Reporting & Analytics**
   - Revenue reports by period
   - Client payment history
   - Export to CSV/Excel

5. **Production Deployment**
   - Docker containerization
   - Azure App Service deployment
   - SSL/TLS configuration
   - Production database setup

## Active Decisions and Considerations

### Decisions Made (Epic 5)
1. **Payment Idempotency:** Check both InvoiceId AND PaymentIntentId to handle webhook retries
2. **Webhook Error Codes:** Return 500 for transient errors (triggers Stripe retry), 200 for domain errors
3. **Fee Tracking:** Store GrossAmount, StripeFee, NetAmount for accurate financial reporting
4. **StartDate Immutable:** Cannot change recurring profile start date after creation
5. **Base URL from Config:** Use IConfiguration instead of hardcoded URLs

### Technical Debt to Monitor
- **MapToDto Duplication:** Multiple handlers have identical MapToDto methods - consider shared mapper
- **NU1903 Warnings:** Newtonsoft.Json vulnerability from QuestPDF (low risk, only PDF generation)

## Important Patterns and Preferences

### Code Style
- **C#:** Microsoft C# coding conventions
- **TypeScript:** Airbnb style guide with React-specific rules
- **Naming:**
  - C# entities: PascalCase (e.g., `Invoice`, `TimeEntry`, `RecurringProfile`)
  - TypeScript components: PascalCase (e.g., `InvoiceList.tsx`)
  - API endpoints: kebab-case (e.g., `/api/time-entries`, `/api/recurring-profiles`)

### Git Workflow
- Branch naming: `epic-N` for epic branches
- Feature branches: `feature/story-NNN-description`
- Remote name: `Fintech_Project` (not origin)

### Testing Strategy
- **Unit Tests:** 1 passing (business logic)
- **Integration Tests:** 9 passing (API endpoints, tenant isolation)
- **Target Coverage:** 80% for Core/Application, 60% overall

## Learnings and Project Insights

### Key Insights from Epic 5
1. **Webhook idempotency is critical:** Same PaymentIntent can trigger multiple webhooks
2. **Error handling affects retry behavior:** 500 = Stripe retries, 200 = handled
3. **Fee tracking needs Stripe BalanceTransaction:** Charge alone doesn't have fee info
4. **IConfiguration for URLs:** Never hardcode URLs that might vary between environments

### Risks for Epic 6
1. **Multi-currency complexity:** Exchange rates, display formatting, Stripe currency handling
2. **File upload security:** Business logo uploads need validation and storage strategy
3. **Production environment:** Database migrations, secrets management, monitoring

## Context for Next Session
When work resumes, the first task should be:
1. Review requirements for Epic 6
2. Create `docs/plans/epic-6-production-readiness.md` planning document
3. Implement user profile management
4. Add settings page with business configuration
5. Set up Docker containerization for deployment

## Git Status
- **Current Branch:** epic-5
- **Remote:** Fintech_Project
- **Last Commit:** Epic 5 code review fixes
- **All tests passing:** 10/10

## Build Status
- **Backend:** Builds successfully (0 errors, 0 warnings)
- **Frontend:** Builds successfully

## API Endpoints (30+)
### Authentication
- `POST /api/auth/register`
- `POST /api/auth/login`
- `POST /api/auth/refresh`

### Clients
- `GET /api/clients`
- `GET /api/clients/{id}`
- `POST /api/clients`
- `PUT /api/clients/{id}`
- `DELETE /api/clients/{id}`

### Invoices
- `GET /api/invoices`
- `GET /api/invoices/{id}`
- `POST /api/invoices`
- `PUT /api/invoices/{id}`
- `DELETE /api/invoices/{id}`
- `PATCH /api/invoices/{id}/status`
- `POST /api/invoices/{id}/send`
- `GET /api/invoices/{id}/pdf`

### Time Entries
- `GET /api/time-entries`
- `GET /api/time-entries/{id}`
- `POST /api/time-entries`
- `PUT /api/time-entries/{id}`
- `DELETE /api/time-entries/{id}`
- `POST /api/time-entries/convert-to-invoice`

### Recurring Profiles
- `GET /api/recurring-profiles`
- `GET /api/recurring-profiles/{id}`
- `POST /api/recurring-profiles`
- `PUT /api/recurring-profiles/{id}`
- `DELETE /api/recurring-profiles/{id}`
- `PATCH /api/recurring-profiles/{id}/status`

### Payments
- `POST /api/payments/create-intent`
- `POST /api/webhooks/stripe`

### Public (No Auth)
- `GET /api/public/invoices/{publicGuid}`
- `GET /api/public/invoices/{publicGuid}/pdf`
- `POST /api/public/invoices/{publicGuid}/pay`

### Dashboard
- `GET /api/dashboard`
