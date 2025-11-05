import axios from 'axios';

const API_BASE_URL = 'http://localhost:5000/api';

const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

// Add token to requests
api.interceptors.request.use(
  (config) => {
    const token = localStorage.getItem('token');
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => {
    return Promise.reject(error);
  }
);

// Handle unauthorized responses
api.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      localStorage.removeItem('token');
      localStorage.removeItem('user');
      window.location.href = '/login';
    }
    return Promise.reject(error);
  }
);

// Auth API
export const authAPI = {
  login: (credentials) => api.post('/auth/login', credentials),
  register: (data) => api.post('/auth/register', data),
  forgotPassword: (data) => api.post('/auth/forgot-password', data),
  resetPassword: (data) => api.post('/auth/reset-password', data),
  verifyOtp: (data) => api.post('/auth/verify-otp', data),
};

// Events API
export const eventsAPI = {
  getAll: (params) => api.get('/events', { params }),
  getById: (id) => api.get(`/events/${id}`),
  create: (data) => api.post('/events', data),
  update: (id, data) => api.put(`/events/${id}`, data),
  delete: (id) => api.delete(`/events/${id}`),
  approve: (id) => api.post(`/events/${id}/approve`),
  reject: (id) => api.post(`/events/${id}/reject`),
};

// Registrations API
export const registrationsAPI = {
  register: (eventId) => api.post('/registrations', eventId),
  unregister: (eventId) => api.delete(`/registrations/${eventId}`),
  getMy: (status) => api.get('/registrations/my', { params: { status } }),
  getByEvent: (eventId) => api.get(`/registrations/event/${eventId}`),
  approve: (id) => api.put(`/registrations/${id}/approve`),
  reject: (id) => api.put(`/registrations/${id}/reject`),
  checkIn: (id) => api.post(`/registrations/${id}/checkin`),
};

// Users API
export const usersAPI = {
  getAll: (params) => api.get('/users', { params }),
  getById: (id) => api.get(`/users/${id}`),
  create: (data) => api.post('/users', data),
  bulkCreate: (data) => api.post('/users/bulk', data),
  bulkCreateFromFile: (file) => {
    const form = new FormData();
    form.append('file', file);
    return api.post('/users/bulk-file', form, {
      responseType: 'blob',
      headers: { 'Content-Type': 'multipart/form-data' },
    });
  },
  update: (id, data) => api.put(`/users/${id}`, data),
  delete: (id) => api.delete(`/users/${id}`),
  getAnalytics: () => api.get('/users/analytics'),
};

// Notifications API
export const notificationsAPI = {
  getAll: (unreadOnly) => api.get('/notifications', { params: { unreadOnly } }),
  markAsRead: (id) => api.put(`/notifications/${id}/read`),
  markAllAsRead: () => api.put('/notifications/read-all'),
  getUnreadCount: () => api.get('/notifications/unread-count'),
};

export default api;

