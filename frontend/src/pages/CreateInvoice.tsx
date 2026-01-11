import { useNavigate } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { InvoiceForm } from '../components/InvoiceForm';
import { useClients } from '../hooks/useClients';
import { useCreateInvoice } from '../hooks/useInvoices';
import type { CreateInvoiceRequest } from '../types/invoice';

export function CreateInvoice() {
  const navigate = useNavigate();
  const { data: clientsData, isLoading: clientsLoading } = useClients();
  const createInvoice = useCreateInvoice();

  const handleSubmit = async (data: CreateInvoiceRequest) => {
    try {
      await createInvoice.mutateAsync(data);
      navigate('/invoices');
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Failed to create invoice');
    }
  };

  if (clientsLoading) {
    return (
      <Layout>
        <div className="text-center py-12 text-gray-500">Loading...</div>
      </Layout>
    );
  }

  if (!clientsData?.clients.length) {
    return (
      <Layout>
        <div className="max-w-2xl mx-auto text-center py-12">
          <h1 className="text-2xl font-semibold text-gray-900 mb-4">Create Invoice</h1>
          <p className="text-gray-500 mb-6">
            You need to add a client before you can create an invoice.
          </p>
          <button
            onClick={() => navigate('/clients/new')}
            className="inline-flex items-center px-4 py-2 border border-transparent rounded-md shadow-sm text-sm font-medium text-white bg-indigo-600 hover:bg-indigo-700"
          >
            Add Client
          </button>
        </div>
      </Layout>
    );
  }

  return (
    <Layout>
      <div className="max-w-4xl mx-auto">
        <h1 className="text-2xl font-semibold text-gray-900 mb-6">Create Invoice</h1>
        <div className="bg-white shadow rounded-lg p-6">
          <InvoiceForm
            clients={clientsData.clients}
            onSubmit={handleSubmit}
            onCancel={() => navigate('/invoices')}
            isSubmitting={createInvoice.isPending}
          />
        </div>
      </div>
    </Layout>
  );
}
