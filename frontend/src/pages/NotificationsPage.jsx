import React, { useEffect, useState } from 'react';
import { api } from '../api/client.js';
import { useAuth } from '../context/AuthContext.jsx';

export default function NotificationsPage() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('ServiceAdmin');
  const [items, setItems] = useState([]);
  const [error, setError] = useState('');
  const [info, setInfo] = useState('');

  const load = async () => {
    try {
      setItems(await api.getNotifications());
    } catch (err) {
      setError(err.message);
    }
  };

  useEffect(() => { load(); }, []);

  const markRead = async (id) => {
    setError('');
    try {
      await api.markNotificationRead(id);
      await load();
      window.dispatchEvent(new Event('notifications:updated'));
    } catch (err) {
      setError(err.message);
    }
  };

  const markAll = async () => {
    setError('');
    try {
      const res = await api.markAllNotificationsRead();
      setInfo(`Marked ${res.updatedCount} notification(s) as read.`);
      await load();
      window.dispatchEvent(new Event('notifications:updated'));
    } catch (err) {
      setError(err.message);
    }
  };

  const runReminders = async () => {
    setError('');
    setInfo('');
    try {
      const res = await api.evaluateReminders();
      setInfo(`Reminder engine evaluated: ${res.generatedCount} new reminder notification(s) generated.`);
      await load();
      window.dispatchEvent(new Event('notifications:updated'));
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div>
      <div className="d-flex justify-content-between align-items-center mb-3">
        <h2 className="h4 mb-0">Notifications</h2>
        <div className="d-flex gap-2">
          {isAdmin && (
            <button className="btn btn-outline-primary btn-sm" onClick={runReminders}>
              Run Reminder Engine
            </button>
          )}
          <button className="btn btn-outline-secondary btn-sm" onClick={markAll}>
            Mark All Read
          </button>
        </div>
      </div>

      <div className="alert alert-info small">
        <strong>How Notifications Work:</strong> Alerts are automatically generated for service booking requests,
        admin approvals, mechanic assignments, completed work awaiting admin review, shared service summaries,
        and upcoming/expired Insurance, RC, Next Service, and Battery replacement reminders.
      </div>

      {error && <div className="alert alert-danger">{error}</div>}
      {info && <div className="alert alert-success">{info}</div>}

      <div className="list-group">
        {items.length === 0 ? (
          <div className="list-group-item text-muted">No notifications yet.</div>
        ) : items.map((n) => (
          <div key={n.notificationId} className={`list-group-item d-flex justify-content-between align-items-start ${n.isRead ? '' : 'list-group-item-warning'}`}>
            <div>
              <div className="fw-semibold">
                {n.title}
                {n.reminderType && <span className="badge bg-secondary ms-2">{n.reminderType}</span>}
              </div>
              <div>{n.message}</div>
              <small className="text-muted">{n.createdAt.slice(0, 10)}</small>
            </div>
            {!n.isRead && (
              <button className="btn btn-sm btn-outline-dark" onClick={() => markRead(n.notificationId)}>
                Mark Read
              </button>
            )}
          </div>
        ))}
      </div>
    </div>
  );
}
