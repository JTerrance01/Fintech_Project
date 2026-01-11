import axios, { AxiosError } from 'axios';

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || 'https://localhost:5001/api';

export const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

// Extract a user-friendly error message from an API error
export function getErrorMessage(error: unknown, fallback: string): string {
  if (error instanceof AxiosError && error.response?.data) {
    const data = error.response.data;
    // Handle ProblemDetails format
    if (typeof data.detail === 'string') {
      return data.detail;
    }
    // Handle ValidationProblemDetails format
    if (data.errors && typeof data.errors === 'object') {
      const firstError = Object.values(data.errors).flat()[0];
      if (typeof firstError === 'string') {
        return firstError;
      }
    }
    // Handle simple message format
    if (typeof data.message === 'string') {
      return data.message;
    }
    // Handle simple title format
    if (typeof data.title === 'string') {
      return data.title;
    }
  }
  return fallback;
}

// Add auth token to requests
api.interceptors.request.use((config) => {
  const token = localStorage.getItem('token');
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

// Handle 401 responses
api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      localStorage.removeItem('token');
      localStorage.removeItem('refreshToken');
      localStorage.removeItem('user');
      window.location.href = '/login';
    }
    return Promise.reject(error);
  }
);
