import { useFieldArray, useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { z } from 'zod';
import type { Invoice, CreateInvoiceRequest } from '../types/invoice';
import type { Client } from '../types/client';

const lineItemSchema = z.object({
  id: z.string().optional(),
  description: z.string().min(1, 'Description is required').max(500),
  quantity: z.number().min(0.01, 'Quantity must be greater than 0'),
  rate: z.number().min(0, 'Rate cannot be negative'),
});

const invoiceSchema = z.object({
  clientId: z.string().min(1, 'Client is required'),
  issueDate: z.string().min(1, 'Issue date is required'),
  dueDate: z.string().optional(),
  notes: z.string().optional(),
  taxRate: z.number().min(0, 'Tax rate cannot be negative').max(1, 'Tax rate cannot exceed 100%'),
  lineItems: z.array(lineItemSchema).min(1, 'At least one line item is required'),
});

type InvoiceFormData = z.infer<typeof invoiceSchema>;

interface InvoiceFormProps {
  invoice?: Invoice;
  clients: Client[];
  onSubmit: (data: CreateInvoiceRequest) => void;
  onCancel: () => void;
  isSubmitting?: boolean;
}

export function InvoiceForm({ invoice, clients, onSubmit, onCancel, isSubmitting }: InvoiceFormProps) {
  const {
    register,
    control,
    handleSubmit,
    watch,
    formState: { errors },
  } = useForm<InvoiceFormData>({
    resolver: zodResolver(invoiceSchema),
    defaultValues: {
      clientId: invoice?.clientId ?? '',
      issueDate: invoice?.issueDate?.split('T')[0] ?? new Date().toISOString().split('T')[0],
      dueDate: invoice?.dueDate?.split('T')[0] ?? '',
      notes: invoice?.notes ?? '',
      taxRate: invoice?.taxRate ?? 0,
      lineItems: invoice?.lineItems?.map(li => ({
        id: li.id,
        description: li.description,
        quantity: li.quantity,
        rate: li.rate,
      })) ?? [{ description: '', quantity: 1, rate: 0 }],
    },
  });

  const { fields, append, remove } = useFieldArray({
    control,
    name: 'lineItems',
  });

  const watchLineItems = watch('lineItems');
  const watchTaxRate = watch('taxRate');

  const subtotal = watchLineItems?.reduce((sum, item) => {
    return sum + (item.quantity || 0) * (item.rate || 0);
  }, 0) ?? 0;

  const taxAmount = subtotal * (watchTaxRate || 0);
  const total = subtotal + taxAmount;

  const formatCurrency = (amount: number) => {
    return new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency: 'USD',
    }).format(amount);
  };

  const handleFormSubmit = (data: InvoiceFormData) => {
    onSubmit({
      clientId: data.clientId,
      issueDate: data.issueDate,
      dueDate: data.dueDate || undefined,
      notes: data.notes || undefined,
      taxRate: data.taxRate,
      lineItems: data.lineItems.map(li => ({
        id: li.id,
        description: li.description,
        quantity: li.quantity,
        rate: li.rate,
      })),
    });
  };

  return (
    <form onSubmit={handleSubmit(handleFormSubmit)} className="space-y-6">
      {/* Client and Dates */}
      <div className="grid grid-cols-1 md:grid-cols-3 gap-4">
        <div>
          <label htmlFor="clientId" className="block text-sm font-medium text-gray-700">
            Client *
          </label>
          <select
            id="clientId"
            {...register('clientId')}
            className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-indigo-500 focus:ring-indigo-500 sm:text-sm"
          >
            <option value="">Select a client</option>
            {clients.map((client) => (
              <option key={client.id} value={client.id}>
                {client.name}
              </option>
            ))}
          </select>
          {errors.clientId && (
            <p className="mt-1 text-sm text-red-600">{errors.clientId.message}</p>
          )}
        </div>

        <div>
          <label htmlFor="issueDate" className="block text-sm font-medium text-gray-700">
            Issue Date *
          </label>
          <input
            type="date"
            id="issueDate"
            {...register('issueDate')}
            className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-indigo-500 focus:ring-indigo-500 sm:text-sm"
          />
          {errors.issueDate && (
            <p className="mt-1 text-sm text-red-600">{errors.issueDate.message}</p>
          )}
        </div>

        <div>
          <label htmlFor="dueDate" className="block text-sm font-medium text-gray-700">
            Due Date
          </label>
          <input
            type="date"
            id="dueDate"
            {...register('dueDate')}
            className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-indigo-500 focus:ring-indigo-500 sm:text-sm"
          />
          {errors.dueDate && (
            <p className="mt-1 text-sm text-red-600">{errors.dueDate.message}</p>
          )}
        </div>
      </div>

      {/* Line Items */}
      <div>
        <div className="flex justify-between items-center mb-2">
          <label className="block text-sm font-medium text-gray-700">Line Items *</label>
          <button
            type="button"
            onClick={() => append({ description: '', quantity: 1, rate: 0 })}
            className="text-sm text-indigo-600 hover:text-indigo-900"
          >
            + Add Line Item
          </button>
        </div>

        <div className="space-y-3">
          {fields.map((field, index) => (
            <div key={field.id} className="flex gap-3 items-start bg-gray-50 p-3 rounded-lg">
              <div className="flex-1">
                <input
                  type="text"
                  placeholder="Description"
                  {...register(`lineItems.${index}.description`)}
                  className="block w-full rounded-md border-gray-300 shadow-sm focus:border-indigo-500 focus:ring-indigo-500 sm:text-sm"
                />
                {errors.lineItems?.[index]?.description && (
                  <p className="mt-1 text-sm text-red-600">
                    {errors.lineItems[index]?.description?.message}
                  </p>
                )}
              </div>
              <div className="w-24">
                <input
                  type="number"
                  step="0.01"
                  placeholder="Qty"
                  {...register(`lineItems.${index}.quantity`, { valueAsNumber: true })}
                  className="block w-full rounded-md border-gray-300 shadow-sm focus:border-indigo-500 focus:ring-indigo-500 sm:text-sm"
                />
                {errors.lineItems?.[index]?.quantity && (
                  <p className="mt-1 text-sm text-red-600">
                    {errors.lineItems[index]?.quantity?.message}
                  </p>
                )}
              </div>
              <div className="w-28">
                <input
                  type="number"
                  step="0.01"
                  placeholder="Rate"
                  {...register(`lineItems.${index}.rate`, { valueAsNumber: true })}
                  className="block w-full rounded-md border-gray-300 shadow-sm focus:border-indigo-500 focus:ring-indigo-500 sm:text-sm"
                />
                {errors.lineItems?.[index]?.rate && (
                  <p className="mt-1 text-sm text-red-600">
                    {errors.lineItems[index]?.rate?.message}
                  </p>
                )}
              </div>
              <div className="w-28 pt-2 text-right text-sm font-medium text-gray-900">
                {formatCurrency((watchLineItems?.[index]?.quantity || 0) * (watchLineItems?.[index]?.rate || 0))}
              </div>
              {fields.length > 1 && (
                <button
                  type="button"
                  onClick={() => remove(index)}
                  className="p-2 text-red-600 hover:text-red-900"
                  title="Remove line item"
                >
                  <svg className="w-5 h-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                    <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                  </svg>
                </button>
              )}
            </div>
          ))}
        </div>
        {errors.lineItems?.message && (
          <p className="mt-1 text-sm text-red-600">{errors.lineItems.message}</p>
        )}
      </div>

      {/* Tax and Totals */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        <div>
          <label htmlFor="notes" className="block text-sm font-medium text-gray-700">
            Notes
          </label>
          <textarea
            id="notes"
            rows={3}
            {...register('notes')}
            className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-indigo-500 focus:ring-indigo-500 sm:text-sm"
            placeholder="Payment terms, special instructions, etc."
          />
        </div>

        <div className="space-y-2">
          <div>
            <label htmlFor="taxRate" className="block text-sm font-medium text-gray-700">
              Tax Rate (%)
            </label>
            <input
              type="number"
              step="0.01"
              min="0"
              max="100"
              id="taxRate"
              {...register('taxRate', {
                valueAsNumber: true,
                setValueAs: (v) => (v === '' ? 0 : parseFloat(v) / 100),
              })}
              className="mt-1 block w-32 rounded-md border-gray-300 shadow-sm focus:border-indigo-500 focus:ring-indigo-500 sm:text-sm"
              defaultValue={(invoice?.taxRate ?? 0) * 100}
            />
            {errors.taxRate && (
              <p className="mt-1 text-sm text-red-600">{errors.taxRate.message}</p>
            )}
          </div>

          <div className="bg-gray-50 p-4 rounded-lg space-y-2">
            <div className="flex justify-between text-sm">
              <span className="text-gray-600">Subtotal</span>
              <span className="font-medium">{formatCurrency(subtotal)}</span>
            </div>
            <div className="flex justify-between text-sm">
              <span className="text-gray-600">Tax ({((watchTaxRate || 0) * 100).toFixed(2)}%)</span>
              <span className="font-medium">{formatCurrency(taxAmount)}</span>
            </div>
            <div className="flex justify-between text-lg font-semibold border-t pt-2">
              <span>Total</span>
              <span>{formatCurrency(total)}</span>
            </div>
          </div>
        </div>
      </div>

      {/* Actions */}
      <div className="flex justify-end space-x-3 pt-4 border-t">
        <button
          type="button"
          onClick={onCancel}
          className="px-4 py-2 text-sm font-medium text-gray-700 bg-white border border-gray-300 rounded-md shadow-sm hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-indigo-500"
        >
          Cancel
        </button>
        <button
          type="submit"
          disabled={isSubmitting}
          className="px-4 py-2 text-sm font-medium text-white bg-indigo-600 border border-transparent rounded-md shadow-sm hover:bg-indigo-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-indigo-500 disabled:opacity-50 disabled:cursor-not-allowed"
        >
          {isSubmitting ? 'Saving...' : invoice ? 'Update Invoice' : 'Create Invoice'}
        </button>
      </div>
    </form>
  );
}
