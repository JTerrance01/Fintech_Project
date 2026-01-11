import { api } from './api';
import type {
  TimeEntry,
  TimeEntryListResponse,
  CreateTimeEntryRequest,
  UpdateTimeEntryRequest,
  StartTimerRequest,
  StopTimerRequest,
  ConvertToInvoiceRequest,
  StartTimerResponse,
} from '../types/timeEntry';
import type { Invoice } from '../types/invoice';

export const timeEntriesService = {
  async getTimeEntries(params?: {
    isBilled?: boolean;
    clientId?: string;
  }): Promise<TimeEntryListResponse> {
    const response = await api.get<TimeEntryListResponse>('/timeentries', {
      params,
    });
    return response.data;
  },

  async getTimeEntry(id: string): Promise<TimeEntry> {
    const response = await api.get<TimeEntry>(`/timeentries/${id}`);
    return response.data;
  },

  async getActiveTimer(): Promise<TimeEntry | null> {
    const response = await api.get<TimeEntry>('/timeentries/active', {
      validateStatus: (status) => status === 200 || status === 204,
    });
    return response.status === 204 ? null : response.data;
  },

  async createTimeEntry(data: CreateTimeEntryRequest): Promise<TimeEntry> {
    const response = await api.post<TimeEntry>('/timeentries', data);
    return response.data;
  },

  async updateTimeEntry(
    id: string,
    data: UpdateTimeEntryRequest
  ): Promise<TimeEntry> {
    const response = await api.put<TimeEntry>(`/timeentries/${id}`, data);
    return response.data;
  },

  async deleteTimeEntry(id: string): Promise<void> {
    await api.delete(`/timeentries/${id}`);
  },

  async startTimer(data: StartTimerRequest): Promise<StartTimerResponse> {
    const response = await api.post<StartTimerResponse>('/timeentries/start', data);
    return response.data;
  },

  async stopTimer(id: string, data: StopTimerRequest): Promise<TimeEntry> {
    const response = await api.post<TimeEntry>(
      `/timeentries/${id}/stop`,
      data
    );
    return response.data;
  },

  async convertToInvoice(data: ConvertToInvoiceRequest): Promise<Invoice> {
    const response = await api.post<Invoice>(
      '/timeentries/convert-to-invoice',
      data
    );
    return response.data;
  },
};
