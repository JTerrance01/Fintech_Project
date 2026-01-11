export interface PublicLineItem {
  description: string;
  quantity: number;
  rate: number;
  total: number;
}

export interface PublicClient {
  name: string;
  email: string;
  company?: string;
}

export interface PublicInvoice {
  id: string;
  publicGuid: string;
  invoiceNumber: string;
  status: string;
  issueDate: string;
  dueDate?: string;
  notes?: string;
  taxRate: number;
  subtotal: number;
  taxAmount: number;
  total: number;
  client: PublicClient;
  freelancerName: string;
  lineItems: PublicLineItem[];
}
