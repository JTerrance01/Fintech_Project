export type InvoiceStatus = 'Draft' | 'Sent' | 'Paid' | 'Failed' | 'Cancelled';

export interface InvoiceLineItem {
  id: string;
  description: string;
  quantity: number;
  rate: number;
  total: number;
}

export interface Invoice {
  id: string;
  publicGuid: string;
  invoiceNumber: string;
  status: InvoiceStatus;
  issueDate: string;
  dueDate?: string;
  paidDate?: string;
  notes?: string;
  taxRate: number;
  subtotal: number;
  taxAmount: number;
  total: number;
  clientId: string;
  clientName: string;
  createdAt: string;
  lineItems: InvoiceLineItem[];
}

export interface InvoiceSummary {
  id: string;
  invoiceNumber: string;
  status: InvoiceStatus;
  issueDate: string;
  dueDate?: string;
  total: number;
  clientId: string;
  clientName: string;
}

export interface InvoiceListResponse {
  invoices: InvoiceSummary[];
  totalCount: number;
}

export interface CreateLineItemRequest {
  description: string;
  quantity: number;
  rate: number;
}

export interface CreateInvoiceRequest {
  clientId: string;
  issueDate: string;
  dueDate?: string;
  notes?: string;
  taxRate: number;
  lineItems: CreateLineItemRequest[];
}

export interface UpdateLineItemRequest {
  id?: string;
  description: string;
  quantity: number;
  rate: number;
}

export interface UpdateInvoiceRequest {
  clientId: string;
  issueDate: string;
  dueDate?: string;
  notes?: string;
  taxRate: number;
  lineItems: UpdateLineItemRequest[];
}

export interface UpdateInvoiceStatusRequest {
  status: InvoiceStatus;
}
