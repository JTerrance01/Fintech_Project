import { useState, useEffect } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { toast } from 'sonner';
import { Layout } from '../components/Layout';
import { useTimeEntry, useUpdateTimeEntry } from '../hooks/useTimeEntries';
import { useClients } from '../hooks/useClients';

export function EditTimeEntry() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { data: timeEntry, isLoading: isLoadingEntry } = useTimeEntry(id || '');
  const { data: clientsData, isLoading: isLoadingClients } = useClients();
  const updateTimeEntry = useUpdateTimeEntry();

  const [clientId, setClientId] = useState('');
  const [startDate, setStartDate] = useState('');
  const [startTime, setStartTime] = useState('');
  const [endDate, setEndDate] = useState('');
  const [endTime, setEndTime] = useState('');
  const [description, setDescription] = useState('');
  const [hourlyRate, setHourlyRate] = useState('');

  useEffect(() => {
    if (timeEntry) {
      const startDt = new Date(timeEntry.startTime);
      setClientId(timeEntry.clientId);
      setStartDate(startDt.toISOString().split('T')[0]);
      setStartTime(startDt.toTimeString().slice(0, 5));

      if (timeEntry.endTime) {
        const endDt = new Date(timeEntry.endTime);
        setEndDate(endDt.toISOString().split('T')[0]);
        setEndTime(endDt.toTimeString().slice(0, 5));
      }

      setDescription(timeEntry.description);
      setHourlyRate(timeEntry.hourlyRate.toString());
    }
  }, [timeEntry]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();

    if (!id || !clientId) {
      toast.error('Please select a client');
      return;
    }

    const startDateTime = new Date(`${startDate}T${startTime}`).toISOString();
    const endDateTime = endDate && endTime
      ? new Date(`${endDate}T${endTime}`).toISOString()
      : undefined;

    if (endDateTime && new Date(endDateTime) <= new Date(startDateTime)) {
      toast.error('End time must be after start time');
      return;
    }

    try {
      await updateTimeEntry.mutateAsync({
        id,
        data: {
          clientId,
          startTime: startDateTime,
          endTime: endDateTime,
          description,
          hourlyRate: parseFloat(hourlyRate) || 0,
        },
      });
      navigate('/time-entries');
    } catch {
      // Error is handled by the hook
    }
  };

  // Calculate duration preview
  const calculateDuration = () => {
    if (!startDate || !startTime || !endDate || !endTime) return '0.00';
    try {
      const start = new Date(`${startDate}T${startTime}`);
      const end = new Date(`${endDate}T${endTime}`);
      const hours = (end.getTime() - start.getTime()) / (1000 * 60 * 60);
      if (hours > 0) {
        return hours.toFixed(2);
      }
    } catch {
      // Ignore parsing errors
    }
    return '0.00';
  };

  const durationHours = parseFloat(calculateDuration());
  const rate = parseFloat(hourlyRate) || 0;
  const estimatedAmount = durationHours * rate;

  if (isLoadingEntry) {
    return (
      <Layout>
        <div className="text-center py-8 text-gray-500">
          Loading time entry...
        </div>
      </Layout>
    );
  }

  if (!timeEntry) {
    return (
      <Layout>
        <div className="text-center py-8 text-red-600">
          Time entry not found
        </div>
      </Layout>
    );
  }

  if (timeEntry.isBilled) {
    return (
      <Layout>
        <div className="text-center py-8">
          <p className="text-red-600 mb-4">
            This time entry has already been billed and cannot be edited.
          </p>
          <button
            onClick={() => navigate('/time-entries')}
            className="text-indigo-600 hover:text-indigo-900"
          >
            Back to Time Entries
          </button>
        </div>
      </Layout>
    );
  }

  return (
    <Layout>
      <div className="max-w-2xl mx-auto">
        <div className="mb-6">
          <h1 className="text-2xl font-semibold text-gray-900">
            Edit Time Entry
          </h1>
          <p className="mt-2 text-sm text-gray-700">
            Update the details of your time entry.
          </p>
        </div>

        <form onSubmit={handleSubmit} className="bg-white shadow rounded-lg p-6">
          <div className="space-y-6">
            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1">
                Client
              </label>
              {isLoadingClients ? (
                <div className="text-gray-500 text-sm">Loading clients...</div>
              ) : (
                <select
                  value={clientId}
                  onChange={(e) => setClientId(e.target.value)}
                  required
                  className="w-full border border-gray-300 rounded-md px-3 py-2 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                >
                  <option value="">Select a client...</option>
                  {clientsData?.clients.map((client) => (
                    <option key={client.id} value={client.id}>
                      {client.name}
                    </option>
                  ))}
                </select>
              )}
            </div>

            <div className="grid grid-cols-2 gap-4">
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-1">
                  Start Date
                </label>
                <input
                  type="date"
                  value={startDate}
                  onChange={(e) => setStartDate(e.target.value)}
                  required
                  className="w-full border border-gray-300 rounded-md px-3 py-2 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                />
              </div>
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-1">
                  Start Time
                </label>
                <input
                  type="time"
                  value={startTime}
                  onChange={(e) => setStartTime(e.target.value)}
                  required
                  className="w-full border border-gray-300 rounded-md px-3 py-2 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                />
              </div>
            </div>

            <div className="grid grid-cols-2 gap-4">
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-1">
                  End Date
                </label>
                <input
                  type="date"
                  value={endDate}
                  onChange={(e) => setEndDate(e.target.value)}
                  className="w-full border border-gray-300 rounded-md px-3 py-2 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                />
              </div>
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-1">
                  End Time
                </label>
                <input
                  type="time"
                  value={endTime}
                  onChange={(e) => setEndTime(e.target.value)}
                  className="w-full border border-gray-300 rounded-md px-3 py-2 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                />
              </div>
            </div>

            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1">
                Hourly Rate ($)
              </label>
              <input
                type="number"
                min="0"
                step="0.01"
                value={hourlyRate}
                onChange={(e) => setHourlyRate(e.target.value)}
                placeholder="0.00"
                className="w-full border border-gray-300 rounded-md px-3 py-2 focus:outline-none focus:ring-2 focus:ring-indigo-500"
              />
            </div>

            <div>
              <label className="block text-sm font-medium text-gray-700 mb-1">
                Description
              </label>
              <textarea
                value={description}
                onChange={(e) => setDescription(e.target.value)}
                rows={3}
                placeholder="What did you work on?"
                className="w-full border border-gray-300 rounded-md px-3 py-2 focus:outline-none focus:ring-2 focus:ring-indigo-500"
              />
            </div>

            {/* Summary */}
            {endDate && endTime && (
              <div className="bg-gray-50 rounded-lg p-4">
                <h3 className="text-sm font-medium text-gray-700 mb-2">Summary</h3>
                <div className="grid grid-cols-3 gap-4 text-center">
                  <div>
                    <div className="text-2xl font-semibold text-gray-900">
                      {calculateDuration()}h
                    </div>
                    <div className="text-xs text-gray-500">Duration</div>
                  </div>
                  <div>
                    <div className="text-2xl font-semibold text-gray-900">
                      ${rate.toFixed(2)}
                    </div>
                    <div className="text-xs text-gray-500">Rate/hr</div>
                  </div>
                  <div>
                    <div className="text-2xl font-semibold text-green-600">
                      ${estimatedAmount.toFixed(2)}
                    </div>
                    <div className="text-xs text-gray-500">Total</div>
                  </div>
                </div>
              </div>
            )}
          </div>

          <div className="mt-6 flex justify-end space-x-3">
            <button
              type="button"
              onClick={() => navigate('/time-entries')}
              className="px-4 py-2 text-sm font-medium text-gray-700 hover:text-gray-900"
            >
              Cancel
            </button>
            <button
              type="submit"
              disabled={updateTimeEntry.isPending}
              className="px-4 py-2 text-sm font-medium text-white bg-indigo-600 hover:bg-indigo-700 rounded-md disabled:opacity-50"
            >
              {updateTimeEntry.isPending ? 'Saving...' : 'Save Changes'}
            </button>
          </div>
        </form>
      </div>
    </Layout>
  );
}
