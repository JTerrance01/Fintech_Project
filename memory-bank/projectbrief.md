# Project Brief: Freelancer Freedom

## Vision
A sleek, high-performance invoicing platform designed for modern freelancers. It eliminates the sluggishness of traditional finance tools by leveraging optimistic UI updates (React 19) and a secure, robust backend (.NET 10), making the administrative side of freelancing feel as fast and fluid as the creative side.

## Core Problem
- **Laggy Admin:** Traditional invoicing apps feel heavy and slow
- **Context Switching:** Freelancers lose momentum wrestling with clunky finance tools
- **Trust & Speed Gap:** Users need immediate feedback (speed) combined with absolute data integrity (security)
- **Fragmented Workflow:** Freelancers juggle separate tools for time tracking, invoicing, and payments

## Target Audience
**Primary Persona:** "The Modern Digital Freelancer" (Developers, Designers, Consultants)
- Tech-savvy, values aesthetics and keyboard-driven workflows
- Needs to send invoices in seconds, track time effortlessly, and automate recurring revenue

## Solution Scope (MVP Features)

### 1. Optimistic Dashboard (Core)
- Visual overview: Total Outstanding, Total Paid, and MRR (Monthly Recurring Revenue)
- Optimistic UI: Instant status updates (Pending → Paid) via React 19 `useOptimistic` (0ms perceived latency)

### 2. Integrated Time Tracking
- Persistent global timer (React Context) to track billable work
- Convert unbilled hours to invoice with one-click
- Manual entry for past hours or adjustments

### 3. Recurring Invoices (Automation)
- Subscription logic with billing cycles (Weekly, Monthly, Annually)
- Auto-send: Background jobs generate and email PDFs automatically
- Subscription dashboard to manage active retainers

### 4. Payment Integration
- Stripe integration with "Pay Now" links embedded in invoices
- Webhook handling to automate "Mark as Paid" status
- Fee management logic

## Success Metrics
1. **Perceived Latency:** "Mark as Paid" actions must reflect instantly (0ms)
2. **Generation Speed:** PDFs must generate < 2 seconds
3. **Automation Reliability:** Recurring invoices trigger with 100% reliability on scheduled dates

## Technology Stack
- **Frontend:** React 19 with Vite + TypeScript + Tailwind CSS
- **Backend:** .NET 10 (ASP.NET Core Web API)
- **Database:** PostgreSQL 16 with Entity Framework Core 9
- **Background Jobs:** Hangfire with PostgreSQL storage
- **Payment Processing:** Stripe (PaymentIntent API + Webhooks)
- **PDF Generation:** QuestPDF (pure C#)
- **Security:** Strict RBAC (Role-Based Access Control) with complete data isolation between users

## Key Constraints
- Multi-tenant architecture with tenant isolation enforced at database level via EF Core Global Query Filters
- Clean Architecture pattern (Core → Application → Infrastructure → API → Worker)
- Optimistic-first UI philosophy: UI assumes success, backend enforces truth
- MediatR CQRS pattern for command/query separation
- FluentValidation for all request DTOs
