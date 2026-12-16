import React, { useCallback, useEffect, useState } from 'react';
import { Link, NavLink, useLocation, useNavigate } from 'react-router-dom';
import { api } from '../api/client.js';
import { useAuth } from '../context/AuthContext.jsx';

export default function Navbar() {
  const { user, logout, hasRole } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [unreadCount, setUnreadCount] = useState(0);

  const refreshUnreadCount = useCallback(() => {
    if (!user) return;
    api.getUnreadNotificationCount()
      .then((res) => setUnreadCount(res?.unreadCount || 0))
      .catch(() => {});
  }, [user]);

  useEffect(() => {
    refreshUnreadCount();
  }, [refreshUnreadCount, location.pathname]);

  useEffect(() => {
    window.addEventListener('notifications:updated', refreshUnreadCount);
    return () => window.removeEventListener('notifications:updated', refreshUnreadCount);
  }, [refreshUnreadCount]);

  const handleLogout = async () => {
    await logout();
    navigate('/login');
  };

  if (!user) return null;

  const isCustomer = hasRole('Customer');
  const isMechanic = hasRole('Mechanic');
  const isAdmin = hasRole('ServiceAdmin');

  return (
    <nav className="navbar navbar-expand-lg navbar-dark bg-dark mb-4">
      <div className="container">
        <Link className="navbar-brand fw-semibold" to="/">
          BikeMaintenance
        </Link>
        <button
          className="navbar-toggler"
          type="button"
          data-bs-toggle="collapse"
          data-bs-target="#mainNav"
        >
          <span className="navbar-toggler-icon" />
        </button>

        <div className="collapse navbar-collapse" id="mainNav">
          <ul className="navbar-nav me-auto mb-2 mb-lg-0">
            <li className="nav-item">
              <NavLink className="nav-link" to="/">Dashboard</NavLink>
            </li>
            {isCustomer && (
              <li className="nav-item">
                <NavLink className="nav-link" to="/bikes">Bikes</NavLink>
              </li>
            )}
            {(isCustomer || isAdmin) && (
              <>
                <li className="nav-item">
                  <NavLink className="nav-link" to="/bookings">Bookings</NavLink>
                </li>
                <li className="nav-item">
                  <NavLink className="nav-link" to="/expenses">Expenses</NavLink>
                </li>
              </>
            )}
            {isMechanic && (
              <li className="nav-item">
                <NavLink className="nav-link" to="/my-jobs">My Jobs</NavLink>
              </li>
            )}
            <li className="nav-item">
              <NavLink className="nav-link" to="/service-history">Service History</NavLink>
            </li>
            <li className="nav-item">
              <NavLink className="nav-link" to="/notifications">
                Notifications
                {unreadCount > 0 && (
                  <span className="badge bg-danger ms-1">{unreadCount}</span>
                )}
              </NavLink>
            </li>
            {isAdmin && (
              <li className="nav-item">
                <NavLink className="nav-link" to="/users">Users</NavLink>
              </li>
            )}
          </ul>

          <div className="d-flex align-items-center gap-3 text-light">
            <Link className="small text-light text-decoration-none" to="/profile">
              {user.fullName} <span className="badge bg-secondary ms-1">{user.roles?.join(', ')}</span>
            </Link>
            <button className="btn btn-outline-light btn-sm" onClick={handleLogout}>
              Logout
            </button>
          </div>
        </div>
      </div>
    </nav>
  );
}
