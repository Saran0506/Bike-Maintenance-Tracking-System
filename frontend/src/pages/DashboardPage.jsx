import React, { useEffect, useState } from 'react';
import { api } from '../api/client.js';
import { useAuth } from '../context/AuthContext.jsx';

export default function DashboardPage() {
  const { hasRole } = useAuth();
  const [data, setData] = useState(null);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');

  const load = async () => {
    try {
      if (hasRole('ServiceAdmin')) setData({ role: 'ServiceAdmin', payload: await api.getAdminDashboard() });
      else if (hasRole('Mechanic')) setData({ role: 'Mechanic', payload: await api.getMechanicDashboard() });
      else setData({ role: 'Customer', payload: await api.getCustomerDashboard() });
    } catch (err) {
      setError(err.message);
    }
  };

  useEffect(() => { load(); }, [hasRole]);

  const handleReviewAndShare = async (serviceRecordId) => {
    setError('');
    setMessage('');
    try {
      await api.reviewServiceRecord(serviceRecordId, 'Reviewed and shared by Admin.');
      setMessage(`Service record #${serviceRecordId} reviewed and shared with customer.`);
      await load();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleRequestRevision = async (serviceRecordId) => {
    const reason = window.prompt('Revision notes for mechanic:', 'Please verify task/parts details.');
    if (reason === null) return;
    setError('');
    setMessage('');
    try {
      await api.requestServiceRevision(serviceRecordId, reason);
      setMessage(`Revision requested for service record #${serviceRecordId}.`);
      await load();
    } catch (err) {
      setError(err.message);
    }
  };

  if (error) return <div className="alert alert-danger">{error}</div>;
  if (!data) return <div className="text-muted">Loading dashboard...</div>;

  const { role, payload } = data;

  if (role === 'Customer') {
    return (
      <div>
        <h2 className="h4 mb-4">Customer Dashboard</h2>
        <div className="row g-3 mb-4">
          <div className="col-md-3">
            <div className="card text-bg-primary">
              <div className="card-body">
                <div className="small">Total Bikes</div>
                <div className="display-6 fw-bold">{payload.totalBikes}</div>
              </div>
            </div>
          </div>
          <div className="col-md-3">
            <div className="card text-bg-warning">
              <div className="card-body">
                <div className="small">Upcoming Services</div>
                <div className="display-6 fw-bold">{payload.upcomingServicesCount}</div>
              </div>
            </div>
          </div>
          <div className="col-md-3">
            <div className="card text-bg-danger">
              <div className="card-body">
                <div className="small">Expiring Insurance / RC</div>
                <div className="display-6 fw-bold">{payload.expiringDocumentsCount}</div>
              </div>
            </div>
          </div>
          <div className="col-md-3">
            <div className="card text-bg-success">
              <div className="card-body">
                <div className="small">Recent Expenses</div>
                <div className="display-6 fw-bold">{payload.recentExpenses.length}</div>
              </div>
            </div>
          </div>
        </div>

        {payload.expiringDocuments?.length > 0 && (
          <div className="card border-danger mb-4">
            <div className="card-header bg-danger text-white fw-semibold">
              Insurance & RC Expiry Alerts
            </div>
            <div className="table-responsive">
              <table className="table table-sm mb-0">
                <thead><tr><th>Bike</th><th>Document</th><th>Expiry Date</th><th>Status</th></tr></thead>
                <tbody>
                  {payload.expiringDocuments.map((d, idx) => (
                    <tr key={`${d.bikeId}-${d.documentType}-${idx}`}>
                      <td className="fw-semibold">{d.bikeNumber} ({d.bikeBrandModel})</td>
                      <td>{d.documentType}</td>
                      <td>{d.expiryDate.slice(0, 10)}</td>
                      <td>
                        <span className={`badge ${d.status === 'Expired' ? 'bg-danger' : 'bg-warning text-dark'}`}>
                          {d.status === 'Expired' ? `Expired (${Math.abs(d.daysRemaining)}d ago)` : `${d.daysRemaining}d left`}
                        </span>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}

        <div className="row g-4">
          <div className="col-lg-6">
            <div className="card">
              <div className="card-header fw-semibold">Upcoming Service Bookings</div>
              <div className="table-responsive">
                <table className="table table-sm mb-0">
                  <thead><tr><th>Bike</th><th>Service</th><th>Date</th><th>Status</th></tr></thead>
                  <tbody>
                    {payload.upcomingServices.length === 0 ? (
                      <tr><td colSpan="4" className="text-muted text-center py-3">No upcoming services.</td></tr>
                    ) : payload.upcomingServices.map((b) => (
                      <tr key={b.bookingId}>
                        <td>{b.bikeNumber}</td><td>{b.serviceType}</td>
                        <td>{b.bookingDate.slice(0, 10)}</td>
                        <td><span className="badge bg-info text-dark">{b.status}</span></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          </div>

          <div className="col-lg-6">
            <div className="card">
              <div className="card-header fw-semibold">Recent Expenses</div>
              <div className="table-responsive">
                <table className="table table-sm mb-0">
                  <thead><tr><th>Bike</th><th>Service</th><th>Parts</th><th>Total</th></tr></thead>
                  <tbody>
                    {payload.recentExpenses.length === 0 ? (
                      <tr><td colSpan="4" className="text-muted text-center py-3">No expenses recorded.</td></tr>
                    ) : payload.recentExpenses.map((e) => (
                      <tr key={e.expenseId}>
                        <td>{e.bikeNumber}</td><td>{e.serviceCost}</td>
                        <td>{e.partsCost}</td><td className="fw-semibold">{e.totalCost}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        </div>
      </div>
    );
  }

  if (role === 'Mechanic') {
    return (
      <div>
        <h2 className="h4 mb-4">Mechanic Dashboard</h2>
        <div className="row g-3 mb-4">
          <div className="col-md-6">
            <div className="card text-bg-warning">
              <div className="card-body">
                <div className="small">Assigned Jobs</div>
                <div className="display-6 fw-bold">{payload.assignedJobsCount}</div>
              </div>
            </div>
          </div>
          <div className="col-md-6">
            <div className="card text-bg-success">
              <div className="card-body">
                <div className="small">Completed Jobs</div>
                <div className="display-6 fw-bold">{payload.completedJobsCount}</div>
              </div>
            </div>
          </div>
        </div>
      </div>
    );
  }

  return (
    <div>
      <h2 className="h4 mb-4">Service Admin Dashboard</h2>
      {message && <div className="alert alert-success">{message}</div>}
      <div className="row g-3 mb-4">
        <div className="col-md-3">
          <div className="card text-bg-primary">
            <div className="card-body">
              <div className="small">Total Customers</div>
              <div className="display-6 fw-bold">{payload.totalCustomers}</div>
            </div>
          </div>
        </div>
        <div className="col-md-3">
          <div className="card text-bg-success">
            <div className="card-body">
              <div className="small">Total Services</div>
              <div className="display-6 fw-bold">{payload.totalServices}</div>
            </div>
          </div>
        </div>
        <div className="col-md-3">
          <div className="card text-bg-warning">
            <div className="card-body">
              <div className="small">Pending Bookings</div>
              <div className="display-6 fw-bold">{payload.pendingBookingsCount}</div>
            </div>
          </div>
        </div>
        <div className="col-md-3">
          <div className="card text-bg-info">
            <div className="card-body">
              <div className="small">Pending Service Reviews</div>
              <div className="display-6 fw-bold">{payload.pendingReviewServicesCount}</div>
            </div>
          </div>
        </div>
      </div>

      {payload.pendingReviewServices?.length > 0 && (
        <div className="card">
          <div className="card-header fw-semibold">Completed Work — Pending Admin Review</div>
          <div className="table-responsive">
            <table className="table table-hover mb-0">
              <thead>
                <tr><th>Record</th><th>Bike</th><th>Mechanic</th><th>Total Cost</th><th>Notes</th><th /></tr>
              </thead>
              <tbody>
                {payload.pendingReviewServices.map((sr) => (
                  <tr key={sr.serviceRecordId}>
                    <td>#{sr.serviceRecordId}</td>
                    <td>{sr.bikeNumber} ({sr.bikeBrandModel})</td>
                    <td>{sr.mechanicName}</td>
                    <td className="fw-semibold">{sr.totalServiceCost}</td>
                    <td>{sr.notes || '-'}</td>
                    <td className="text-end">
                      <div className="d-flex gap-2 justify-content-end">
                        <button
                          className="btn btn-sm btn-success"
                          onClick={() => handleReviewAndShare(sr.serviceRecordId)}
                        >
                          Review & Share
                        </button>
                        <button
                          className="btn btn-sm btn-outline-warning"
                          onClick={() => handleRequestRevision(sr.serviceRecordId)}
                        >
                          Request Revision
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
    </div>
  );
}
