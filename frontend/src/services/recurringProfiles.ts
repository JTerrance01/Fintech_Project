import { api } from './api';
import type {
  RecurringProfile,
  RecurringProfileListResponse,
  CreateRecurringProfileRequest,
  UpdateRecurringProfileRequest,
  UpdateRecurringProfileStatusRequest,
} from '../types/recurringProfile';

export const recurringProfilesService = {
  async getRecurringProfiles(): Promise<RecurringProfileListResponse> {
    const response = await api.get<RecurringProfileListResponse>('/recurringprofiles');
    return response.data;
  },

  async getRecurringProfile(id: string): Promise<RecurringProfile> {
    const response = await api.get<RecurringProfile>(`/recurringprofiles/${id}`);
    return response.data;
  },

  async createRecurringProfile(data: CreateRecurringProfileRequest): Promise<RecurringProfile> {
    const response = await api.post<RecurringProfile>('/recurringprofiles', data);
    return response.data;
  },

  async updateRecurringProfile(id: string, data: UpdateRecurringProfileRequest): Promise<RecurringProfile> {
    const response = await api.put<RecurringProfile>(`/recurringprofiles/${id}`, data);
    return response.data;
  },

  async updateRecurringProfileStatus(id: string, data: UpdateRecurringProfileStatusRequest): Promise<RecurringProfile> {
    const response = await api.patch<RecurringProfile>(`/recurringprofiles/${id}/status`, data);
    return response.data;
  },

  async deleteRecurringProfile(id: string): Promise<void> {
    await api.delete(`/recurringprofiles/${id}`);
  },
};
