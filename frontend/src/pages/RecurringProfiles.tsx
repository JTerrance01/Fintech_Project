import { useState } from 'react';
import { Layout } from '../components/Layout';
import {
  useRecurringProfiles,
  useCreateRecurringProfile,
  useUpdateRecurringProfile,
  useDeleteRecurringProfile,
  useUpdateRecurringProfileStatus,
} from '../hooks/useRecurringProfiles';
import { useClients } from '../hooks/useClients';
import type {
  RecurringProfile,
  RecurringInterval,
  RecurringProfileStatus,
  CreateRecurringProfileRequest,
} from '../types/recurringProfile';

export function RecurringProfiles() {
  const { data, isLoading, error } = useRecurringProfiles();
  const { data: clientsData } = useClients();
  const createProfile = useCreateRecurringProfile();
  const updateProfile = useUpdateRecurringProfile();
  const deleteProfile = useDeleteRecurringProfile();
  const updateStatus = useUpdateRecurringProfileStatus();

  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingProfile, setEditingProfile] = useState<RecurringProfile | null>(null);
  const [formData, setFormData] = useState<CreateRecurringProfileRequest>({
    name: '',
    description: '',
    amount: 0,
    interval: 'Monthly',
    startDate: new Date().toISOString().split('T')[0],
    clientId: '',
  });

  const formatCurrency = (amount: number) => {
    return new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency: 'USD',
    }).format(amount);
  };

  const formatDate = (dateString: string) => {
    return new Date(dateString).toLocaleDateString('en-US', {
      year: 'numeric',
      month: 'short',
      day: 'numeric',
    });
  };

  const getStatusBadgeClass = (status: RecurringProfileStatus) => {
    switch (status) {
      case 'Active':
        return 'bg-green-100 text-green-800';
      case 'Paused':
        return 'bg-yellow-100 text-yellow-800';
      case 'Ended':
        return 'bg-gray-100 text-gray-800';
      default:
        return 'bg-gray-100 text-gray-800';
    }
  };

  const getLastRunStatusBadgeClass = (status: string) => {
    switch (status) {
      case 'Success':
        return 'bg-green-100 text-green-800';
      case 'Failed':
        return 'bg-red-100 text-red-800';
      default:
        return 'bg-gray-100 text-gray-500';
    }
  };

  const handleOpenModal = (profile?: RecurringProfile) => {
    if (profile) {
      setEditingProfile(profile);
      setFormData({
        name: profile.name,
        description: profile.description,
        amount: profile.amount,
        interval: profile.interval,
        startDate: profile.startDate.split('T')[0],
        endDate: profile.endDate?.split('T')[0],
        clientId: profile.clientId,
      });
    } else {
      setEditingProfile(null);
      setFormData({
        name: '',
        description: '',
        amount: 0,
        interval: 'Monthly',
        startDate: new Date().toISOString().split('T')[0],
        clientId: clientsData?.clients[0]?.id || '',
      });
    }
    setIsModalOpen(true);
  };

  const handleCloseModal = () => {
    setIsModalOpen(false);
    setEditingProfile(null);
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      if (editingProfile) {
        await updateProfile.mutateAsync({
          id: editingProfile.id,
          data: {
            name: formData.name,
            description: formData.description,
            amount: formData.amount,
            interval: formData.interval,
            endDate: formData.endDate,
            clientId: formData.clientId,
          },
        });
      } else {
        await createProfile.mutateAsync(formData);
      }
      handleCloseModal();
    } catch {
      // Error handled by hook
    }
  };

  const handleStatusChange = async (profile: RecurringProfile, newStatus: RecurringProfileStatus) => {
    await updateStatus.mutateAsync({ id: profile.id, status: newStatus });
  };

  const handleDelete = async (profile: RecurringProfile) => {
    if (!confirm(`Are you sure you want to end "${profile.name}"? This will stop generating invoices.`)) {
      return;
    }
    await deleteProfile.mutateAsync(profile.id);
  };

  return (
    <Layout>
      <div className="sm:flex sm:items-center sm:justify-between">
        <div>
          <h1 className="text-2xl font-semibold text-gray-900">Recurring Profiles</h1>
          <p className="mt-2 text-sm text-gray-700">
            Set up automatic invoice generation for subscription clients.
          </p>
        </div>
        <div className="mt-4 sm:mt-0">
          <button
            onClick={() => handleOpenModal()}
            className="inline-flex items-center px-4 py-2 border border-transparent rounded-md shadow-sm text-sm font-medium text-white bg-indigo-600 hover:bg-indigo-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-indigo-500"
          >
            New Recurring Profile
          </button>
        </div>
      </div>

      <div className="mt-8 bg-white shadow rounded-lg overflow-hidden">
        {isLoading ? (
          <div className="p-8 text-center text-gray-500">Loading recurring profiles...</div>
        ) : error ? (
          <div className="p-8 text-center text-red-600">
            Error loading profiles: {error instanceof Error ? error.message : 'Unknown error'}
          </div>
        ) : !data?.profiles.length ? (
          <div className="p-8 text-center">
            <p className="text-gray-500">
              No recurring profiles yet. Create one to automate your invoicing!
            </p>
            <button
              onClick={() => handleOpenModal()}
              className="mt-4 inline-flex items-center px-4 py-2 border border-transparent rounded-md shadow-sm text-sm font-medium text-white bg-indigo-600 hover:bg-indigo-700"
            >
              Create Recurring Profile
            </button>
          </div>
        ) : (
          <table className="min-w-full divide-y divide-gray-200">
            <thead className="bg-gray-50">
              <tr>
                <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Profile
                </th>
                <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Client
                </th>
                <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Amount
                </th>
                <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Status
                </th>
                <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Next Run
                </th>
                <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Last Run
                </th>
                <th className="relative px-6 py-3">
                  <span className="sr-only">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody className="bg-white divide-y divide-gray-200">
              {data.profiles.map((profile) => (
                <tr key={profile.id} className="hover:bg-gray-50">
                  <td className="px-6 py-4 whitespace-nowrap">
                    <div className="text-sm font-medium text-gray-900">{profile.name}</div>
                    <div className="text-sm text-gray-500">{profile.interval}</div>
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap text-sm text-gray-900">
                    {profile.clientName}
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap">
                    <div className="text-sm font-medium text-gray-900">
                      {formatCurrency(profile.amount)}
                    </div>
                    <div className="text-xs text-gray-500">
                      {profile.interval === 'Weekly' && `${formatCurrency(profile.amount * 4.33)}/mo`}
                      {profile.interval === 'Monthly' && `${formatCurrency(profile.amount)}/mo`}
                      {profile.interval === 'Annually' && `${formatCurrency(profile.amount / 12)}/mo`}
                    </div>
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap">
                    <span
                      className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium ${getStatusBadgeClass(profile.status)}`}
                    >
                      {profile.status}
                    </span>
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap text-sm text-gray-900">
                    {profile.status === 'Active' ? formatDate(profile.nextRunDate) : '-'}
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap">
                    {profile.lastRunDate ? (
                      <div>
                        <div className="text-sm text-gray-900">{formatDate(profile.lastRunDate)}</div>
                        {profile.lastRunStatus && (
                          <span
                            className={`inline-flex items-center px-2 py-0.5 rounded text-xs font-medium ${getLastRunStatusBadgeClass(profile.lastRunStatus)}`}
                          >
                            {profile.lastRunStatus}
                          </span>
                        )}
                        {profile.lastRunError && (
                          <div className="text-xs text-red-500 mt-1" title={profile.lastRunError}>
                            Error
                          </div>
                        )}
                      </div>
                    ) : (
                      <span className="text-sm text-gray-500">Never</span>
                    )}
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap text-right text-sm font-medium">
                    {profile.status === 'Active' && (
                      <button
                        onClick={() => handleStatusChange(profile, 'Paused')}
                        className="text-yellow-600 hover:text-yellow-900 mr-3"
                      >
                        Pause
                      </button>
                    )}
                    {profile.status === 'Paused' && (
                      <button
                        onClick={() => handleStatusChange(profile, 'Active')}
                        className="text-green-600 hover:text-green-900 mr-3"
                      >
                        Resume
                      </button>
                    )}
                    {profile.status !== 'Ended' && (
                      <>
                        <button
                          onClick={() => handleOpenModal(profile)}
                          className="text-indigo-600 hover:text-indigo-900 mr-3"
                        >
                          Edit
                        </button>
                        <button
                          onClick={() => handleDelete(profile)}
                          className="text-red-600 hover:text-red-900"
                        >
                          End
                        </button>
                      </>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>

      {/* Modal for Create/Edit */}
      {isModalOpen && (
        <div className="fixed inset-0 z-50 overflow-y-auto">
          <div className="flex items-center justify-center min-h-screen px-4 pt-4 pb-20 text-center sm:block sm:p-0">
            <div className="fixed inset-0 transition-opacity bg-gray-500 bg-opacity-75" onClick={handleCloseModal} />

            <div className="inline-block overflow-hidden text-left align-bottom transition-all transform bg-white rounded-lg shadow-xl sm:my-8 sm:align-middle sm:max-w-lg sm:w-full">
              <form onSubmit={handleSubmit}>
                <div className="px-4 pt-5 pb-4 bg-white sm:p-6 sm:pb-4">
                  <h3 className="text-lg font-medium leading-6 text-gray-900">
                    {editingProfile ? 'Edit Recurring Profile' : 'New Recurring Profile'}
                  </h3>

                  <div className="mt-4 space-y-4">
                    <div>
                      <label className="block text-sm font-medium text-gray-700">Name</label>
                      <input
                        type="text"
                        required
                        value={formData.name}
                        onChange={(e) => setFormData({ ...formData, name: e.target.value })}
                        className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-indigo-500 focus:ring-indigo-500 sm:text-sm"
                        placeholder="Monthly Retainer"
                      />
                    </div>

                    <div>
                      <label className="block text-sm font-medium text-gray-700">Description</label>
                      <textarea
                        required
                        value={formData.description}
                        onChange={(e) => setFormData({ ...formData, description: e.target.value })}
                        rows={2}
                        className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-indigo-500 focus:ring-indigo-500 sm:text-sm"
                        placeholder="Web development services"
                      />
                    </div>

                    <div>
                      <label className="block text-sm font-medium text-gray-700">Client</label>
                      <select
                        required
                        value={formData.clientId}
                        onChange={(e) => setFormData({ ...formData, clientId: e.target.value })}
                        className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-indigo-500 focus:ring-indigo-500 sm:text-sm"
                      >
                        <option value="">Select a client</option>
                        {clientsData?.clients.map((client) => (
                          <option key={client.id} value={client.id}>
                            {client.name}
                          </option>
                        ))}
                      </select>
                    </div>

                    <div className="grid grid-cols-2 gap-4">
                      <div>
                        <label className="block text-sm font-medium text-gray-700">Amount</label>
                        <div className="mt-1 relative rounded-md shadow-sm">
                          <div className="absolute inset-y-0 left-0 pl-3 flex items-center pointer-events-none">
                            <span className="text-gray-500 sm:text-sm">$</span>
                          </div>
                          <input
                            type="number"
                            required
                            min="0.01"
                            step="0.01"
                            value={formData.amount || ''}
                            onChange={(e) =>
                              setFormData({ ...formData, amount: parseFloat(e.target.value) || 0 })
                            }
                            className="pl-7 block w-full rounded-md border-gray-300 shadow-sm focus:border-indigo-500 focus:ring-indigo-500 sm:text-sm"
                          />
                        </div>
                      </div>

                      <div>
                        <label className="block text-sm font-medium text-gray-700">Interval</label>
                        <select
                          required
                          value={formData.interval}
                          onChange={(e) =>
                            setFormData({ ...formData, interval: e.target.value as RecurringInterval })
                          }
                          className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-indigo-500 focus:ring-indigo-500 sm:text-sm"
                        >
                          <option value="Weekly">Weekly</option>
                          <option value="Monthly">Monthly</option>
                          <option value="Annually">Annually</option>
                        </select>
                      </div>
                    </div>

                    <div className="grid grid-cols-2 gap-4">
                      <div>
                        <label className="block text-sm font-medium text-gray-700">Start Date</label>
                        <input
                          type="date"
                          required
                          disabled={!!editingProfile}
                          value={formData.startDate}
                          onChange={(e) => setFormData({ ...formData, startDate: e.target.value })}
                          className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-indigo-500 focus:ring-indigo-500 sm:text-sm disabled:bg-gray-100"
                        />
                      </div>

                      <div>
                        <label className="block text-sm font-medium text-gray-700">
                          End Date (optional)
                        </label>
                        <input
                          type="date"
                          value={formData.endDate || ''}
                          onChange={(e) =>
                            setFormData({ ...formData, endDate: e.target.value || undefined })
                          }
                          className="mt-1 block w-full rounded-md border-gray-300 shadow-sm focus:border-indigo-500 focus:ring-indigo-500 sm:text-sm"
                        />
                      </div>
                    </div>
                  </div>
                </div>

                <div className="px-4 py-3 bg-gray-50 sm:px-6 sm:flex sm:flex-row-reverse">
                  <button
                    type="submit"
                    disabled={createProfile.isPending || updateProfile.isPending}
                    className="w-full inline-flex justify-center rounded-md border border-transparent shadow-sm px-4 py-2 bg-indigo-600 text-base font-medium text-white hover:bg-indigo-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-indigo-500 sm:ml-3 sm:w-auto sm:text-sm disabled:opacity-50"
                  >
                    {createProfile.isPending || updateProfile.isPending
                      ? 'Saving...'
                      : editingProfile
                        ? 'Update Profile'
                        : 'Create Profile'}
                  </button>
                  <button
                    type="button"
                    onClick={handleCloseModal}
                    className="mt-3 w-full inline-flex justify-center rounded-md border border-gray-300 shadow-sm px-4 py-2 bg-white text-base font-medium text-gray-700 hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-indigo-500 sm:mt-0 sm:w-auto sm:text-sm"
                  >
                    Cancel
                  </button>
                </div>
              </form>
            </div>
          </div>
        </div>
      )}
    </Layout>
  );
}
