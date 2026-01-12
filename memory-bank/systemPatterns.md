# System Patterns: Freelancer Freedom

## Architecture Overview

**Freelancer Freedom** follows **Clean Architecture** principles with strict dependency rules:

- **Core** (Domain) depends on nothing
- **Application** depends only on Core
- **Infrastructure** and **API** depend on Core and Application
- **Worker** depends on Infrastructure (for Hangfire jobs)

This creates a testable, maintainable system where business logic is isolated from frameworks and infrastructure.

## Project Structure

```text
FreelancerFreedom/
├── src/
│   ├── FreelancerFreedom.Core          # Domain entities, interfaces, exceptions
│   ├── FreelancerFreedom.Application   # Use cases, DTOs, validators (MediatR)
│   ├── FreelancerFreedom.Infrastructure # EF Core, Stripe, PDF, Email
│   ├── FreelancerFreedom.API           # Controllers, middleware, auth
│   └── FreelancerFreedom.Worker        # Hangfire server (recurring jobs)
├── tests/
│   ├── FreelancerFreedom.UnitTests
│   └── FreelancerFreedom.IntegrationTests
└── frontend/                            # React 19 + Vite + TypeScript
```

## Key Architectural Decisions

### 1. Multi-Tenancy Strategy

**Decision:** Row-Level Security via EF Core Global Query Filters

**Why:** Prevents data leaks at the database driver level, not just API level. Even if a developer forgets to filter by `TenantId` in a query, the filter is automatically applied.

**Implementation:**

```csharp
// In DbContext.OnModelCreating
modelBuilder.Entity<Invoice>()
    .HasQueryFilter(x => x.TenantId == _currentTenantService.Id);
```

All entities that contain user data (`Invoice`, `Client`, `TimeEntry`, `RecurringProfile`, `Payment`) include a `TenantId` property.

**Bypassing Filters (Public Endpoints Only):**

```csharp
// PublicController uses IgnoreQueryFilters for guest access
var invoice = await _context.Invoices
    .IgnoreQueryFilters()
    .FirstOrDefaultAsync(i => i.PublicGuid == publicGuid);
```

### 2. Optimistic UI Pattern

**Decision:** TanStack Query mutations with optimistic updates

**Why:** Creates 0ms perceived latency, making the app feel instant while maintaining data integrity.

**Implementation Pattern:**

```typescript
// Frontend hook
export function useUpdateInvoiceStatus() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, status }) => invoicesService.updateStatus(id, { status }),
    onMutate: async ({ id, status }) => {
      // Cancel outgoing refetches
      await queryClient.cancelQueries({ queryKey: ['invoices'] });

      // Snapshot previous value
      const previousInvoices = queryClient.getQueryData(['invoices']);

      // Optimistically update
      queryClient.setQueryData(['invoices'], (old) => ({
        ...old,
        invoices: old.invoices.map(inv =>
          inv.id === id ? { ...inv, status } : inv
        ),
      }));

      return { previousInvoices };
    },
    onError: (err, variables, context) => {
      // Rollback on error
      queryClient.setQueryData(['invoices'], context.previousInvoices);
      toast.error('Failed to update invoice');
    },
    onSettled: () => {
      queryClient.invalidateQueries({ queryKey: ['invoices'] });
    },
  });
}
```

### 3. Background Job Architecture

**Decision:** Hangfire with PostgreSQL storage for recurring invoice generation

**Why:**

- Native .NET integration
- Persistent storage (survives app restarts)
- Built-in retry logic and monitoring dashboard

**Job Schedule:**

- Daily job at 00:00 UTC checks for `RecurringProfile` records where `NextRunDate <= Today`
- Generates invoice, creates PDF, sends email
- Updates `NextRunDate` and `LastRunStatus`

**Implementation:**

```csharp
// RecurringInvoiceJob - executed daily by Hangfire
public async Task ExecuteAsync()
{
    var today = DateTime.UtcNow.Date;
    var profiles = await _context.RecurringProfiles
        .Where(p => p.Status == RecurringProfileStatus.Active && p.NextRunDate <= today)
        .ToListAsync();

    foreach (var profile in profiles)
    {
        // Create invoice from profile
        // Generate PDF
        // Send email
        // Update NextRunDate based on interval
    }
}
```

### 4. State Management Strategy (Frontend)

#### Server State: TanStack Query (React Query)

- Fetching invoices, clients, time entries, recurring profiles
- Automatic caching, deduplication, refetching
- Optimistic updates with automatic rollback

#### Global State: React Context

- Active timer state (TimerContext) - persists across navigation
- User session/authentication (AuthContext)
- Theme/preferences

#### Local State: useState

- Form inputs, modals, dropdowns

**Why:** Separation of concerns. Server state belongs to React Query, app-wide state to Context, component state to useState.

### 5. Security Patterns

#### Authentication

- ASP.NET Identity for user management
- JWT tokens for API authentication (15-min expiration)
- Refresh token rotation for long sessions (7-day expiration)

#### Authorization

- Every API endpoint validates JWT and extracts `TenantId`
- Current tenant stored in scoped service (`ICurrentTenantService`)
- EF Core filters automatically apply tenant restriction

#### Public Payment Pages

- Unique GUID per invoice (`Invoice.PublicGuid` with unique index)
- No authentication required for `/api/public/invoices/{guid}` endpoint
- `[AllowAnonymous]` attribute makes auth bypass explicit
- Rate limiting prevents GUID enumeration attacks

#### Rate Limiting (Implemented)

```csharp
// Program.cs
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Public endpoints: 10 requests per minute
    options.AddFixedWindowLimiter("PublicEndpoints", limiterOptions =>
    {
        limiterOptions.PermitLimit = 10;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 2;
    });

    // PDF generation: 5 requests per minute
    options.AddFixedWindowLimiter("PdfGeneration", limiterOptions =>
    {
        limiterOptions.PermitLimit = 5;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 1;
    });
});
```

#### XSS Prevention

- HTML encoding in email bodies using `HttpUtility.HtmlEncode()`
- Prevents injection via client names, invoice numbers

### 6. Payment Integration Pattern (Stripe)

**Decision:** PaymentIntent API with webhook confirmation

**Why:**

- PaymentIntent handles complex payment flows (3DS, failures)
- Webhooks ensure payment is confirmed even if client closes browser
- Idempotency prevents duplicate payments

**Implementation:**

```csharp
// Creating PaymentIntent
public async Task<PaymentIntentResult> CreatePaymentIntentAsync(Guid invoiceId, decimal amount)
{
    var options = new PaymentIntentCreateOptions
    {
        Amount = (long)(amount * 100), // Stripe uses cents
        Currency = "usd",
        Metadata = new Dictionary<string, string>
        {
            { "invoiceId", invoiceId.ToString() }
        }
    };
    var intent = await _paymentIntentService.CreateAsync(options);
    return new PaymentIntentResult(intent.Id, intent.ClientSecret);
}

// Webhook handler with idempotency
public async Task HandlePaymentSucceeded(PaymentIntent paymentIntent)
{
    // Check for existing payment (by both InvoiceId and PaymentIntentId)
    var existingPayment = await _context.Payments
        .FirstOrDefaultAsync(p =>
            p.InvoiceId == invoiceId ||
            p.StripePaymentIntentId == paymentIntent.Id);

    if (existingPayment != null)
    {
        if (existingPayment.StripePaymentIntentId == paymentIntent.Id)
            return; // Webhook retry - already processed
        throw new DomainException("Payment already recorded");
    }

    // Record payment with fee tracking
    var chargeDetails = await _stripeService.GetChargeDetailsAsync(chargeId);
    var payment = new Payment
    {
        GrossAmount = chargeDetails.GrossAmount,
        StripeFee = chargeDetails.Fee,
        NetAmount = chargeDetails.NetAmount,
        ReceiptUrl = chargeDetails.ReceiptUrl
    };
}
```

**Webhook Error Handling:**

- Return 500 for transient errors (database unavailable) → Stripe retries
- Return 200 for domain errors (invoice not found) → Stripe won't retry

### 7. Error Handling Strategy

#### Frontend

- Optimistic updates with automatic rollback on error
- Toast notifications for user-facing errors (Sonner)
- Error boundaries for React component crashes

#### Backend

- Global exception middleware captures unhandled exceptions
- Structured logging (Serilog)
- Validation errors return 400 with detailed messages
- Domain exceptions (e.g., `InvoiceAlreadyPaidException`) return appropriate status codes

### 8. PDF Generation Pattern

**Decision:** QuestPDF library for programmatic PDF creation

**Why:**

- Pure C# (no external dependencies like wkhtmltopdf)
- Fast (< 2 second requirement achieved)
- Fluent API for layouts

**Implementation:**

- PDF generation happens synchronously in API request (for immediate download)
- For background jobs, PDF is generated and attached to email
- Service interface in Core (`IPdfService`), implementation in Infrastructure (`InvoicePdfService`)

### 9. Email Service Pattern

**Decision:** Dual service implementation for development vs production

**Why:**

- Development doesn't require SMTP server configuration
- Easy to see email content in console logs
- Production uses real SMTP for delivery

**Implementation:**

```csharp
// Interface in Core
public interface IEmailService
{
    Task SendEmailAsync(string toEmail, string toName, string subject,
        string htmlBody, byte[]? pdfBytes = null, string? pdfFileName = null);
}

// DevEmailService - logs to console
public class DevEmailService : IEmailService
{
    public Task SendEmailAsync(...)
    {
        _logger.LogInformation("Email to: {To}, Subject: {Subject}", toEmail, subject);
        return Task.CompletedTask;
    }
}

// EmailService - sends via SMTP
public class EmailService : IEmailService
{
    public async Task SendEmailAsync(...)
    {
        using var client = new SmtpClient();
        // Send via SMTP
    }
}
```

### 10. Authenticated File Download Pattern

**Decision:** Blob fetch instead of window.open for PDF downloads

**Why:**

- `window.open()` doesn't include JWT token in request
- Blob fetch allows authenticated download with proper authorization

**Implementation:**

```typescript
async downloadInvoicePdf(id: string): Promise<void> {
  const response = await api.get(`/invoices/${id}/pdf`, {
    responseType: 'blob',
  });

  const blob = new Blob([response.data], { type: 'application/pdf' });
  const url = window.URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;

  // Extract filename from content-disposition header
  const contentDisposition = response.headers['content-disposition'];
  const filenameMatch = contentDisposition?.match(/filename="?(.+?)"?$/);
  link.download = filenameMatch ? filenameMatch[1] : `invoice-${id}.pdf`;

  document.body.appendChild(link);
  link.click();
  document.body.removeChild(link);
  window.URL.revokeObjectURL(url);
}
```

## Component Relationships

### Invoice Lifecycle

```text
TimeEntry (IsBilled: false)
    ↓ Convert to Invoice
Invoice (Status: Draft)
    ↓ Send to Client
Invoice (Status: Sent) + PDF Generated + Email Sent
    ↓ Client Pays via Stripe
Stripe Webhook Received (payment_intent.succeeded)
    ↓ Record Payment + Update Status
Invoice (Status: Paid) + Payment Created
```

### Recurring Invoice Flow

```text
RecurringProfile (NextRunDate: 2026-01-15, Status: Active)
    ↓ Hangfire Job (Daily Check at 00:00 UTC)
Invoice Created (Status: Sent)
    ↓ PDF + Email
RecurringProfile.NextRunDate Updated (2026-02-15)
RecurringProfile.LastRunStatus = Success
```

### Timer State Machine

```text
No Active Timer
    ↓ Start Timer (Client: X)
Active Timer (ClientId: X, StartTime: now)
    ↓ Start New Timer (ClientId: Y)
Previous Timer Saved as TimeEntry
Active Timer (ClientId: Y)
    ↓ Stop Timer
TimeEntry Created (IsBilled: false)
```

### Payment Flow

```text
Client Views Public Invoice (/pay/:publicGuid)
    ↓ Click "Pay Now"
Create PaymentIntent via API
    ↓ Return clientSecret
Stripe Elements renders payment form
    ↓ Client submits payment
Stripe processes payment
    ↓ payment_intent.succeeded webhook
Webhook Handler:
  1. Validate signature
  2. Check idempotency (InvoiceId + PaymentIntentId)
  3. Get charge details (fee, receipt URL)
  4. Create Payment record
  5. Update Invoice status to Paid
```

## Critical Implementation Paths

### Path 1: Optimistic Invoice Status Update

1. User clicks "Mark as Paid" in UI
2. TanStack Query mutation fires
3. `onMutate` optimistically updates cache
4. API request sent to `/api/invoices/{id}/status`
5. API validates JWT, extracts TenantId
6. EF Core query filters by TenantId automatically
7. Invoice status updated in database
8. Success response triggers cache invalidation
9. If error, `onError` reverts to previous state, toast shown

### Path 2: Send Invoice Flow

1. User clicks "Send" on draft invoice
2. `SendInvoiceCommand` triggered via MediatR
3. Invoice status updated to `Sent`
4. PDF generated using QuestPDF
5. Email composed with:
   - HTML-encoded client name and invoice number
   - Full URL to public invoice page
   - PDF attachment
6. Email sent via `IEmailService`
7. Frontend cache invalidated, UI updates

### Path 3: Public Invoice View

1. Client clicks link in email: `{FrontendUrl}/pay/{publicGuid}`
2. React router loads `PublicInvoice` component
3. API call to `GET /api/public/invoices/{publicGuid}`
4. Rate limiter checks request count (10/min limit)
5. Controller uses `IgnoreQueryFilters()` to bypass tenant filter
6. Query by `PublicGuid` (unique indexed column)
7. Invoice data returned with client and line items
8. Client can download PDF via public PDF endpoint (5/min limit)

### Path 4: Recurring Invoice Generation (Hangfire)

1. Daily job executes at 00:00 UTC
2. Query: `RecurringProfiles.Where(x => x.NextRunDate <= Today && x.Status == Active)`
3. For each profile:
   - Create new `Invoice` entity with line items
   - Generate PDF using QuestPDF
   - Send email via `IEmailService` with public link
   - Calculate next run date based on interval
   - Update `NextRunDate`, `LastRunDate`, `LastRunStatus`
4. If failure: Set `LastRunStatus = Failed`, log error

### Path 5: Stripe Payment Webhook

1. Stripe sends `payment_intent.succeeded` webhook
2. API validates webhook signature (security)
3. Extract PaymentIntent ID and charge ID
4. Check idempotency (existing payment by InvoiceId OR PaymentIntentId)
5. If duplicate PaymentIntentId, return existing payment (webhook retry)
6. Get charge details from Stripe (fee, receipt URL)
7. Create Payment record with GrossAmount, StripeFee, NetAmount
8. Update Invoice status to Paid
9. Return 200 OK

## Design Patterns in Use

- **Repository Pattern:** Interface in Core, EF Core implementation in Infrastructure
- **CQRS (Lite):** MediatR separates commands (CreateInvoice) from queries (GetInvoices)
- **Unit of Work:** EF Core DbContext manages transactions
- **Dependency Injection:** .NET DI container for all services
- **Options Pattern:** `IOptions<AppSettings>` for configuration
- **Factory Pattern:** PDF generation uses factory to select template based on invoice type
- **Strategy Pattern:** Email services (DevEmailService, EmailService) implement `IEmailService`
- **Service Locator (Avoided):** All dependencies injected via constructor

## Known Technical Debt

1. **MapToDto Duplication:** Multiple handlers have identical `MapToDto` methods
   - Consider: Shared mapper class or AutoMapper
   - Impact: Maintenance burden when DTO changes

2. **NU1903 Vulnerability Warnings:** Newtonsoft.Json 11.0.1 from QuestPDF
   - Risk: Low (only used for PDF generation)
   - Mitigation: Monitor for QuestPDF updates
