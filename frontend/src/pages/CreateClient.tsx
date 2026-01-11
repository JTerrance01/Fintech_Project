import { useNavigate } from 'react-router-dom';
import { Layout } from '../components/Layout';
import { ClientForm } from '../components/ClientForm';
import { useCreateClient } from '../hooks/useClients';
import type { CreateClientRequest } from '../types/client';

export function CreateClient() {
  const navigate = useNavigate();
  const createClient = useCreateClient();

  const handleSubmit = async (data: CreateClientRequest) => {
    try {
      await createClient.mutateAsync(data);
      navigate('/clients');
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Failed to create client');
    }
  };

  return (
    <Layout>
      <div className="max-w-2xl mx-auto">
        <h1 className="text-2xl font-semibold text-gray-900 mb-6">Add New Client</h1>
        <div className="bg-white shadow rounded-lg p-6">
          <ClientForm
            onSubmit={handleSubmit}
            onCancel={() => navigate('/clients')}
            isSubmitting={createClient.isPending}
          />
        </div>
      </div>
    </Layout>
  );
}
