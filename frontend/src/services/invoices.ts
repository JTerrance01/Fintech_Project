import { api } from './api';
import type {
  Invoice,
  InvoiceListResponse,
  CreateInvoiceRequest,
  UpdateInvoiceRequest,
  UpdateInvoiceStatusRequest,
} from '../types/invoice';

export const invoicesService = {
  async getInvoices(): Promise<InvoiceListResponse> {
    const response = await api.get<InvoiceListResponse>('/invoices');
    return response.data;
  },

  async getInvoice(id: string): Promise<Invoice> {
    const response = await api.get<Invoice>(`/invoices/${id}`);
    return response.data;
  },

  async createInvoice(data: CreateInvoiceRequest): Promise<Invoice> {
    const response = await api.post<Invoice>('/invoices', data);
    return response.data;
  },

  async updateInvoice(id: string, data: UpdateInvoiceRequest): Promise<Invoice> {
    const response = await api.put<Invoice>(`/invoices/${id}`, data);
    return response.data;
  },

  async updateInvoiceStatus(id: string, data: UpdateInvoiceStatusRequest): Promise<Invoice> {
    const response = await api.patch<Invoice>(`/invoices/${id}/status`, data);
    return response.data;
  },

  async deleteInvoice(id: string): Promise<void> {
    await api.delete(`/invoices/${id}`);
  },

  async sendInvoice(id: string): Promise<Invoice> {
    const response = await api.post<Invoice>(`/invoices/${id}/send`);
    return response.data;
  },

  async downloadInvoicePdf(id: string): Promise<void> {
    const response = await api.get(`/invoices/${id}/pdf`, {
      responseType: 'blob',
    });

    // Create a blob URL and trigger download
    const blob = new Blob([response.data], { type: 'application/pdf' });
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;

    // Extract filename from content-disposition header or use default
    const contentDisposition = response.headers['content-disposition'];
    const filenameMatch = contentDisposition?.match(/filename="?(.+?)"?$/);
    link.download = filenameMatch ? filenameMatch[1] : `invoice-${id}.pdf`;

    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    window.URL.revokeObjectURL(url);
  },
};
