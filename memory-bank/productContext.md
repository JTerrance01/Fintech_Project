# Product Context: Freelancer Freedom

## Why This Exists
Freelancers currently face a frustrating paradox: they spend their days building fast, beautiful products for clients, but their own administrative tools (invoicing, time tracking, payments) feel sluggish and dated. This disconnect creates friction in their workflow and makes the business side of freelancing feel like a chore.

**Freelancer Freedom** exists to bring the same speed and polish freelancers deliver to their clients, back to their own administrative work.

## Problems We Solve

### Problem 1: Laggy Administrative Experience
**Current State:** Traditional invoicing tools (FreshBooks, QuickBooks) have noticeable UI lag when updating invoice statuses, generating PDFs, or switching between screens.

**Our Solution:** Optimistic UI patterns make every action feel instant. When a user marks an invoice as "Paid," the UI updates immediately (0ms), while the backend processes asynchronously. If the backend fails, we gracefully revert.

### Problem 2: Fragmented Workflow
**Current State:** Freelancers juggle multiple tools:
- Toggl/Harvest for time tracking
- QuickBooks/FreshBooks for invoicing
- Stripe/PayPal for payments
- Manual spreadsheets for recurring revenue tracking

**Our Solution:** One integrated platform where:
- The global timer persists across all screens
- Time entries convert to invoices with one click
- Payment links are automatically embedded
- Recurring invoices send themselves

### Problem 3: Recurring Revenue Blindness
**Current State:** Freelancers with retainer clients manually create the same invoice every month, risking missed payments and lost revenue.

**Our Solution:** Recurring Invoice Profiles that automatically generate and send invoices on schedule. The dashboard prominently displays MRR (Monthly Recurring Revenue) to help freelancers understand their baseline income.

## How It Should Work

### User Journey 1: First-Time Invoice
1. Freelancer signs up and logs in
2. Creates a Client record (Name, Email, Rate)
3. Tracks time using the global stopwatch
4. Clicks "Convert to Invoice" from unbilled time entries
5. Reviews auto-populated invoice, clicks "Send"
6. PDF generates in < 2 seconds, email sent with payment link
7. Client receives email, clicks "Pay Now," pays via Stripe
8. Freelancer's dashboard updates instantly to show "Paid" status

### User Journey 2: Recurring Retainer
1. Freelancer creates a Recurring Profile for a retainer client
2. Sets billing cycle (e.g., "Monthly on the 1st")
3. Saves and forgets
4. Every month at 00:00 UTC, Hangfire job generates invoice automatically
5. Client receives email with PDF and payment link
6. Freelancer wakes up to see MRR reflected in dashboard

### User Journey 3: Client Payment (Guest)
1. Client receives invoice email
2. Clicks public payment link (no login required)
3. Sees clean payment page with invoice details
4. Enters card via Stripe Elements
5. Pays, sees confirmation
6. Freelancer's UI updates optimistically, then confirmed via webhook

## User Experience Goals

### Speed
- **0ms perceived latency** on all UI actions (optimistic updates)
- **< 2 second** PDF generation
- **Persistent timer** that never loses state, even during navigation

### Aesthetics
- Modern, clean Tailwind CSS design
- Consistent with design systems freelancers build for clients
- No visual clutter; every element serves a purpose

### Trust
- Optimistic UI creates speed, but clear error handling builds trust
- Toast notifications on failure with automatic revert
- Security through tenant isolation (enforced at database level)

### Automation
- "Set it and forget it" recurring invoices
- One-click conversions (time → invoice)
- Automatic payment status updates via webhooks

## Success Criteria
Users should feel that:
1. This tool is **faster** than any invoicing app they've used
2. They can **trust** it with their business (no data leaks, reliable automation)
3. They spend **less time** on admin and **more time** on billable work
4. The tool **feels like something they would build** (modern, polished, fast)

## Implemented Features (Epics 1-5)

### Foundation & Identity (Epic 1)
- User registration and authentication (JWT + refresh tokens)
- Multi-tenant data isolation
- Clean Architecture project structure

### Core Invoicing (Epic 2)
- Client management (CRUD)
- Invoice management with line items
- Invoice number auto-generation (INV-YYYY-NNN)
- Status management (Draft → Sent → Paid/Cancelled/Failed)
- Dashboard with summary statistics

### Public View & PDF Engine (Epic 3)
- PDF generation with QuestPDF
- Public invoice view at `/pay/:publicGuid`
- Email delivery with PDF attachment
- Rate limiting on public endpoints

### Time Tracking (Epic 4)
- Global timer with React Context
- Timer persistence in localStorage
- Time entry CRUD operations
- Unbilled time entries list
- Convert time entries to invoice

### Automation & Payments (Epic 5)
- Recurring invoice profiles (Weekly/Monthly/Annually)
- Stripe payment integration (PaymentIntent + Elements)
- Webhook handling for payment confirmation
- Hangfire daily job for recurring invoice generation
- Transaction fee tracking (GrossAmount, StripeFee, NetAmount)
- MRR (Monthly Recurring Revenue) calculation
