import React, { useEffect, useState } from 'react';
import { api } from '../api/client.js';

export default function ProfilePage() {
  const [form, setForm] = useState({ fullName: '', phoneNumber: '', specialization: '' });
  const [email, setEmail] = useState('');
  const [roles, setRoles] = useState([]);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  useEffect(() => {
    api.getProfile()
      .then((p) => {
        setEmail(p.email);
        setRoles(p.roles || []);
        setForm({
          fullName: p.fullName || '',
          phoneNumber: p.phoneNumber || '',
          specialization: p.specialization || '',
        });
      })
      .catch((err) => setError(err.message));
  }, []);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setError('');
    setSuccess('');
    try {
      await api.updateProfile(form);
      setSuccess('Profile updated successfully.');
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div style={{ maxWidth: 520 }}>
      <h2 className="h4 mb-3">My Profile</h2>
      {error && <div className="alert alert-danger">{error}</div>}
      {success && <div className="alert alert-success">{success}</div>}
      <div className="card">
        <div className="card-body">
          <div className="mb-3">
            <label className="form-label">Email</label>
            <input className="form-control" value={email} disabled />
          </div>
          <div className="mb-3">
            <label className="form-label">Roles</label>
            <div>{roles.map((r) => <span key={r} className="badge bg-secondary me-1">{r}</span>)}</div>
          </div>
          <form onSubmit={handleSubmit}>
            <div className="mb-3">
              <label className="form-label">Full Name</label>
              <input className="form-control" value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} required />
            </div>
            <div className="mb-3">
              <label className="form-label">Phone Number</label>
              <input className="form-control" value={form.phoneNumber} onChange={(e) => setForm({ ...form, phoneNumber: e.target.value })} />
            </div>
            <div className="mb-3">
              <label className="form-label">Specialization (Mechanics)</label>
              <input className="form-control" value={form.specialization} onChange={(e) => setForm({ ...form, specialization: e.target.value })} />
            </div>
            <button className="btn btn-primary">Save Profile</button>
          </form>
        </div>
      </div>
    </div>
  );
}
