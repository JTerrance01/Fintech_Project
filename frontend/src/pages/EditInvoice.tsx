import { useNavigate, useParams } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { InvoiceForm } from '../components/InvoiceForm';
import { useClients } from '../hooks/useClients';
import { useInvoice, useUpdateInvoice } from '../hooks/useInvoices';
import type { UpdateInvoiceRequest } from '../types/invoice';

export function EditInvoice() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { data: invoice, isLoading: invoiceLoading, error: invoiceError } = useInvoice(id!);
  const { data: clientsData, isLoading: clientsLoading } = useClients();
  const updateInvoice = useUpdateInvoice();

  const handleSubmit = async (data: UpdateInvoiceRequest) => {
    try {
      await updateInvoice.mutateAsync({ id: id!, data });
      navigate('/invoices');
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Failed to update invoice');
    }
  };

  if (invoiceLoading || clientsLoading) {
    return (
      <Layout>
        <div className="text-center py-12 text-gray-500">Loading...</div>
      </Layout>
    );
  }

  if (invoiceError || !invoice) {
    return (
      <Layout>
        <div className="text-center py-12">
          <p className="text-red-600">Invoice not found</p>
          <button
            onClick={() => navigate('/invoices')}
            className="mt-4 text-indigo-600 hover:text-indigo-900"
          >
            Back to Invoices
          </button>
        </div>
      </Layout>
    );
  }

  if (invoice.status !== 'Draft') {
    return (
      <Layout>
        <div className="text-center py-12">
          <p className="text-red-600">Only draft invoices can be edited</p>
          <button
            onClick={() => navigate('/invoices')}
            className="mt-4 text-indigo-600 hover:text-indigo-900"
          >
            Back to Invoices
          </button>
        </div>
      </Layout>
    );
  }

  return (
    <Layout>
      <div className="max-w-4xl mx-auto">
        <h1 className="text-2xl font-semibold text-gray-900 mb-6">
          Edit Invoice {invoice.invoiceNumber}
        </h1>
        <div className="bg-white shadow rounded-lg p-6">
          <InvoiceForm
            invoice={invoice}
            clients={clientsData?.clients ?? []}
            onSubmit={handleSubmit}
            onCancel={() => navigate('/invoices')}
            isSubmitting={updateInvoice.isPending}
          />
        </div>
      </div>
    </Layout>
  );
}
