export interface Client {
  id: string;
  name: string;
  email: string;
  phone?: string;
  address?: string;
  company?: string;
  createdAt: string;
  invoiceCount: number;
  totalBilled: number;
}

export interface ClientListResponse {
  clients: Client[];
  totalCount: number;
}

export interface CreateClientRequest {
  name: string;
  email: string;
  phone?: string;
  address?: string;
  company?: string;
}

export interface UpdateClientRequest {
  name: string;
  email: string;
  phone?: string;
  address?: string;
  company?: string;
}
