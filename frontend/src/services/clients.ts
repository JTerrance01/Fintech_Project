import { api } from './api';
import type {
  Client,
  ClientListResponse,
  CreateClientRequest,
  UpdateClientRequest,
} from '../types/client';

export const clientsService = {
  async getClients(): Promise<ClientListResponse> {
    const response = await api.get<ClientListResponse>('/clients');
    return response.data;
  },

  async getClient(id: string): Promise<Client> {
    const response = await api.get<Client>(`/clients/${id}`);
    return response.data;
  },

  async createClient(data: CreateClientRequest): Promise<Client> {
    const response = await api.post<Client>('/clients', data);
    return response.data;
  },

  async updateClient(id: string, data: UpdateClientRequest): Promise<Client> {
    const response = await api.put<Client>(`/clients/${id}`, data);
    return response.data;
  },

  async deleteClient(id: string): Promise<void> {
    await api.delete(`/clients/${id}`);
  },
};
