import { useNavigate, useParams } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { ClientForm } from '../components/ClientForm';
import { useClient, useUpdateClient } from '../hooks/useClients';
import type { UpdateClientRequest } from '../types/client';

export function EditClient() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { data: client, isLoading, error } = useClient(id!);
  const updateClient = useUpdateClient();

  const handleSubmit = async (data: UpdateClientRequest) => {
    try {
      await updateClient.mutateAsync({ id: id!, data });
      navigate('/clients');
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Failed to update client');
    }
  };

  if (isLoading) {
    return (
      <Layout>
        <div className="text-center py-12 text-gray-500">Loading client...</div>
      </Layout>
    );
  }

  if (error || !client) {
    return (
      <Layout>
        <div className="text-center py-12">
          <p className="text-red-600">Client not found</p>
          <button
            onClick={() => navigate('/clients')}
            className="mt-4 text-indigo-600 hover:text-indigo-900"
          >
            Back to Clients
          </button>
        </div>
      </Layout>
    );
  }

  return (
    <Layout>
      <div className="max-w-2xl mx-auto">
        <h1 className="text-2xl font-semibold text-gray-900 mb-6">Edit Client</h1>
        <div className="bg-white shadow rounded-lg p-6">
          <ClientForm
            client={client}
            onSubmit={handleSubmit}
            onCancel={() => navigate('/clients')}
            isSubmitting={updateClient.isPending}
          />
        </div>
      </div>
    </Layout>
  );
}
