import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { recurringProfilesService } from '../services/recurringProfiles';
import type {
  CreateRecurringProfileRequest,
  UpdateRecurringProfileRequest,
  RecurringProfileListResponse,
  RecurringProfileStatus,
} from '../types/recurringProfile';

export const recurringProfileKeys = {
  all: ['recurringProfiles'] as const,
  lists: () => [...recurringProfileKeys.all, 'list'] as const,
  list: () => [...recurringProfileKeys.lists()] as const,
  details: () => [...recurringProfileKeys.all, 'detail'] as const,
  detail: (id: string) => [...recurringProfileKeys.details(), id] as const,
};

export function useRecurringProfiles() {
  return useQuery({
    queryKey: recurringProfileKeys.list(),
    queryFn: () => recurringProfilesService.getRecurringProfiles(),
  });
}

export function useRecurringProfile(id: string) {
  return useQuery({
    queryKey: recurringProfileKeys.detail(id),
    queryFn: () => recurringProfilesService.getRecurringProfile(id),
    enabled: !!id,
  });
}

export function useCreateRecurringProfile() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (data: CreateRecurringProfileRequest) =>
      recurringProfilesService.createRecurringProfile(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: recurringProfileKeys.lists() });
      toast.success('Recurring profile created successfully');
    },
    onError: () => {
      toast.error('Failed to create recurring profile. Please try again.');
    },
  });
}

export function useUpdateRecurringProfile() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: UpdateRecurringProfileRequest }) =>
      recurringProfilesService.updateRecurringProfile(id, data),
    onSuccess: (_, { id }) => {
      queryClient.invalidateQueries({ queryKey: recurringProfileKeys.lists() });
      queryClient.invalidateQueries({ queryKey: recurringProfileKeys.detail(id) });
      toast.success('Recurring profile updated successfully');
    },
    onError: () => {
      toast.error('Failed to update recurring profile. Please try again.');
    },
  });
}

export function useDeleteRecurringProfile() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => recurringProfilesService.deleteRecurringProfile(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: recurringProfileKeys.lists() });
      toast.success('Recurring profile ended successfully');
    },
    onError: () => {
      toast.error('Failed to end recurring profile. Please try again.');
    },
  });
}

export function useUpdateRecurringProfileStatus() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, status }: { id: string; status: RecurringProfileStatus }) =>
      recurringProfilesService.updateRecurringProfileStatus(id, { status }),
    // Optimistic update
    onMutate: async ({ id, status }) => {
      // Cancel any outgoing refetches
      await queryClient.cancelQueries({ queryKey: recurringProfileKeys.list() });

      // Snapshot the previous value
      const previousProfiles = queryClient.getQueryData<RecurringProfileListResponse>(
        recurringProfileKeys.list()
      );

      // Optimistically update the cache
      if (previousProfiles) {
        queryClient.setQueryData<RecurringProfileListResponse>(recurringProfileKeys.list(), {
          ...previousProfiles,
          profiles: previousProfiles.profiles.map((profile) =>
            profile.id === id ? { ...profile, status } : profile
          ),
        });
      }

      // Return context with the previous value
      return { previousProfiles };
    },
    // If the mutation fails, roll back to the previous value and show toast
    onError: (_err, { status }, context) => {
      if (context?.previousProfiles) {
        queryClient.setQueryData(recurringProfileKeys.list(), context.previousProfiles);
      }
      toast.error(`Failed to update status to ${status}. Please try again.`);
    },
    // Always refetch after error or success to ensure we have fresh data
    onSettled: () => {
      queryClient.invalidateQueries({ queryKey: recurringProfileKeys.lists() });
    },
  });
}
