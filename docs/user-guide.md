# Freelancer Freedom User Guide

A step-by-step guide to using Freelancer Freedom for managing your freelance invoicing, time tracking, and payments.

## Table of Contents

1. [Getting Started](#getting-started)
2. [Dashboard Overview](#dashboard-overview)
3. [Managing Clients](#managing-clients)
4. [Time Tracking](#time-tracking)
5. [Creating Invoices](#creating-invoices)
6. [Sending Invoices](#sending-invoices)
7. [Recurring Invoices](#recurring-invoices)
8. [Receiving Payments](#receiving-payments)
9. [Viewing Reports](#viewing-reports)

---

## Getting Started

### Creating Your Account

1. Navigate to the application at `http://localhost:5173` (development) or your production URL
2. Click **Register** on the login page
3. Enter your details:
   - Email address
   - Password (minimum 8 characters, with uppercase, lowercase, and number)
4. Click **Create Account**
5. You'll be automatically logged in and redirected to the dashboard

### Logging In

1. Navigate to the application
2. Enter your email and password
3. Click **Log In**
4. Your session will remain active for 7 days (using refresh tokens)

---

## Dashboard Overview

The dashboard provides a quick overview of your freelance business:

### Key Metrics

- **Total Outstanding**: Sum of all unpaid invoices
- **Total Paid**: Sum of all paid invoices (current month)
- **MRR (Monthly Recurring Revenue)**: Your predictable monthly income from recurring profiles
- **Net Revenue**: Total paid minus Stripe processing fees

### Recent Activity

- View your 5 most recent invoices
- See invoice status at a glance (Draft, Sent, Paid)
- Quick actions to view or edit invoices

---

## Managing Clients

Before creating invoices, you need to add your clients.

### Adding a New Client

1. Navigate to **Clients** in the sidebar
2. Click **Add Client**
3. Fill in the client details:
   - **Name** (required): Client or company name
   - **Email** (required): Where invoices will be sent
   - **Hourly Rate**: Default rate for time entries (optional)
   - **Address**: Client's billing address (optional)
4. Click **Save Client**

### Editing a Client

1. Go to **Clients**
2. Find the client in the list
3. Click the **Edit** button (pencil icon)
4. Update the information
5. Click **Save Changes**

### Deleting a Client

1. Go to **Clients**
2. Find the client in the list
3. Click the **Delete** button (trash icon)
4. Confirm the deletion

> **Note**: You cannot delete a client who has associated invoices or time entries.

---

## Time Tracking

Track your billable hours with the global timer or manual entries.

### Using the Global Timer

The timer is always visible in the navigation bar.

1. **Start Timer**:
   - Click the timer icon in the navbar
   - Select a client from the dropdown
   - Optionally add a description
   - Click **Start**

2. **While Running**:
   - The timer displays elapsed time (HH:MM:SS)
   - You can navigate to any page - the timer persists
   - The timer even survives page refreshes (saved to localStorage)

3. **Stop Timer**:
   - Click the **Stop** button
   - A time entry is automatically created
   - The entry is marked as "Unbilled"

### Manual Time Entry

For logging time after the fact:

1. Navigate to **Time Entries**
2. Click **Add Entry**
3. Fill in the details:
   - **Client**: Select from dropdown
   - **Date**: When the work was done
   - **Duration**: Hours and minutes
   - **Description**: What you worked on
4. Click **Save Entry**

### Viewing Time Entries

1. Go to **Time Entries**
2. Use filters to narrow down:
   - **Client**: Filter by specific client
   - **Date Range**: Select start and end dates
   - **Status**: Unbilled or Billed
3. View total hours and estimated value

### Converting Time to Invoice

1. Go to **Time Entries**
2. Check the boxes next to unbilled entries you want to invoice
3. Click **Convert to Invoice**
4. A new draft invoice is created with:
   - Line items for each time entry
   - Quantities based on hours worked
   - Rates from the client's hourly rate
5. The time entries are marked as "Billed"

---

## Creating Invoices

### Creating a New Invoice

1. Navigate to **Invoices**
2. Click **New Invoice**
3. Fill in the invoice details:

   **Header Information**:
   - **Client**: Select from dropdown (required)
   - **Invoice Date**: Date of the invoice
   - **Due Date**: When payment is expected

   **Line Items**:
   - Click **Add Line Item**
   - Enter description, quantity, and rate
   - The total is calculated automatically
   - Add as many line items as needed

   **Totals**:
   - **Subtotal**: Sum of all line items
   - **Tax Rate**: Enter percentage (e.g., 10 for 10%)
   - **Tax Amount**: Calculated automatically
   - **Total**: Subtotal + Tax

4. Click **Save as Draft**

### Invoice Statuses

| Status | Description |
|--------|-------------|
| **Draft** | Not yet sent to client |
| **Sent** | Delivered to client, awaiting payment |
| **Paid** | Payment received |
| **Cancelled** | Invoice voided |
| **Failed** | Payment attempt failed |

### Editing an Invoice

1. Go to **Invoices**
2. Click on the invoice to open it
3. Click **Edit** (only available for Draft invoices)
4. Make your changes
5. Click **Save Changes**

> **Note**: Once an invoice is sent, it cannot be edited. Create a new invoice or cancel and recreate.

---

## Sending Invoices

### Sending to Client

1. Open a Draft invoice
2. Click **Send Invoice**
3. The system will:
   - Generate a professional PDF
   - Send an email to the client with:
     - Invoice summary
     - PDF attachment
     - "Pay Now" link for online payment
   - Update status to "Sent"

### What the Client Receives

The client receives an email containing:
- Invoice number and date
- Amount due
- Link to view the invoice online
- Attached PDF for their records

### Public Invoice Page

When the client clicks the payment link:
1. They see the full invoice details (no login required)
2. They can download the PDF
3. They can pay online via Stripe (credit/debit card)

---

## Recurring Invoices

Set up automatic invoicing for retainer clients.

### Creating a Recurring Profile

1. Navigate to **Recurring** in the sidebar
2. Click **New Profile**
3. Configure the profile:

   **Basic Information**:
   - **Name**: Profile name (e.g., "Monthly Retainer - Acme Corp")
   - **Description**: What the recurring charge is for
   - **Client**: Select from dropdown
   - **Amount**: Invoice amount

   **Schedule**:
   - **Interval**: Weekly, Monthly, or Annually
   - **Start Date**: When the first invoice should be generated
   - **End Date**: Optional - when to stop generating invoices

4. Click **Create Profile**

### How Recurring Invoices Work

1. A background job runs daily at 00:00 UTC
2. It checks for profiles where:
   - Status is "Active"
   - Next Run Date is today or earlier
3. For each matching profile:
   - Creates a new invoice
   - Generates the PDF
   - Sends the email to the client
   - Updates the next run date

### Managing Profiles

**Pause a Profile**:
1. Open the profile
2. Click **Pause**
3. No invoices will be generated until resumed

**Resume a Profile**:
1. Open a paused profile
2. Click **Resume**
3. Invoicing continues from the next scheduled date

**End a Profile**:
1. Open the profile
2. Click **End**
3. The profile is permanently stopped

### MRR Calculation

The dashboard shows your Monthly Recurring Revenue:
- Weekly profiles: Amount × 4.33
- Monthly profiles: Amount × 1
- Annually profiles: Amount ÷ 12

---

## Receiving Payments

### Online Payment (Stripe)

When a client pays through the payment link:

1. Client clicks "Pay Now" on the public invoice page
2. Enters credit/debit card details via Stripe Elements
3. Submits payment
4. If successful:
   - Invoice status updates to "Paid" instantly
   - You see the update on your dashboard immediately (optimistic UI)
   - Client sees confirmation
   - Payment record is created with fee breakdown

### Payment Details

Each payment records:
- **Gross Amount**: Total charged to client
- **Stripe Fee**: Processing fee (typically 2.9% + $0.30)
- **Net Amount**: What you actually receive
- **Receipt URL**: Link to Stripe payment receipt

### Manual Payment Recording

For payments received outside of Stripe (check, bank transfer, etc.):

1. Open the invoice
2. Click **Mark as Paid**
3. The status updates immediately
4. Note: This won't record payment fees

---

## Viewing Reports

### Dashboard Metrics

The dashboard shows real-time metrics:
- Total revenue
- Outstanding invoices
- Payment processing fees
- Net revenue after fees

### Invoice List

Filter invoices by:
- Status (Draft, Sent, Paid, etc.)
- Client
- Date range

### Time Entry Reports

View time entries filtered by:
- Client
- Date range
- Billed/Unbilled status

See totals for hours worked and estimated revenue.

---

## Tips and Best Practices

### Optimize Your Workflow

1. **Set up clients first**: Add all your clients before creating invoices
2. **Use the timer**: Start the timer when you begin work, stop when you finish
3. **Regular invoicing**: Convert time entries to invoices weekly or bi-weekly
4. **Automate retainers**: Use recurring profiles for consistent monthly clients

### Payment Best Practices

1. **Stripe setup**: Configure your Stripe keys in settings for online payments
2. **Send promptly**: Send invoices immediately when work is complete
3. **Follow up**: Check dashboard for overdue invoices
4. **Track fees**: Review net revenue to understand your true income

### Data Security

1. **Tenant isolation**: Your data is completely isolated from other users
2. **JWT tokens**: Sessions expire after 15 minutes of inactivity (auto-refresh)
3. **Rate limiting**: Public pages are protected against abuse
4. **HTTPS**: Always use HTTPS in production

---

## Keyboard Shortcuts

| Shortcut | Action |
|----------|--------|
| `Ctrl/Cmd + N` | New invoice (on Invoices page) |
| `Ctrl/Cmd + T` | Toggle timer |
| `Escape` | Close modal/dialog |

---

## Troubleshooting

### Timer Not Persisting

If the timer resets unexpectedly:
1. Check that localStorage is enabled in your browser
2. Clear browser cache and try again
3. Ensure you're not in private/incognito mode

### Invoice Not Sending

If emails aren't being received:
1. Check the client's email address is correct
2. Ask client to check spam/junk folder
3. Verify SMTP settings (production only)

### Payment Link Not Working

If the payment link returns an error:
1. Ensure Stripe keys are configured
2. Check that the invoice hasn't been cancelled
3. Verify the invoice status is "Sent"

### Optimistic UI Rollback

If an action appears to succeed but then reverts:
1. Check your internet connection
2. Look for error toast notification
3. Try the action again
4. If persistent, check the browser console for errors

---

## Getting Help

For technical support or feature requests:
- GitHub Issues: [Report a bug or request a feature](https://github.com/your-repo/issues)
- Documentation: Check the `docs/` folder for additional guides

---

*Last updated: January 11, 2026*

---

demo@freelancerfreedom.dev
Demo123!