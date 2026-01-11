export interface DashboardMetrics {
  totalPaid: number;
  outstanding: number;
  overdue: number;
  mrr: number;
  totalClients: number;
  totalInvoices: number;
  draftInvoices: number;
  sentInvoices: number;
  overdueInvoices: number;
  totalFees: number;
  netRevenue: number;
}

export interface RecentInvoice {
  id: string;
  invoiceNumber: string;
  clientName: string;
  status: string;
  total: number;
  issueDate: string;
  dueDate?: string;
}

export interface DashboardData {
  metrics: DashboardMetrics;
  recentInvoices: RecentInvoice[];
}
