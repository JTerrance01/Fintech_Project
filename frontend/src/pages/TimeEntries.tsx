import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { toast } from 'sonner';
import { Layout } from '../components/Layout';
import {
  useTimeEntries,
  useDeleteTimeEntry,
  useConvertToInvoice,
} from '../hooks/useTimeEntries';
import { useClients } from '../hooks/useClients';
import type { TimeEntrySummary, ConvertToInvoiceRequest } from '../types/timeEntry';

export function TimeEntries() {
  const navigate = useNavigate();
  const [filter, setFilter] = useState<'all' | 'unbilled' | 'billed'>('unbilled');
  const [clientFilter, setClientFilter] = useState<string>('');
  const [selectedIds, setSelectedIds] = useState<Set<string>>(new Set());
  const [showConvertModal, setShowConvertModal] = useState(false);
  const [issueDate, setIssueDate] = useState(
    new Date().toISOString().split('T')[0]
  );
  const [dueDate, setDueDate] = useState('');
  const [taxRate, setTaxRate] = useState('0');
  const [notes, setNotes] = useState('');

  const { data: clientsData } = useClients();
  const { data, isLoading, error } = useTimeEntries({
    isBilled: filter === 'all' ? undefined : filter === 'billed',
    clientId: clientFilter || undefined,
  });
  const deleteTimeEntry = useDeleteTimeEntry();
  const convertToInvoice = useConvertToInvoice();

  const handleDelete = async (entry: TimeEntrySummary) => {
    if (entry.isBilled) {
      toast.error('Cannot delete billed time entries');
      return;
    }

    if (!confirm('Are you sure you want to delete this time entry?')) {
      return;
    }

    await deleteTimeEntry.mutateAsync(entry.id);
  };

  const handleSelectAll = () => {
    if (!data?.timeEntries) return;

    const unbilledEntries = data.timeEntries.filter(
      (t) => !t.isBilled && t.endTime
    );

    if (selectedIds.size === unbilledEntries.length) {
      setSelectedIds(new Set());
    } else {
      setSelectedIds(new Set(unbilledEntries.map((t) => t.id)));
    }
  };

  const handleSelect = (id: string) => {
    const newSelected = new Set(selectedIds);
    if (newSelected.has(id)) {
      newSelected.delete(id);
    } else {
      newSelected.add(id);
    }
    setSelectedIds(newSelected);
  };

  const handleConvertToInvoice = async () => {
    if (selectedIds.size === 0) {
      toast.error('Please select time entries to convert');
      return;
    }

    const selectedEntries = data?.timeEntries.filter((t) =>
      selectedIds.has(t.id)
    );

    // Validate all entries have the same client
    const clientIds = new Set(selectedEntries?.map((t) => t.clientId));
    if (clientIds.size > 1) {
      toast.error('All selected time entries must belong to the same client');
      return;
    }

    const request: ConvertToInvoiceRequest = {
      timeEntryIds: Array.from(selectedIds),
      issueDate,
      dueDate: dueDate || undefined,
      taxRate: parseFloat(taxRate) || 0,
      notes: notes || undefined,
    };

    try {
      const invoice = await convertToInvoice.mutateAsync(request);
      setShowConvertModal(false);
      setSelectedIds(new Set());
      toast.success('Invoice created successfully');
      navigate(`/invoices/${invoice.id}/edit`);
    } catch {
      // Error toast is shown by the hook
    }
  };

  const formatDuration = (hours?: number) => {
    if (hours === undefined || hours === null) return '-';
    const h = Math.floor(hours);
    const m = Math.round((hours - h) * 60);
    if (h > 0) {
      return `${h}h ${m}m`;
    }
    return `${m}m`;
  };

  const formatCurrency = (amount?: number) => {
    if (amount === undefined || amount === null) return '-';
    return new Intl.NumberFormat('en-US', {
      style: 'currency',
      currency: 'USD',
    }).format(amount);
  };

  const formatDate = (dateString: string) => {
    return new Date(dateString).toLocaleDateString('en-US', {
      month: 'short',
      day: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
    });
  };

  const unbilledEntries = data?.timeEntries.filter(
    (t) => !t.isBilled && t.endTime
  );
  const allSelected =
    unbilledEntries &&
    unbilledEntries.length > 0 &&
    selectedIds.size === unbilledEntries.length;

  return (
    <Layout>
      <div className="sm:flex sm:items-center sm:justify-between">
        <div>
          <h1 className="text-2xl font-semibold text-gray-900">Time Tracking</h1>
          <p className="mt-2 text-sm text-gray-700">
            Track your billable hours and convert them to invoices.
          </p>
        </div>
        <div className="mt-4 sm:mt-0 flex space-x-3">
          {selectedIds.size > 0 && (
            <button
              onClick={() => setShowConvertModal(true)}
              className="inline-flex items-center px-4 py-2 border border-transparent rounded-md shadow-sm text-sm font-medium text-white bg-green-600 hover:bg-green-700"
            >
              Convert to Invoice ({selectedIds.size})
            </button>
          )}
          <Link
            to="/time-entries/new"
            className="inline-flex items-center px-4 py-2 border border-transparent rounded-md shadow-sm text-sm font-medium text-white bg-indigo-600 hover:bg-indigo-700"
          >
            Add Manual Entry
          </Link>
        </div>
      </div>

      {/* Summary Cards */}
      {data && (
        <div className="mt-6 grid grid-cols-1 gap-5 sm:grid-cols-3">
          <div className="bg-white overflow-hidden shadow rounded-lg">
            <div className="p-5">
              <div className="flex items-center">
                <div className="flex-shrink-0">
                  <svg
                    className="h-6 w-6 text-gray-400"
                    fill="none"
                    stroke="currentColor"
                    viewBox="0 0 24 24"
                  >
                    <path
                      strokeLinecap="round"
                      strokeLinejoin="round"
                      strokeWidth={2}
                      d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z"
                    />
                  </svg>
                </div>
                <div className="ml-5 w-0 flex-1">
                  <dl>
                    <dt className="text-sm font-medium text-gray-500 truncate">
                      Unbilled Hours
                    </dt>
                    <dd className="text-lg font-semibold text-gray-900">
                      {data.totalUnbilledHours.toFixed(1)}h
                    </dd>
                  </dl>
                </div>
              </div>
            </div>
          </div>

          <div className="bg-white overflow-hidden shadow rounded-lg">
            <div className="p-5">
              <div className="flex items-center">
                <div className="flex-shrink-0">
                  <svg
                    className="h-6 w-6 text-gray-400"
                    fill="none"
                    stroke="currentColor"
                    viewBox="0 0 24 24"
                  >
                    <path
                      strokeLinecap="round"
                      strokeLinejoin="round"
                      strokeWidth={2}
                      d="M12 8c-1.657 0-3 .895-3 2s1.343 2 3 2 3 .895 3 2-1.343 2-3 2m0-8c1.11 0 2.08.402 2.599 1M12 8V7m0 1v8m0 0v1m0-1c-1.11 0-2.08-.402-2.599-1M21 12a9 9 0 11-18 0 9 9 0 0118 0z"
                    />
                  </svg>
                </div>
                <div className="ml-5 w-0 flex-1">
                  <dl>
                    <dt className="text-sm font-medium text-gray-500 truncate">
                      Unbilled Amount
                    </dt>
                    <dd className="text-lg font-semibold text-gray-900">
                      {formatCurrency(data.totalUnbilledAmount)}
                    </dd>
                  </dl>
                </div>
              </div>
            </div>
          </div>

          <div className="bg-white overflow-hidden shadow rounded-lg">
            <div className="p-5">
              <div className="flex items-center">
                <div className="flex-shrink-0">
                  <svg
                    className="h-6 w-6 text-gray-400"
                    fill="none"
                    stroke="currentColor"
                    viewBox="0 0 24 24"
                  >
                    <path
                      strokeLinecap="round"
                      strokeLinejoin="round"
                      strokeWidth={2}
                      d="M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2"
                    />
                  </svg>
                </div>
                <div className="ml-5 w-0 flex-1">
                  <dl>
                    <dt className="text-sm font-medium text-gray-500 truncate">
                      Total Entries
                    </dt>
                    <dd className="text-lg font-semibold text-gray-900">
                      {data.totalCount}
                    </dd>
                  </dl>
                </div>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Filters */}
      <div className="mt-6 flex flex-wrap gap-4">
        <div className="flex rounded-md shadow-sm">
          <button
            onClick={() => setFilter('unbilled')}
            className={`px-4 py-2 text-sm font-medium rounded-l-md border ${
              filter === 'unbilled'
                ? 'bg-indigo-600 text-white border-indigo-600'
                : 'bg-white text-gray-700 border-gray-300 hover:bg-gray-50'
            }`}
          >
            Unbilled
          </button>
          <button
            onClick={() => setFilter('billed')}
            className={`px-4 py-2 text-sm font-medium border-t border-b ${
              filter === 'billed'
                ? 'bg-indigo-600 text-white border-indigo-600'
                : 'bg-white text-gray-700 border-gray-300 hover:bg-gray-50'
            }`}
          >
            Billed
          </button>
          <button
            onClick={() => setFilter('all')}
            className={`px-4 py-2 text-sm font-medium rounded-r-md border ${
              filter === 'all'
                ? 'bg-indigo-600 text-white border-indigo-600'
                : 'bg-white text-gray-700 border-gray-300 hover:bg-gray-50'
            }`}
          >
            All
          </button>
        </div>

        <select
          value={clientFilter}
          onChange={(e) => setClientFilter(e.target.value)}
          className="border border-gray-300 rounded-md px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-indigo-500"
        >
          <option value="">All Clients</option>
          {clientsData?.clients.map((client) => (
            <option key={client.id} value={client.id}>
              {client.name}
            </option>
          ))}
        </select>
      </div>

      {/* Table */}
      <div className="mt-6 bg-white shadow rounded-lg overflow-hidden">
        {isLoading ? (
          <div className="p-8 text-center text-gray-500">
            Loading time entries...
          </div>
        ) : error ? (
          <div className="p-8 text-center text-red-600">
            Error loading time entries:{' '}
            {error instanceof Error ? error.message : 'Unknown error'}
          </div>
        ) : !data?.timeEntries.length ? (
          <div className="p-8 text-center">
            <p className="text-gray-500">
              No time entries yet. Start a timer or add a manual entry!
            </p>
          </div>
        ) : (
          <table className="min-w-full divide-y divide-gray-200">
            <thead className="bg-gray-50">
              <tr>
                {filter === 'unbilled' && (
                  <th className="px-6 py-3 text-left">
                    <input
                      type="checkbox"
                      checked={allSelected}
                      onChange={handleSelectAll}
                      className="h-4 w-4 text-indigo-600 focus:ring-indigo-500 border-gray-300 rounded"
                    />
                  </th>
                )}
                <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Client
                </th>
                <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Description
                </th>
                <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Date
                </th>
                <th className="px-6 py-3 text-right text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Duration
                </th>
                <th className="px-6 py-3 text-right text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Rate
                </th>
                <th className="px-6 py-3 text-right text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Amount
                </th>
                <th className="px-6 py-3 text-left text-xs font-medium text-gray-500 uppercase tracking-wider">
                  Status
                </th>
                <th className="relative px-6 py-3">
                  <span className="sr-only">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody className="bg-white divide-y divide-gray-200">
              {data.timeEntries.map((entry) => (
                <tr key={entry.id} className="hover:bg-gray-50">
                  {filter === 'unbilled' && (
                    <td className="px-6 py-4 whitespace-nowrap">
                      {!entry.isBilled && entry.endTime && (
                        <input
                          type="checkbox"
                          checked={selectedIds.has(entry.id)}
                          onChange={() => handleSelect(entry.id)}
                          className="h-4 w-4 text-indigo-600 focus:ring-indigo-500 border-gray-300 rounded"
                        />
                      )}
                    </td>
                  )}
                  <td className="px-6 py-4 whitespace-nowrap">
                    <div className="text-sm font-medium text-gray-900">
                      {entry.clientName}
                    </div>
                  </td>
                  <td className="px-6 py-4">
                    <div className="text-sm text-gray-900 max-w-xs truncate">
                      {entry.description || (
                        <span className="text-gray-400 italic">
                          {entry.endTime ? 'No description' : 'Timer running...'}
                        </span>
                      )}
                    </div>
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap text-sm text-gray-500">
                    {formatDate(entry.startTime)}
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap text-sm text-gray-900 text-right">
                    {entry.endTime ? (
                      formatDuration(entry.durationHours)
                    ) : (
                      <span className="text-green-600 animate-pulse">
                        Running
                      </span>
                    )}
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap text-sm text-gray-500 text-right">
                    ${entry.hourlyRate}/hr
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap text-sm text-gray-900 text-right">
                    {formatCurrency(entry.totalAmount)}
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap">
                    <span
                      className={`inline-flex items-center px-2.5 py-0.5 rounded-full text-xs font-medium ${
                        !entry.endTime
                          ? 'bg-green-100 text-green-800'
                          : entry.isBilled
                          ? 'bg-blue-100 text-blue-800'
                          : 'bg-yellow-100 text-yellow-800'
                      }`}
                    >
                      {!entry.endTime
                        ? 'Running'
                        : entry.isBilled
                        ? 'Billed'
                        : 'Unbilled'}
                    </span>
                  </td>
                  <td className="px-6 py-4 whitespace-nowrap text-right text-sm font-medium space-x-2">
                    {!entry.isBilled && entry.endTime && (
                      <>
                        <Link
                          to={`/time-entries/${entry.id}/edit`}
                          className="text-indigo-600 hover:text-indigo-900"
                        >
                          Edit
                        </Link>
                        <button
                          onClick={() => handleDelete(entry)}
                          className="text-red-600 hover:text-red-900"
                        >
                          Delete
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

      {/* Convert to Invoice Modal */}
      {showConvertModal && (
        <div className="fixed inset-0 z-50 overflow-y-auto">
          <div className="flex items-center justify-center min-h-screen px-4">
            <div
              className="fixed inset-0 bg-gray-500 bg-opacity-75"
              onClick={() => setShowConvertModal(false)}
            />
            <div className="relative bg-white rounded-lg shadow-xl max-w-md w-full p-6">
              <h3 className="text-lg font-semibold text-gray-900 mb-4">
                Create Invoice from Time Entries
              </h3>
              <div className="mb-4 p-3 bg-gray-50 rounded-lg">
                <div className="text-sm text-gray-600">
                  {selectedIds.size} time entries selected
                </div>
                <div className="text-lg font-semibold text-gray-900">
                  {formatCurrency(
                    data?.timeEntries
                      .filter((t) => selectedIds.has(t.id))
                      .reduce((sum, t) => sum + (t.totalAmount || 0), 0)
                  )}
                </div>
              </div>
              <div className="space-y-4">
                <div>
                  <label className="block text-sm font-medium text-gray-700 mb-1">
                    Issue Date
                  </label>
                  <input
                    type="date"
                    value={issueDate}
                    onChange={(e) => setIssueDate(e.target.value)}
                    className="w-full border border-gray-300 rounded-md px-3 py-2"
                  />
                </div>
                <div>
                  <label className="block text-sm font-medium text-gray-700 mb-1">
                    Due Date
                  </label>
                  <input
                    type="date"
                    value={dueDate}
                    onChange={(e) => setDueDate(e.target.value)}
                    className="w-full border border-gray-300 rounded-md px-3 py-2"
                  />
                </div>
                <div>
                  <label className="block text-sm font-medium text-gray-700 mb-1">
                    Tax Rate (%)
                  </label>
                  <input
                    type="number"
                    min="0"
                    max="100"
                    step="0.1"
                    value={taxRate}
                    onChange={(e) => setTaxRate(e.target.value)}
                    className="w-full border border-gray-300 rounded-md px-3 py-2"
                  />
                </div>
                <div>
                  <label className="block text-sm font-medium text-gray-700 mb-1">
                    Notes (optional)
                  </label>
                  <textarea
                    value={notes}
                    onChange={(e) => setNotes(e.target.value)}
                    rows={2}
                    className="w-full border border-gray-300 rounded-md px-3 py-2"
                  />
                </div>
              </div>
              <div className="mt-6 flex justify-end space-x-3">
                <button
                  onClick={() => setShowConvertModal(false)}
                  className="px-4 py-2 text-sm font-medium text-gray-700 hover:text-gray-900"
                >
                  Cancel
                </button>
                <button
                  onClick={handleConvertToInvoice}
                  disabled={convertToInvoice.isPending}
                  className="px-4 py-2 text-sm font-medium text-white bg-green-600 hover:bg-green-700 rounded-md disabled:opacity-50"
                >
                  {convertToInvoice.isPending
                    ? 'Creating...'
                    : 'Create Invoice'}
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </Layout>
  );
}
