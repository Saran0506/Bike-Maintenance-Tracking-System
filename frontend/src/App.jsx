import React from 'react';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { AuthProvider, useAuth } from './context/AuthContext.jsx';
import Navbar from './components/Navbar.jsx';
import LoginPage from './pages/LoginPage.jsx';
import RegisterPage from './pages/RegisterPage.jsx';
import DashboardPage from './pages/DashboardPage.jsx';
import BikesPage from './pages/BikesPage.jsx';
import BookingsPage from './pages/BookingsPage.jsx';
import MechanicJobsPage from './pages/MechanicJobsPage.jsx';
import ServiceHistoryPage from './pages/ServiceHistoryPage.jsx';
import ExpensesPage from './pages/ExpensesPage.jsx';
import NotificationsPage from './pages/NotificationsPage.jsx';
import AdminUsersPage from './pages/AdminUsersPage.jsx';
import ProfilePage from './pages/ProfilePage.jsx';

function ProtectedRoute({ children, role }) {
  const { user, hasRole } = useAuth();
  if (!user) return <Navigate to="/login" replace />;
  if (role && !hasRole(role)) return <Navigate to="/" replace />;
  return children;
}

export default function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Navbar />
        <div className="container pb-5">
          <Routes>
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />
            <Route path="/" element={<ProtectedRoute><DashboardPage /></ProtectedRoute>} />
            <Route path="/bikes" element={<ProtectedRoute role="Customer"><BikesPage /></ProtectedRoute>} />
            <Route path="/bookings" element={<ProtectedRoute><BookingsPage /></ProtectedRoute>} />
            <Route path="/my-jobs" element={<ProtectedRoute><MechanicJobsPage /></ProtectedRoute>} />
            <Route path="/service-history" element={<ProtectedRoute><ServiceHistoryPage /></ProtectedRoute>} />
            <Route path="/expenses" element={<ProtectedRoute><ExpensesPage /></ProtectedRoute>} />
            <Route path="/notifications" element={<ProtectedRoute><NotificationsPage /></ProtectedRoute>} />
            <Route path="/users" element={<ProtectedRoute><AdminUsersPage /></ProtectedRoute>} />
            <Route path="/profile" element={<ProtectedRoute><ProfilePage /></ProtectedRoute>} />
            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        </div>
      </BrowserRouter>
    </AuthProvider>
  );
}
