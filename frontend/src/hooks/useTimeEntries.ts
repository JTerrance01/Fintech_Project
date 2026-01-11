import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { timeEntriesService } from '../services/timeEntries';
import { getErrorMessage } from '../services/api';
import { invoiceKeys } from './useInvoices';
import type {
  CreateTimeEntryRequest,
  UpdateTimeEntryRequest,
  StartTimerRequest,
  StopTimerRequest,
  ConvertToInvoiceRequest,
  TimeEntryListResponse,
} from '../types/timeEntry';

export const timeEntryKeys = {
  all: ['timeEntries'] as const,
  lists: () => [...timeEntryKeys.all, 'list'] as const,
  list: (filters?: { isBilled?: boolean; clientId?: string }) =>
    [...timeEntryKeys.lists(), filters] as const,
  details: () => [...timeEntryKeys.all, 'detail'] as const,
  detail: (id: string) => [...timeEntryKeys.details(), id] as const,
  active: () => [...timeEntryKeys.all, 'active'] as const,
};

export function useTimeEntries(filters?: {
  isBilled?: boolean;
  clientId?: string;
}) {
  return useQuery({
    queryKey: timeEntryKeys.list(filters),
    queryFn: () => timeEntriesService.getTimeEntries(filters),
  });
}

export function useTimeEntry(id: string) {
  return useQuery({
    queryKey: timeEntryKeys.detail(id),
    queryFn: () => timeEntriesService.getTimeEntry(id),
    enabled: !!id,
  });
}

export function useActiveTimer() {
  return useQuery({
    queryKey: timeEntryKeys.active(),
    queryFn: () => timeEntriesService.getActiveTimer(),
    refetchInterval: 1000, // Refetch every second to keep timer in sync
  });
}

export function useCreateTimeEntry() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (data: CreateTimeEntryRequest) =>
      timeEntriesService.createTimeEntry(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: timeEntryKeys.lists() });
      toast.success('Time entry created successfully');
    },
    onError: (error) => {
      toast.error(getErrorMessage(error, 'Failed to create time entry. Please try again.'));
    },
  });
}

export function useUpdateTimeEntry() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: UpdateTimeEntryRequest }) =>
      timeEntriesService.updateTimeEntry(id, data),
    onSuccess: (_, { id }) => {
      queryClient.invalidateQueries({ queryKey: timeEntryKeys.lists() });
      queryClient.invalidateQueries({ queryKey: timeEntryKeys.detail(id) });
      toast.success('Time entry updated successfully');
    },
    onError: (error) => {
      toast.error(getErrorMessage(error, 'Failed to update time entry. Please try again.'));
    },
  });
}

export function useDeleteTimeEntry() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => timeEntriesService.deleteTimeEntry(id),
    // Optimistic delete
    onMutate: async (id) => {
      await queryClient.cancelQueries({ queryKey: timeEntryKeys.lists() });

      const previousData = queryClient.getQueryData<TimeEntryListResponse>(
        timeEntryKeys.list()
      );

      if (previousData) {
        queryClient.setQueryData<TimeEntryListResponse>(timeEntryKeys.list(), {
          ...previousData,
          timeEntries: previousData.timeEntries.filter((t) => t.id !== id),
          totalCount: previousData.totalCount - 1,
        });
      }

      return { previousData };
    },
    onError: (error, _id, context) => {
      if (context?.previousData) {
        queryClient.setQueryData(timeEntryKeys.list(), context.previousData);
      }
      toast.error(getErrorMessage(error, 'Failed to delete time entry. Please try again.'));
    },
    onSettled: () => {
      queryClient.invalidateQueries({ queryKey: timeEntryKeys.lists() });
    },
    onSuccess: () => {
      toast.success('Time entry deleted successfully');
    },
  });
}

export function useStartTimer() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (data: StartTimerRequest) => timeEntriesService.startTimer(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: timeEntryKeys.active() });
      queryClient.invalidateQueries({ queryKey: timeEntryKeys.lists() });
      toast.success('Timer started');
    },
    onError: (error) => {
      toast.error(getErrorMessage(error, 'Failed to start timer. Please try again.'));
    },
  });
}

export function useStopTimer() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: StopTimerRequest }) =>
      timeEntriesService.stopTimer(id, data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: timeEntryKeys.active() });
      queryClient.invalidateQueries({ queryKey: timeEntryKeys.lists() });
      toast.success('Timer stopped and time entry saved');
    },
    onError: (error) => {
      toast.error(getErrorMessage(error, 'Failed to stop timer. Please try again.'));
    },
  });
}

export function useConvertToInvoice() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (data: ConvertToInvoiceRequest) =>
      timeEntriesService.convertToInvoice(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: timeEntryKeys.lists() });
      queryClient.invalidateQueries({ queryKey: invoiceKeys.lists() });
      toast.success('Invoice created from time entries');
    },
    onError: (error) => {
      toast.error(getErrorMessage(error, 'Failed to create invoice. Please try again.'));
    },
  });
}
