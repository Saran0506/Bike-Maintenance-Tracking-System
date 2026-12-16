import React, { useEffect, useState } from 'react';
import { api } from '../api/client.js';
import { useAuth } from '../context/AuthContext.jsx';

export default function ServiceHistoryPage() {
  const { hasRole } = useAuth();
  const isAdmin = hasRole('ServiceAdmin');
  const [records, setRecords] = useState([]);
  const [parts, setParts] = useState([]);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');

  const load = () => {
    Promise.all([api.getServiceRecords(), api.getSpareParts()])
      .then(([r, p]) => {
        setRecords(r);
        setParts(p);
      })
      .catch((err) => setError(err.message));
  };

  useEffect(() => { load(); }, []);

  const handleReview = async (id) => {
    setError('');
    setMessage('');
    try {
      await api.reviewServiceRecord(id, 'Reviewed and shared by Admin.');
      setMessage(`Service record #${id} reviewed and shared with customer.`);
      load();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleRequestRevision = async (id) => {
    const reason = window.prompt('Revision notes for mechanic:', 'Please verify task/parts details.');
    if (reason === null) return;
    setError('');
    setMessage('');
    try {
      await api.requestServiceRevision(id, reason);
      setMessage(`Revision requested for service record #${id}.`);
      load();
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div>
      <h2 className="h4 mb-3">Service History & Spare Parts</h2>
      {error && <div className="alert alert-danger">{error}</div>}
      {message && <div className="alert alert-success">{message}</div>}

      <div className="card mb-4">
        <div className="card-header fw-semibold">Service Records</div>
        <div className="table-responsive">
          <table className="table table-hover mb-0">
            <thead>
              <tr>
                <th>Date</th><th>Bike</th><th>Mechanic</th><th>Tasks</th><th>Total Cost</th><th>Review Status</th>
                {isAdmin && <th />}
              </tr>
            </thead>
            <tbody>
              {records.length === 0 ? (
                <tr><td colSpan={isAdmin ? 7 : 6} className="text-muted text-center py-3">No service records found.</td></tr>
              ) : records.map((r) => (
                <tr key={r.serviceRecordId}>
                  <td>{r.serviceDate.slice(0, 10)}</td>
                  <td>{r.bikeNumber} ({r.bikeBrandModel})</td>
                  <td>{r.mechanicName}</td>
                  <td>{r.tasks.map((t) => t.taskType).join(', ')}</td>
                  <td className="fw-semibold">{r.totalServiceCost}</td>
                  <td>
                    {r.isReviewedByAdmin ? (
                      <span className="badge bg-success">Shared with Customer</span>
                    ) : (
                      <span className="badge bg-warning text-dark">Pending Admin Review</span>
                    )}
                  </td>
                  {isAdmin && (
                    <td className="text-end">
                      {!r.isReviewedByAdmin && (
                        <div className="d-flex gap-2 justify-content-end">
                          <button className="btn btn-sm btn-success" onClick={() => handleReview(r.serviceRecordId)}>
                            Review & Share
                          </button>
                          <button className="btn btn-sm btn-outline-warning" onClick={() => handleRequestRevision(r.serviceRecordId)}>
                            Revision
                          </button>
                        </div>
                      )}
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      <div className="card">
        <div className="card-header fw-semibold">Replaced Spare Parts</div>
        <div className="table-responsive">
          <table className="table table-hover mb-0">
            <thead>
              <tr><th>Date</th><th>Bike</th><th>Part Type</th><th>Part Name</th><th>Qty</th><th>Total</th></tr>
            </thead>
            <tbody>
              {parts.length === 0 ? (
                <tr><td colSpan="6" className="text-muted text-center py-3">No spare parts replaced.</td></tr>
              ) : parts.map((p) => (
                <tr key={p.sparePartId}>
                  <td>{p.replacedDate.slice(0, 10)}</td>
                  <td>{p.bikeNumber}</td>
                  <td>{p.partType}</td>
                  <td>{p.partName}</td>
                  <td>{p.quantity}</td>
                  <td className="fw-semibold">{p.totalCost}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}
