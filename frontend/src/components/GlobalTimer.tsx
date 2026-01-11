import { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTimer, formatDuration } from '../contexts/TimerContext';
import { useClients } from '../hooks/useClients';
import { getErrorMessage } from '../services/api';
import { toast } from 'sonner';

export function GlobalTimer() {
  const navigate = useNavigate();
  const {
    activeTimer,
    isRunning,
    elapsedSeconds,
    startTimer,
    stopTimer,
    isLoading,
    isStale,
    autoStoppedTimer,
    clearAutoStoppedTimer,
  } = useTimer();
  const { data: clientsData } = useClients();
  const [showStartModal, setShowStartModal] = useState(false);
  const [showStopModal, setShowStopModal] = useState(false);
  const [showAutoStopModal, setShowAutoStopModal] = useState(false);
  const [selectedClientId, setSelectedClientId] = useState('');
  const [hourlyRate, setHourlyRate] = useState('');
  const [description, setDescription] = useState('');
  const [isSubmitting, setIsSubmitting] = useState(false);

  // Show auto-stop modal when there's an auto-stopped timer that needs description
  useEffect(() => {
    if (autoStoppedTimer?.needsDescription) {
      setShowAutoStopModal(true);
    }
  }, [autoStoppedTimer]);

  const handleStartTimer = async () => {
    if (!selectedClientId) {
      toast.error('Please select a client');
      return;
    }

    setIsSubmitting(true);
    try {
      const response = await startTimer({
        clientId: selectedClientId,
        hourlyRate: parseFloat(hourlyRate) || 0,
      });
      setShowStartModal(false);
      setSelectedClientId('');
      setHourlyRate('');

      // Notify about auto-stopped timer if one was stopped
      if (response.autoStoppedTimer) {
        if (response.autoStoppedTimer.needsDescription) {
          toast.info('Previous timer was auto-stopped. Please add a description.');
        } else {
          toast.success('Previous timer was auto-stopped');
        }
      }
      toast.success('Timer started');
    } catch (error) {
      toast.error(getErrorMessage(error, 'Failed to start timer'));
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleStopTimer = async () => {
    if (!description.trim()) {
      toast.error('Please enter a description');
      return;
    }

    setIsSubmitting(true);
    try {
      await stopTimer(description);
      setShowStopModal(false);
      setDescription('');
      toast.success('Time entry saved');
    } catch (error) {
      toast.error(getErrorMessage(error, 'Failed to stop timer'));
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleAutoStopDismiss = () => {
    setShowAutoStopModal(false);
    clearAutoStoppedTimer();
  };

  const handleAutoStopAddDescription = () => {
    setShowAutoStopModal(false);
    clearAutoStoppedTimer();
    if (autoStoppedTimer) {
      // Navigate to edit page for the auto-stopped timer
      navigate(`/time-entries/${autoStoppedTimer.id}/edit`);
    }
  };

  if (isLoading) {
    return (
      <div className="flex items-center space-x-2 bg-gray-100 px-3 py-1.5 rounded-lg">
        <div className="w-4 h-4 border-2 border-gray-400 border-t-transparent rounded-full animate-spin" />
        <span className="text-sm text-gray-500">Loading...</span>
      </div>
    );
  }

  return (
    <>
      {isRunning ? (
        <div className="flex items-center space-x-3">
          <div className={`flex items-center space-x-2 px-3 py-1.5 rounded-lg ${
            isStale ? 'bg-yellow-100' : 'bg-green-100'
          }`}>
            <div className={`w-2 h-2 rounded-full animate-pulse ${
              isStale ? 'bg-yellow-500' : 'bg-green-500'
            }`} />
            <span className={`text-sm font-medium ${
              isStale ? 'text-yellow-800' : 'text-green-800'
            }`}>
              {activeTimer?.clientName}
              {isStale && ' (offline)'}
            </span>
            <span className={`text-sm font-mono ${
              isStale ? 'text-yellow-700' : 'text-green-700'
            }`}>
              {formatDuration(elapsedSeconds)}
            </span>
          </div>
          <button
            onClick={() => setShowStopModal(true)}
            className="bg-red-500 hover:bg-red-600 text-white text-sm font-medium px-3 py-1.5 rounded-lg transition-colors"
          >
            Stop
          </button>
        </div>
      ) : (
        <button
          onClick={() => setShowStartModal(true)}
          className="flex items-center space-x-2 bg-indigo-500 hover:bg-indigo-600 text-white text-sm font-medium px-3 py-1.5 rounded-lg transition-colors"
        >
          <svg
            className="w-4 h-4"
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
          <span>Start Timer</span>
        </button>
      )}

      {/* Start Timer Modal */}
      {showStartModal && (
        <div className="fixed inset-0 z-50 overflow-y-auto">
          <div className="flex items-center justify-center min-h-screen px-4">
            <div
              className="fixed inset-0 bg-gray-500 bg-opacity-75"
              onClick={() => setShowStartModal(false)}
            />
            <div className="relative bg-white rounded-lg shadow-xl max-w-md w-full p-6">
              <h3 className="text-lg font-semibold text-gray-900 mb-4">
                Start Timer
              </h3>
              <div className="space-y-4">
                <div>
                  <label className="block text-sm font-medium text-gray-700 mb-1">
                    Client
                  </label>
                  <select
                    value={selectedClientId}
                    onChange={(e) => setSelectedClientId(e.target.value)}
                    className="w-full border border-gray-300 rounded-md px-3 py-2 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                  >
                    <option value="">Select a client...</option>
                    {clientsData?.clients.map((client) => (
                      <option key={client.id} value={client.id}>
                        {client.name}
                      </option>
                    ))}
                  </select>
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
              </div>
              <div className="mt-6 flex justify-end space-x-3">
                <button
                  onClick={() => setShowStartModal(false)}
                  className="px-4 py-2 text-sm font-medium text-gray-700 hover:text-gray-900"
                >
                  Cancel
                </button>
                <button
                  onClick={handleStartTimer}
                  disabled={isSubmitting || !selectedClientId}
                  className="px-4 py-2 text-sm font-medium text-white bg-indigo-500 hover:bg-indigo-600 rounded-md disabled:opacity-50 disabled:cursor-not-allowed"
                >
                  {isSubmitting ? 'Starting...' : 'Start Timer'}
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Stop Timer Modal */}
      {showStopModal && (
        <div className="fixed inset-0 z-50 overflow-y-auto">
          <div className="flex items-center justify-center min-h-screen px-4">
            <div
              className="fixed inset-0 bg-gray-500 bg-opacity-75"
              onClick={() => setShowStopModal(false)}
            />
            <div className="relative bg-white rounded-lg shadow-xl max-w-md w-full p-6">
              <h3 className="text-lg font-semibold text-gray-900 mb-4">
                Stop Timer
              </h3>
              <div className="mb-4 p-3 bg-gray-50 rounded-lg">
                <div className="flex justify-between text-sm">
                  <span className="text-gray-600">Client:</span>
                  <span className="font-medium">{activeTimer?.clientName}</span>
                </div>
                <div className="flex justify-between text-sm mt-1">
                  <span className="text-gray-600">Duration:</span>
                  <span className="font-mono font-medium">
                    {formatDuration(elapsedSeconds)}
                  </span>
                </div>
                {activeTimer?.hourlyRate ? (
                  <div className="flex justify-between text-sm mt-1">
                    <span className="text-gray-600">Estimated Amount:</span>
                    <span className="font-medium">
                      ${((elapsedSeconds / 3600) * activeTimer.hourlyRate).toFixed(2)}
                    </span>
                  </div>
                ) : null}
              </div>
              <div>
                <label className="block text-sm font-medium text-gray-700 mb-1">
                  Description (required)
                </label>
                <textarea
                  value={description}
                  onChange={(e) => setDescription(e.target.value)}
                  placeholder="What did you work on?"
                  rows={3}
                  className="w-full border border-gray-300 rounded-md px-3 py-2 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                />
              </div>
              <div className="mt-6 flex justify-end space-x-3">
                <button
                  onClick={() => setShowStopModal(false)}
                  className="px-4 py-2 text-sm font-medium text-gray-700 hover:text-gray-900"
                >
                  Cancel
                </button>
                <button
                  onClick={handleStopTimer}
                  disabled={isSubmitting || !description.trim()}
                  className="px-4 py-2 text-sm font-medium text-white bg-red-500 hover:bg-red-600 rounded-md disabled:opacity-50 disabled:cursor-not-allowed"
                >
                  {isSubmitting ? 'Saving...' : 'Stop & Save'}
                </button>
              </div>
            </div>
          </div>
        </div>
      )}

      {/* Auto-Stopped Timer Modal */}
      {showAutoStopModal && autoStoppedTimer && (
        <div className="fixed inset-0 z-50 overflow-y-auto">
          <div className="flex items-center justify-center min-h-screen px-4">
            <div
              className="fixed inset-0 bg-gray-500 bg-opacity-75"
              onClick={handleAutoStopDismiss}
            />
            <div className="relative bg-white rounded-lg shadow-xl max-w-md w-full p-6">
              <h3 className="text-lg font-semibold text-gray-900 mb-2">
                Timer Auto-Stopped
              </h3>
              <p className="text-sm text-gray-600 mb-4">
                Your previous timer was automatically stopped when you started a new one.
                It needs a description before it can be billed.
              </p>
              <div className="mb-4 p-3 bg-yellow-50 border border-yellow-200 rounded-lg">
                <div className="flex justify-between text-sm">
                  <span className="text-gray-600">Client:</span>
                  <span className="font-medium">{autoStoppedTimer.clientName}</span>
                </div>
                <div className="flex justify-between text-sm mt-1">
                  <span className="text-gray-600">Duration:</span>
                  <span className="font-mono font-medium">
                    {autoStoppedTimer.durationHours?.toFixed(2) ?? '0.00'}h
                  </span>
                </div>
              </div>
              <div className="flex justify-end space-x-3">
                <button
                  onClick={handleAutoStopDismiss}
                  className="px-4 py-2 text-sm font-medium text-gray-700 hover:text-gray-900"
                >
                  Dismiss
                </button>
                <button
                  onClick={handleAutoStopAddDescription}
                  className="px-4 py-2 text-sm font-medium text-white bg-indigo-500 hover:bg-indigo-600 rounded-md"
                >
                  Add Description
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </>
  );
}
