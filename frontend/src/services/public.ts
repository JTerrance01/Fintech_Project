import type { PublicInvoice } from '../types/publicInvoice';

const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:5000/api';

export const publicService = {
  async getInvoice(publicGuid: string): Promise<PublicInvoice> {
    const response = await fetch(`${API_BASE}/public/invoices/${publicGuid}`);
    if (!response.ok) {
      if (response.status === 404) {
        throw new Error('Invoice not found');
      }
      throw new Error('Failed to fetch invoice');
    }
    return response.json();
  },

  getInvoicePdfUrl(publicGuid: string): string {
    return `${API_BASE}/public/invoices/${publicGuid}/pdf`;
  },
};
