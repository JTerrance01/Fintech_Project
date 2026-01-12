export type RecurringInterval = 'Weekly' | 'Monthly' | 'Annually';
export type RecurringProfileStatus = 'Active' | 'Paused' | 'Ended';
export type LastRunStatus = 'None' | 'Success' | 'Failed';

export interface RecurringProfile {
  id: string;
  name: string;
  description: string;
  amount: number;
  interval: RecurringInterval;
  status: RecurringProfileStatus;
  startDate: string;
  nextRunDate: string;
  endDate?: string;
  clientId: string;
  clientName: string;
  // Optional fields - only present in full profile responses, not list responses
  lastRunStatus?: LastRunStatus;
  lastRunDate?: string;
  lastRunError?: string;
  monthlyAmount?: number;
  createdAt?: string;
}

export interface RecurringProfileListResponse {
  profiles: RecurringProfile[];
  totalCount: number;
  activeCount: number;
  totalMRR: number;
}

export interface CreateRecurringProfileRequest {
  name: string;
  description: string;
  amount: number;
  interval: RecurringInterval;
  startDate: string;
  endDate?: string;
  clientId: string;
}

export interface UpdateRecurringProfileRequest {
  name: string;
  description: string;
  amount: number;
  interval: RecurringInterval;
  endDate?: string;
  clientId: string;
  // Note: startDate is not included as it cannot be changed after creation
}

export interface UpdateRecurringProfileStatusRequest {
  status: RecurringProfileStatus;
}
