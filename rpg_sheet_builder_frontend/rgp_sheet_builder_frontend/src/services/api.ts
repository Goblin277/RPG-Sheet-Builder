import axios from 'axios';
import { useAuthStore } from '../stores/authStore';

const api = axios.create({
  baseURL: 'http://localhost:5248/api',
  headers:{
    'Content-Type':'application/json'
  }
});

api.interceptors.request.use(config => {
  const auth = useAuthStore();
  if (auth.token) {
    if (!config.headers) {
      config.headers = {};
    }
    config.headers.Authorization = `Bearer ${auth.token}`;
  }
  return config;
});

api.interceptors.response.use(
  response => response,
  error => {
    if (error?.response?.status === 401) {
      const auth = useAuthStore();
      const hadToken = Boolean(auth.token);
      auth.logout();
      if (hadToken && typeof window !== 'undefined') {
        window.location.href = '/';
      }
    }
    return Promise.reject(error);
  }
);

export default api;
