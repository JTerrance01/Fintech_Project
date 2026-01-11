export interface TimeEntry {
  id: string;
  startTime: string;
  endTime?: string;
  description: string;
  isBilled: boolean;
  hourlyRate: number;
  clientId: string;
  clientName: string;
  durationHours?: number;
  totalAmount?: number;
  createdAt: string;
  needsDescription?: boolean;
}

export interface TimeEntrySummary {
  id: string;
  startTime: string;
  endTime?: string;
  description: string;
  isBilled: boolean;
  hourlyRate: number;
  clientId: string;
  clientName: string;
  durationHours?: number;
  totalAmount?: number;
  needsDescription?: boolean;
}

export interface StartTimerResponse {
  newTimer: TimeEntry;
  autoStoppedTimer?: TimeEntry;
}

export interface CreateTimeEntryRequest {
  clientId: string;
  startTime: string;
  endTime?: string;
  description: string;
  hourlyRate: number;
}

export interface UpdateTimeEntryRequest {
  clientId: string;
  startTime: string;
  endTime?: string;
  description: string;
  hourlyRate: number;
}

export interface StartTimerRequest {
  clientId: string;
  hourlyRate: number;
}

export interface StopTimerRequest {
  description: string;
}

export interface TimeEntryListResponse {
  timeEntries: TimeEntrySummary[];
  totalCount: number;
  totalUnbilledHours: number;
  totalUnbilledAmount: number;
}

export interface ConvertToInvoiceRequest {
  timeEntryIds: string[];
  issueDate: string;
  dueDate?: string;
  notes?: string;
  taxRate: number;
}

// Timer state for context
export interface TimerState {
  isRunning: boolean;
  activeTimeEntry?: TimeEntry;
  elapsedSeconds: number;
}
