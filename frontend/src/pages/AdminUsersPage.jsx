import React, { useEffect, useState } from 'react';
import { api } from '../api/client.js';

export default function AdminUsersPage() {
  const [users, setUsers] = useState([]);
  const [form, setForm] = useState({ fullName: '', email: '', password: '', role: 'Mechanic', phoneNumber: '', specialization: '' });
  const [error, setError] = useState('');

  const load = async () => {
    try {
      setUsers(await api.getUsers());
    } catch (err) {
      setError(err.message);
    }
  };

  useEffect(() => { load(); }, []);

  const handleCreate = async (e) => {
    e.preventDefault();
    setError('');
    try {
      await api.createUser(form);
      setForm({ fullName: '', email: '', password: '', role: 'Mechanic', phoneNumber: '', specialization: '' });
      await load();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleRoleChange = async (id, role) => {
    setError('');
    try {
      await api.updateUserRole(id, role);
      await load();
    } catch (err) {
      setError(err.message);
    }
  };

  const handleDelete = async (id) => {
    try {
      await api.deleteUser(id);
      await load();
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div>
      <h2 className="h4 mb-3">User Management</h2>
      {error && <div className="alert alert-danger">{error}</div>}

      <div className="card mb-4">
        <div className="card-header fw-semibold">Create User</div>
        <div className="card-body">
          <form onSubmit={handleCreate} className="row g-3">
            <div className="col-md-4">
              <label className="form-label">Full Name</label>
              <input className="form-control" value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} required />
            </div>
            <div className="col-md-4">
              <label className="form-label">Email</label>
              <input type="email" className="form-control" value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} required />
            </div>
            <div className="col-md-4">
              <label className="form-label">Password</label>
              <input type="password" className="form-control" value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} required />
            </div>
            <div className="col-md-4">
              <label className="form-label">Role</label>
              <select className="form-select" value={form.role} onChange={(e) => setForm({ ...form, role: e.target.value })}>
                <option value="Mechanic">Mechanic</option>
                <option value="Customer">Customer</option>
                <option value="ServiceAdmin">ServiceAdmin</option>
              </select>
            </div>
            <div className="col-md-4">
              <label className="form-label">Specialization</label>
              <input className="form-control" value={form.specialization} onChange={(e) => setForm({ ...form, specialization: e.target.value })} />
            </div>
            <div className="col-md-4 d-flex align-items-end">
              <button className="btn btn-primary w-100">Create User</button>
            </div>
          </form>
        </div>
      </div>

      <div className="card">
        <div className="table-responsive">
          <table className="table table-hover mb-0">
            <thead><tr><th>Name</th><th>Email</th><th>Roles</th><th /></tr></thead>
            <tbody>
              {users.map((u) => (
                <tr key={u.id}>
                  <td>{u.fullName}</td>
                  <td>{u.email}</td>
                  <td>
                    <select
                      className="form-select form-select-sm"
                      style={{ width: 150 }}
                      value={u.roles[0] || 'Customer'}
                      onChange={(e) => handleRoleChange(u.id, e.target.value)}
                    >
                      <option value="Customer">Customer</option>
                      <option value="Mechanic">Mechanic</option>
                      <option value="ServiceAdmin">ServiceAdmin</option>
                    </select>
                  </td>
                  <td className="text-end">
                    <button className="btn btn-sm btn-outline-danger" onClick={() => handleDelete(u.id)}>Delete</button>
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
