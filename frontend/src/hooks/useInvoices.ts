import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { invoicesService } from '../services/invoices';
import type {
  CreateInvoiceRequest,
  UpdateInvoiceRequest,
  InvoiceListResponse,
  InvoiceStatus,
} from '../types/invoice';

export const invoiceKeys = {
  all: ['invoices'] as const,
  lists: () => [...invoiceKeys.all, 'list'] as const,
  list: () => [...invoiceKeys.lists()] as const,
  details: () => [...invoiceKeys.all, 'detail'] as const,
  detail: (id: string) => [...invoiceKeys.details(), id] as const,
};

export function useInvoices() {
  return useQuery({
    queryKey: invoiceKeys.list(),
    queryFn: () => invoicesService.getInvoices(),
  });
}

export function useInvoice(id: string) {
  return useQuery({
    queryKey: invoiceKeys.detail(id),
    queryFn: () => invoicesService.getInvoice(id),
    enabled: !!id,
  });
}

export function useCreateInvoice() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (data: CreateInvoiceRequest) => invoicesService.createInvoice(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: invoiceKeys.lists() });
    },
  });
}

export function useUpdateInvoice() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, data }: { id: string; data: UpdateInvoiceRequest }) =>
      invoicesService.updateInvoice(id, data),
    onSuccess: (_, { id }) => {
      queryClient.invalidateQueries({ queryKey: invoiceKeys.lists() });
      queryClient.invalidateQueries({ queryKey: invoiceKeys.detail(id) });
    },
  });
}

export function useDeleteInvoice() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => invoicesService.deleteInvoice(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: invoiceKeys.lists() });
    },
  });
}

export function useUpdateInvoiceStatus() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, status }: { id: string; status: InvoiceStatus }) =>
      invoicesService.updateInvoiceStatus(id, { status }),
    // Optimistic update
    onMutate: async ({ id, status }) => {
      // Cancel any outgoing refetches
      await queryClient.cancelQueries({ queryKey: invoiceKeys.list() });

      // Snapshot the previous value
      const previousInvoices = queryClient.getQueryData<InvoiceListResponse>(invoiceKeys.list());

      // Optimistically update the cache
      if (previousInvoices) {
        queryClient.setQueryData<InvoiceListResponse>(invoiceKeys.list(), {
          ...previousInvoices,
          invoices: previousInvoices.invoices.map((invoice) =>
            invoice.id === id ? { ...invoice, status } : invoice
          ),
        });
      }

      // Return context with the previous value
      return { previousInvoices };
    },
    // If the mutation fails, roll back to the previous value
    onError: (_err, _variables, context) => {
      if (context?.previousInvoices) {
        queryClient.setQueryData(invoiceKeys.list(), context.previousInvoices);
      }
    },
    // Always refetch after error or success to ensure we have fresh data
    onSettled: () => {
      queryClient.invalidateQueries({ queryKey: invoiceKeys.lists() });
    },
  });
}
