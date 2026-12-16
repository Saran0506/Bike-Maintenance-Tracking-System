import React, { useEffect, useState } from 'react';
import { api } from '../api/client.js';

const emptyForm = {
  bikeNumber: '',
  brand: '',
  model: '',
  purchaseDate: '',
  insuranceExpiryDate: '',
  rcExpiryDate: '',
};

export default function BikesPage() {
  const [bikes, setBikes] = useState([]);
  const [form, setForm] = useState(emptyForm);
  const [editingId, setEditingId] = useState(null);
  const [error, setError] = useState('');

  const loadBikes = async () => {
    try {
      setBikes(await api.getBikes());
    } catch (err) {
      setError(err.message);
    }
  };

  useEffect(() => { loadBikes(); }, []);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError('');
    const payload = {
      ...form,
      insuranceExpiryDate: form.insuranceExpiryDate || null,
      rcExpiryDate: form.rcExpiryDate || null,
    };
    try {
      if (editingId) await api.updateBike(editingId, payload);
      else await api.createBike(payload);
      setForm(emptyForm);
      setEditingId(null);
      await loadBikes();
    } catch (err) {
      setError(err.message);
    }
  };

  const startEdit = (b) => {
    setEditingId(b.bikeId);
    setForm({
      bikeNumber: b.bikeNumber,
      brand: b.brand,
      model: b.model,
      purchaseDate: b.purchaseDate.slice(0, 10),
      insuranceExpiryDate: b.insuranceExpiryDate ? b.insuranceExpiryDate.slice(0, 10) : '',
      rcExpiryDate: b.rcExpiryDate ? b.rcExpiryDate.slice(0, 10) : '',
    });
  };

  const handleDelete = async (id) => {
    try {
      await api.deleteBike(id);
      await loadBikes();
    } catch (err) {
      setError(err.message);
    }
  };

  const renderExpiryBadge = (date, status, days) => {
    if (!date) return <span className="badge bg-secondary">Not Set</span>;
    const formatted = date.slice(0, 10);
    if (status === 'Expired') {
      return <span className="badge bg-danger">{formatted} (Expired)</span>;
    }
    if (status === 'ExpiringSoon') {
      return <span className="badge bg-warning text-dark">{formatted} ({days}d left)</span>;
    }
    return <span className="badge bg-success">{formatted} (Valid)</span>;
  };

  return (
    <div>
      <h2 className="h4 mb-3">Bike Management</h2>
      {error && <div className="alert alert-danger">{error}</div>}

      <div className="card mb-4">
        <div className="card-header fw-semibold">{editingId ? 'Edit Bike' : 'Register New Bike'}</div>
        <div className="card-body">
          <form onSubmit={handleSubmit} className="row g-3">
            <div className="col-md-4">
              <label className="form-label">Bike Number</label>
              <input className="form-control" value={form.bikeNumber} onChange={(e) => setForm({ ...form, bikeNumber: e.target.value })} required />
            </div>
            <div className="col-md-4">
              <label className="form-label">Brand</label>
              <input className="form-control" value={form.brand} onChange={(e) => setForm({ ...form, brand: e.target.value })} required />
            </div>
            <div className="col-md-4">
              <label className="form-label">Model</label>
              <input className="form-control" value={form.model} onChange={(e) => setForm({ ...form, model: e.target.value })} required />
            </div>
            <div className="col-md-4">
              <label className="form-label">Purchase Date</label>
              <input type="date" className="form-control" value={form.purchaseDate} onChange={(e) => setForm({ ...form, purchaseDate: e.target.value })} required />
            </div>
            <div className="col-md-4">
              <label className="form-label">Insurance Expiry</label>
              <input type="date" className="form-control" value={form.insuranceExpiryDate} onChange={(e) => setForm({ ...form, insuranceExpiryDate: e.target.value })} />
            </div>
            <div className="col-md-4">
              <label className="form-label">RC Expiry</label>
              <input type="date" className="form-control" value={form.rcExpiryDate} onChange={(e) => setForm({ ...form, rcExpiryDate: e.target.value })} />
            </div>
            <div className="col-12 d-flex gap-2">
              <button className="btn btn-primary">{editingId ? 'Save Changes' : 'Add Bike'}</button>
              {editingId && (
                <button type="button" className="btn btn-secondary" onClick={() => { setEditingId(null); setForm(emptyForm); }}>
                  Cancel
                </button>
              )}
            </div>
          </form>
        </div>
      </div>

      <div className="card">
        <div className="table-responsive">
          <table className="table table-hover mb-0">
            <thead>
              <tr><th>Number</th><th>Brand & Model</th><th>Purchase</th><th>Insurance</th><th>RC</th><th /></tr>
            </thead>
            <tbody>
              {bikes.map((b) => (
                <tr key={b.bikeId}>
                  <td className="fw-semibold">{b.bikeNumber}</td>
                  <td>{b.brand} {b.model}</td>
                  <td>{b.purchaseDate.slice(0, 10)}</td>
                  <td>{renderExpiryBadge(b.insuranceExpiryDate, b.insuranceStatus, b.daysToInsuranceExpiry)}</td>
                  <td>{renderExpiryBadge(b.rcExpiryDate, b.rcStatus, b.daysToRcExpiry)}</td>
                  <td className="text-end">
                    <button className="btn btn-sm btn-outline-primary me-2" onClick={() => startEdit(b)}>Edit</button>
                    <button className="btn btn-sm btn-outline-danger" onClick={() => handleDelete(b.bikeId)}>Delete</button>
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
