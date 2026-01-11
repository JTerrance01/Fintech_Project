import {
  createContext,
  useContext,
  useState,
  useEffect,
  useCallback,
  type ReactNode,
} from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { timeEntriesService } from '../services/timeEntries';
import { timeEntryKeys } from '../hooks/useTimeEntries';
import type { TimeEntry, StartTimerRequest, StopTimerRequest } from '../types/timeEntry';

interface TimerContextType {
  activeTimer: TimeEntry | null;
  isRunning: boolean;
  elapsedSeconds: number;
  isLoading: boolean;
  startTimer: (request: StartTimerRequest) => Promise<void>;
  stopTimer: (description: string) => Promise<void>;
  refreshTimer: () => Promise<void>;
}

const TimerContext = createContext<TimerContextType | undefined>(undefined);

const TIMER_STORAGE_KEY = 'activeTimer';

export function TimerProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient();
  const [activeTimer, setActiveTimer] = useState<TimeEntry | null>(null);
  const [elapsedSeconds, setElapsedSeconds] = useState(0);
  const [isLoading, setIsLoading] = useState(true);

  // Calculate elapsed seconds from start time
  const calculateElapsed = useCallback((startTime: string): number => {
    const start = new Date(startTime).getTime();
    const now = Date.now();
    return Math.floor((now - start) / 1000);
  }, []);

  // Fetch active timer from server
  const fetchActiveTimer = useCallback(async () => {
    try {
      const timer = await timeEntriesService.getActiveTimer();
      setActiveTimer(timer);

      if (timer) {
        setElapsedSeconds(calculateElapsed(timer.startTime));
        localStorage.setItem(TIMER_STORAGE_KEY, JSON.stringify(timer));
      } else {
        setElapsedSeconds(0);
        localStorage.removeItem(TIMER_STORAGE_KEY);
      }
    } catch {
      // If fetch fails, try to restore from localStorage
      const stored = localStorage.getItem(TIMER_STORAGE_KEY);
      if (stored) {
        try {
          const timer = JSON.parse(stored) as TimeEntry;
          setActiveTimer(timer);
          setElapsedSeconds(calculateElapsed(timer.startTime));
        } catch {
          localStorage.removeItem(TIMER_STORAGE_KEY);
        }
      }
    }
  }, [calculateElapsed]);

  // Initialize timer state on mount
  useEffect(() => {
    const initTimer = async () => {
      setIsLoading(true);

      // First, try to restore from localStorage for instant display
      const stored = localStorage.getItem(TIMER_STORAGE_KEY);
      if (stored) {
        try {
          const timer = JSON.parse(stored) as TimeEntry;
          setActiveTimer(timer);
          setElapsedSeconds(calculateElapsed(timer.startTime));
        } catch {
          localStorage.removeItem(TIMER_STORAGE_KEY);
        }
      }

      // Then fetch from server to sync
      await fetchActiveTimer();
      setIsLoading(false);
    };

    initTimer();
  }, [calculateElapsed, fetchActiveTimer]);

  // Update elapsed time every second when timer is running
  useEffect(() => {
    if (!activeTimer) return;

    const interval = setInterval(() => {
      setElapsedSeconds(calculateElapsed(activeTimer.startTime));
    }, 1000);

    return () => clearInterval(interval);
  }, [activeTimer, calculateElapsed]);

  // Start a new timer
  const startTimer = useCallback(
    async (request: StartTimerRequest) => {
      try {
        const timer = await timeEntriesService.startTimer(request);
        setActiveTimer(timer);
        setElapsedSeconds(0);
        localStorage.setItem(TIMER_STORAGE_KEY, JSON.stringify(timer));

        // Invalidate queries to refresh time entries list
        queryClient.invalidateQueries({ queryKey: timeEntryKeys.lists() });
      } catch (error) {
        throw error;
      }
    },
    [queryClient]
  );

  // Stop the current timer
  const stopTimer = useCallback(
    async (description: string) => {
      if (!activeTimer) return;

      try {
        const request: StopTimerRequest = { description };
        await timeEntriesService.stopTimer(activeTimer.id, request);
        setActiveTimer(null);
        setElapsedSeconds(0);
        localStorage.removeItem(TIMER_STORAGE_KEY);

        // Invalidate queries to refresh time entries list
        queryClient.invalidateQueries({ queryKey: timeEntryKeys.lists() });
      } catch (error) {
        throw error;
      }
    },
    [activeTimer, queryClient]
  );

  // Refresh timer state from server
  const refreshTimer = useCallback(async () => {
    await fetchActiveTimer();
  }, [fetchActiveTimer]);

  return (
    <TimerContext.Provider
      value={{
        activeTimer,
        isRunning: !!activeTimer,
        elapsedSeconds,
        isLoading,
        startTimer,
        stopTimer,
        refreshTimer,
      }}
    >
      {children}
    </TimerContext.Provider>
  );
}

export function useTimer() {
  const context = useContext(TimerContext);
  if (context === undefined) {
    throw new Error('useTimer must be used within a TimerProvider');
  }
  return context;
}

// Helper function to format seconds as HH:MM:SS
export function formatDuration(totalSeconds: number): string {
  const hours = Math.floor(totalSeconds / 3600);
  const minutes = Math.floor((totalSeconds % 3600) / 60);
  const seconds = totalSeconds % 60;

  const pad = (n: number) => n.toString().padStart(2, '0');

  if (hours > 0) {
    return `${pad(hours)}:${pad(minutes)}:${pad(seconds)}`;
  }
  return `${pad(minutes)}:${pad(seconds)}`;
}
