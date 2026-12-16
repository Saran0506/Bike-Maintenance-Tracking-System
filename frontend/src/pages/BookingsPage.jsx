import React, { useEffect, useState } from 'react';
import { api } from '../api/client.js';
import { useAuth } from '../context/AuthContext.jsx';

export default function BookingsPage() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('ServiceAdmin');
  const isCustomer = hasRole('Customer');
  const [bookings, setBookings] = useState([]);
  const [bikes, setBikes] = useState([]);
  const [mechanics, setMechanics] = useState([]);
  const [selectedMechanic, setSelectedMechanic] = useState({});
  const [form, setForm] = useState({ bikeId: '', bookingDate: '', serviceType: 'General Service', notes: '' });
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const load = async () => {
    try {
      const bList = await api.getBookings();
      setBookings(bList);
      if (isCustomer) {
        setBikes(await api.getBikes());
      }
      if (isAdmin) {
        setMechanics(await api.getUsers('Mechanic'));
      }
    } catch (err) {
      setError(err.message);
    }
  };

  useEffect(() => { load(); }, [isAdmin, isCustomer]);

  const today = new Date().toLocaleDateString('en-CA');
  const isSunday = (dateStr) => {
    if (!dateStr) return false;
    return new Date(`${dateStr}T00:00:00`).getDay() === 0;
  };

  const handleDateChange = (val) => {
    if (isSunday(val)) {
      setError('Service center is closed on Sundays. Please choose Monday–Saturday.');
      setForm({ ...form, bookingDate: '' });
      return;
    }
    setError('');
    setForm({ ...form, bookingDate: val });
  };

  const handleCreate = async (e) => {
    e.preventDefault();
    setError('');
    setSuccess('');
    if (!form.bookingDate || form.bookingDate < today) {
      setError('Booking date cannot be in the past.');
      return;
    }
    if (isSunday(form.bookingDate)) {
      setError('Service center is closed on Sundays. Please choose Monday–Saturday.');
      return;
    }
    try {
      await api.createBooking({ ...form, bikeId: Number(form.bikeId) });
      setForm({ bikeId: '', bookingDate: '', serviceType: 'General Service', notes: '' });
      setSuccess('Booking request submitted with status Pending. Waiting for Admin approval.');
      await load();
      window.dispatchEvent(new Event('notifications:updated'));
    } catch (err) {
      setError(err.message);
    }
  };

  const handleApprove = async (bookingId) => {
    setError('');
    setSuccess('');
    try {
      await api.updateBookingStatus(bookingId, 'Approved');
      setSuccess(`Booking #${bookingId} approved. You can now assign a mechanic.`);
      await load();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleReject = async (bookingId) => {
    const reason = window.prompt('Optional rejection reason:', 'Slot unavailable');
    if (reason === null) return;
    setError('');
    setSuccess('');
    try {
      await api.updateBookingStatus(bookingId, 'Rejected', reason);
      setSuccess(`Booking #${bookingId} rejected.`);
      await load();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleCancel = async (bookingId) => {
    setError('');
    setSuccess('');
    try {
      await api.cancelBooking(bookingId);
      setSuccess(`Booking #${bookingId} cancelled.`);
      await load();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleAssign = async (bookingId, isReassign = false) => {
    setError('');
    setSuccess('');
    const mechanicId = selectedMechanic[bookingId];
    if (!mechanicId) {
      setError('Please select a mechanic first.');
      return;
    }
    try {
      if (isReassign) {
        await api.reassignMechanic(bookingId, { mechanicId });
        setSuccess(`Mechanic reassigned for Booking #${bookingId}.`);
      } else {
        await api.assignMechanic({ bookingId, mechanicId });
        setSuccess(`Mechanic assigned to Booking #${bookingId}.`);
      }
      await load();
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div>
      <h2 className="h4 mb-3">Service Bookings</h2>
      {error && <div className="alert alert-danger">{error}</div>}
      {success && <div className="alert alert-success">{success}</div>}

      {isCustomer && (
        <div className="card mb-4">
          <div className="card-header fw-semibold">Request a Service Booking</div>
          <div className="card-body">
            <form onSubmit={handleCreate} className="row g-3">
              <div className="col-md-4">
                <label className="form-label">Bike</label>
                <select className="form-select" value={form.bikeId} onChange={(e) => setForm({ ...form, bikeId: e.target.value })} required>
                  <option value="">Select bike...</option>
                  {bikes.map((b) => <option key={b.bikeId} value={b.bikeId}>{b.bikeNumber} ({b.brand} {b.model})</option>)}
                </select>
              </div>
              <div className="col-md-3">
                <label className="form-label">Booking Date</label>
                <input
                  type="date"
                  className="form-control"
                  min={today}
                  value={form.bookingDate}
                  onChange={(e) => handleDateChange(e.target.value)}
                  required
                />
                <div className="form-text">Closed on Sundays.</div>
              </div>
              <div className="col-md-5">
                <label className="form-label">Service Type</label>
                <input className="form-control" value={form.serviceType} onChange={(e) => setForm({ ...form, serviceType: e.target.value })} required />
              </div>
              <div className="col-12">
                <label className="form-label">Notes</label>
                <input className="form-control" value={form.notes} onChange={(e) => setForm({ ...form, notes: e.target.value })} />
              </div>
              <div className="col-12">
                <button className="btn btn-primary">Request Booking</button>
              </div>
            </form>
          </div>
        </div>
      )}

      <div className="card">
        <div className="table-responsive">
          <table className="table table-hover mb-0">
            <thead>
              <tr><th>ID</th><th>Bike</th><th>Customer</th><th>Date</th><th>Service</th><th>Status</th><th>Actions</th></tr>
            </thead>
            <tbody>
              {bookings.length === 0 ? (
                <tr><td colSpan="7" className="text-muted text-center py-3">No bookings found.</td></tr>
              ) : bookings.map((b) => (
                <tr key={b.bookingId}>
                  <td>#{b.bookingId}</td>
                  <td>{b.bikeNumber}</td>
                  <td>{b.customerName}</td>
                  <td>{b.bookingDate.slice(0, 10)}</td>
                  <td>
                    {b.serviceType}
                    {b.rejectionReason && <div className="small text-danger">Reason: {b.rejectionReason}</div>}
                  </td>
                  <td><span className="badge bg-secondary">{b.status}</span></td>
                  <td>
                    {isCustomer && (b.status === 'Pending' || b.status === 'Approved') && (
                      <button className="btn btn-sm btn-outline-danger" onClick={() => handleCancel(b.bookingId)}>
                        Cancel
                      </button>
                    )}
                    {isAdmin && b.status === 'Pending' && (
                      <div className="d-flex gap-2">
                        <button className="btn btn-sm btn-success" onClick={() => handleApprove(b.bookingId)}>Approve</button>
                        <button className="btn btn-sm btn-outline-danger" onClick={() => handleReject(b.bookingId)}>Reject</button>
                      </div>
                    )}
                    {isAdmin && (b.status === 'Approved' || b.status === 'Assigned') && (
                      <div className="d-flex gap-2">
                        <select
                          className="form-select form-select-sm"
                          value={selectedMechanic[b.bookingId] || ''}
                          onChange={(e) => setSelectedMechanic({ ...selectedMechanic, [b.bookingId]: e.target.value })}
                        >
                          <option value="">Select mechanic...</option>
                          {mechanics.map((m) => <option key={m.id} value={m.id}>{m.fullName}</option>)}
                        </select>
                        <button className="btn btn-sm btn-primary" onClick={() => handleAssign(b.bookingId, b.status === 'Assigned')}>
                          {b.status === 'Assigned' ? 'Reassign' : 'Assign'}
                        </button>
                      </div>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}
