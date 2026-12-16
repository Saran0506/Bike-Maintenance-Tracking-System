const API_BASE = import.meta.env.VITE_API_URL || '/api';

async function request(path, options = {}) {
  const token = localStorage.getItem('bmt_token');
  const headers = {
    ...(options.body ? { 'Content-Type': 'application/json' } : {}),
    ...(token ? { Authorization: `Bearer ${token}` } : {}),
    ...options.headers,
  };

  const response = await fetch(`${API_BASE}${path}`, {
    ...options,
    headers,
  });

  if (response.status === 401 && !path.startsWith('/auth/login') && !path.startsWith('/auth/register')) {
    localStorage.removeItem('bmt_token');
    localStorage.removeItem('bmt_user');
    window.dispatchEvent(new Event('auth:unauthorized'));
  }

  if (response.status === 204) {
    return null;
  }

  const text = await response.text();
  const data = text ? JSON.parse(text) : null;

  if (!response.ok) {
    const message =
      data?.message ||
      data?.title ||
      (Array.isArray(data?.errors) ? data.errors.join(', ') : null) ||
      `Request failed (${response.status})`;
    throw new Error(message);
  }

  return data;
}

export const api = {
  // Auth
  register: (body) => request('/auth/register', { method: 'POST', body: JSON.stringify(body) }),
  login: (body) => request('/auth/login', { method: 'POST', body: JSON.stringify(body) }),
  logout: () => request('/auth/logout', { method: 'POST' }),
  getProfile: () => request('/auth/profile'),
  updateProfile: (body) => request('/auth/profile', { method: 'PUT', body: JSON.stringify(body) }),

  // Users (Admin)
  getUsers: (role) => request(`/users${role ? `?role=${encodeURIComponent(role)}` : ''}`),
  createUser: (body) => request('/users', { method: 'POST', body: JSON.stringify(body) }),
  updateUserRole: (id, role) => request(`/users/${id}/role`, { method: 'PUT', body: JSON.stringify({ role }) }),
  deleteUser: (id) => request(`/users/${id}`, { method: 'DELETE' }),

  // Bikes
  getBikes: () => request('/bikes'),
  createBike: (body) => request('/bikes', { method: 'POST', body: JSON.stringify(body) }),
  updateBike: (id, body) => request(`/bikes/${id}`, { method: 'PUT', body: JSON.stringify(body) }),
  deleteBike: (id) => request(`/bikes/${id}`, { method: 'DELETE' }),

  // Bookings
  getBookings: (status) => request(`/bookings${status ? `?status=${encodeURIComponent(status)}` : ''}`),
  createBooking: (body) => request('/bookings', { method: 'POST', body: JSON.stringify(body) }),
  updateBookingStatus: (bookingId, status, reason = null) =>
    request('/bookings/status', { method: 'PUT', body: JSON.stringify({ bookingId, status, reason }) }),
  cancelBooking: (id) => request(`/bookings/${id}/cancel`, { method: 'PUT' }),

  // Assignments
  getAssignments: (status) => request(`/assignments${status ? `?status=${encodeURIComponent(status)}` : ''}`),
  getMyJobs: (status) => request(`/assignments/my-jobs${status ? `?status=${encodeURIComponent(status)}` : ''}`),
  assignMechanic: (body) => request('/assignments', { method: 'POST', body: JSON.stringify(body) }),
  reassignMechanic: (bookingId, body) =>
    request(`/assignments/${bookingId}`, { method: 'PUT', body: JSON.stringify(body) }),

  // Service Records & Spare Parts
  getServiceRecords: (bikeId, pendingReview) => {
    const params = new URLSearchParams();
    if (bikeId) params.set('bikeId', bikeId);
    if (pendingReview !== undefined) params.set('pendingReview', pendingReview);
    const qs = params.toString();
    return request(`/service-records${qs ? `?${qs}` : ''}`);
  },
  createServiceRecord: (body) => request('/service-records', { method: 'POST', body: JSON.stringify(body) }),
  reviewServiceRecord: (id, adminReviewNotes) =>
    request(`/service-records/${id}/review`, { method: 'POST', body: JSON.stringify({ adminReviewNotes }) }),
  requestServiceRevision: (id, adminReviewNotes) =>
    request(`/service-records/${id}/request-revision`, { method: 'POST', body: JSON.stringify({ adminReviewNotes }) }),
  getSpareParts: (bikeId) => request(`/spare-parts${bikeId ? `?bikeId=${bikeId}` : ''}`),
  addSparePart: (body) => request('/spare-parts', { method: 'POST', body: JSON.stringify(body) }),

  // Expenses
  getExpenses: (params = {}) => {
    const qs = new URLSearchParams(params).toString();
    return request(`/expenses${qs ? `?${qs}` : ''}`);
  },
  getExpenseSummary: (params = {}) => {
    const qs = new URLSearchParams(params).toString();
    return request(`/expenses/summary${qs ? `?${qs}` : ''}`);
  },

  // Notifications
  getNotifications: (unreadOnly = false) => request(`/notifications?unreadOnly=${unreadOnly}`),
  getUnreadNotificationCount: () => request('/notifications/unread-count'),
  markNotificationRead: (id) => request(`/notifications/${id}/read`, { method: 'PUT' }),
  markAllNotificationsRead: () => request('/notifications/read-all', { method: 'PUT' }),
  evaluateReminders: () => request('/notifications/evaluate-reminders', { method: 'POST' }),

  // Dashboards
  getCustomerDashboard: () => request('/dashboard/customer'),
  getMechanicDashboard: () => request('/dashboard/mechanic'),
  getAdminDashboard: () => request('/dashboard/admin'),
};
