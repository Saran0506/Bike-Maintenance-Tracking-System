import React, { useEffect, useState } from 'react';
import { api } from '../api/client.js';

const emptyTask = () => ({ taskType: 'GeneralService', description: '', cost: 300, isCompleted: true });
const emptyPart = () => ({ partType: 'Battery', partName: '', quantity: 1, unitCost: 0, warrantyMonths: '' });

export default function MechanicJobsPage() {
  const [jobs, setJobs] = useState([]);
  const [activeJob, setActiveJob] = useState(null);
  const [laborCost, setLaborCost] = useState(500);
  const [odometerKm, setOdometerKm] = useState('');
  const [nextServiceDate, setNextServiceDate] = useState('');
  const [notes, setNotes] = useState('');
  const [tasks, setTasks] = useState([emptyTask()]);
  const [parts, setParts] = useState([]);
  const [error, setError] = useState('');
  const [success, setSuccess] = useState('');

  const loadJobs = async () => {
    try {
      setJobs(await api.getMyJobs('Assigned'));
    } catch (err) {
      setError(err.message);
    }
  };

  useEffect(() => { loadJobs(); }, []);

  const openJob = (job) => {
    setActiveJob(job);
    setTasks([{ taskType: 'GeneralService', description: job.serviceType, cost: 300, isCompleted: true }]);
    setParts([]);
    setLaborCost(500);
    setOdometerKm('');
    setNextServiceDate('');
    setNotes('');
    setError('');
    setSuccess('');
  };

  const updateTask = (idx, field, value) => {
    setTasks(tasks.map((t, i) => (i === idx ? { ...t, [field]: value } : t)));
  };

  const updatePart = (idx, field, value) => {
    setParts(parts.map((p, i) => (i === idx ? { ...p, [field]: value } : p)));
  };

  const handleComplete = async (e) => {
    e.preventDefault();
    if (!activeJob) return;
    setError('');
    setSuccess('');
    try {
      const record = await api.createServiceRecord({
        bookingId: activeJob.bookingId,
        bikeId: activeJob.bikeId,
        serviceDate: new Date().toISOString().slice(0, 10),
        nextServiceDate: nextServiceDate || null,
        odometerKm: odometerKm ? Number(odometerKm) : null,
        laborCost: Number(laborCost),
        notes,
        tasks: tasks.map((t) => ({
          taskType: t.taskType,
          description: t.description || activeJob.serviceType,
          cost: Number(t.cost),
          isCompleted: Boolean(t.isCompleted),
        })),
      });

      for (const p of parts) {
        if (!p.partName.trim()) continue;
        await api.addSparePart({
          serviceRecordId: record.serviceRecordId,
          partType: p.partType,
          partName: p.partName.trim(),
          quantity: Number(p.quantity),
          unitCost: Number(p.unitCost),
          warrantyMonths: p.warrantyMonths ? Number(p.warrantyMonths) : null,
        });
      }

      setActiveJob(null);
      setSuccess(`Service record #${record.serviceRecordId} submitted for Admin review.`);
      await loadJobs();
    } catch (err) {
      setError(err.message);
    }
  };

  return (
    <div>
      <h2 className="h4 mb-3">Mechanic Assigned Jobs</h2>
      {error && <div className="alert alert-danger">{error}</div>}
      {success && <div className="alert alert-success">{success}</div>}

      <div className="card mb-4">
        <div className="table-responsive">
          <table className="table table-hover mb-0">
            <thead><tr><th>Bike</th><th>Customer</th><th>Service</th><th>Date</th><th /></tr></thead>
            <tbody>
              {jobs.length === 0 ? (
                <tr><td colSpan="5" className="text-muted text-center py-3">No active assigned jobs.</td></tr>
              ) : jobs.map((j) => (
                <tr key={j.assignmentId}>
                  <td>{j.bikeNumber} ({j.bikeBrandModel})</td>
                  <td>{j.customerName}</td>
                  <td>{j.serviceType}</td>
                  <td>{j.bookingDate.slice(0, 10)}</td>
                  <td className="text-end">
                    <button className="btn btn-sm btn-primary" onClick={() => openJob(j)}>Log Service</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {activeJob && (
        <div className="card">
          <div className="card-header fw-semibold">Complete Service for {activeJob.bikeNumber}</div>
          <div className="card-body">
            <form onSubmit={handleComplete}>
              <div className="row g-3 mb-3">
                <div className="col-md-4">
                  <label className="form-label">Labor Cost</label>
                  <input type="number" className="form-control" value={laborCost} onChange={(e) => setLaborCost(e.target.value)} min="0" required />
                </div>
                <div className="col-md-4">
                  <label className="form-label">Odometer (km)</label>
                  <input type="number" className="form-control" value={odometerKm} onChange={(e) => setOdometerKm(e.target.value)} min="0" />
                </div>
                <div className="col-md-4">
                  <label className="form-label">Next Service Date</label>
                  <input type="date" className="form-control" value={nextServiceDate} onChange={(e) => setNextServiceDate(e.target.value)} />
                </div>
              </div>

              <div className="d-flex justify-content-between align-items-center mb-2">
                <h6 className="mb-0">Service Tasks</h6>
                <button type="button" className="btn btn-sm btn-outline-primary" onClick={() => setTasks([...tasks, emptyTask()])}>
                  + Add Task
                </button>
              </div>
              {tasks.map((t, idx) => (
                <div className="row g-2 mb-2 align-items-center" key={idx}>
                  <div className="col-md-3">
                    <select className="form-select form-select-sm" value={t.taskType} onChange={(e) => updateTask(idx, 'taskType', e.target.value)}>
                      <option value="OilChange">Oil Change</option>
                      <option value="BrakeService">Brake Service</option>
                      <option value="ChainLubrication">Chain Lubrication</option>
                      <option value="GeneralService">General Service</option>
                    </select>
                  </div>
                  <div className="col-md-5">
                    <input className="form-control form-control-sm" placeholder="Task description" value={t.description} onChange={(e) => updateTask(idx, 'description', e.target.value)} />
                  </div>
                  <div className="col-md-3">
                    <input type="number" className="form-control form-control-sm" placeholder="Cost" value={t.cost} onChange={(e) => updateTask(idx, 'cost', e.target.value)} min="0" required />
                  </div>
                  <div className="col-md-1 text-end">
                    {tasks.length > 1 && (
                      <button type="button" className="btn btn-sm btn-outline-danger" onClick={() => setTasks(tasks.filter((_, i) => i !== idx))}>
                        &times;
                      </button>
                    )}
                  </div>
                </div>
              ))}

              <div className="d-flex justify-content-between align-items-center mt-4 mb-2">
                <h6 className="mb-0">Replaced Spare Parts (Optional)</h6>
                <button type="button" className="btn btn-sm btn-outline-secondary" onClick={() => setParts([...parts, emptyPart()])}>
                  + Add Spare Part
                </button>
              </div>
              {parts.map((p, idx) => (
                <div className="row g-2 mb-2 align-items-center" key={idx}>
                  <div className="col-md-2">
                    <select className="form-select form-select-sm" value={p.partType} onChange={(e) => updatePart(idx, 'partType', e.target.value)}>
                      <option value="Battery">Battery</option>
                      <option value="Tyre">Tyre</option>
                      <option value="BrakePad">Brake Pad</option>
                      <option value="AirFilter">Air Filter</option>
                    </select>
                  </div>
                  <div className="col-md-3">
                    <input className="form-control form-control-sm" placeholder="Part name" value={p.partName} onChange={(e) => updatePart(idx, 'partName', e.target.value)} required />
                  </div>
                  <div className="col-md-2">
                    <input type="number" className="form-control form-control-sm" placeholder="Qty" value={p.quantity} onChange={(e) => updatePart(idx, 'quantity', e.target.value)} min="1" required />
                  </div>
                  <div className="col-md-2">
                    <input type="number" className="form-control form-control-sm" placeholder="Unit Cost" value={p.unitCost} onChange={(e) => updatePart(idx, 'unitCost', e.target.value)} min="0" required />
                  </div>
                  <div className="col-md-2">
                    <input type="number" className="form-control form-control-sm" placeholder="Warranty (mo)" value={p.warrantyMonths} onChange={(e) => updatePart(idx, 'warrantyMonths', e.target.value)} min="1" />
                  </div>
                  <div className="col-md-1 text-end">
                    <button type="button" className="btn btn-sm btn-outline-danger" onClick={() => setParts(parts.filter((_, i) => i !== idx))}>
                      &times;
                    </button>
                  </div>
                </div>
              ))}

              <div className="mt-3 mb-3">
                <label className="form-label">Mechanic Notes</label>
                <input className="form-control" value={notes} onChange={(e) => setNotes(e.target.value)} />
              </div>
              <div className="d-flex gap-2">
                <button className="btn btn-success">Submit & Complete</button>
                <button type="button" className="btn btn-secondary" onClick={() => setActiveJob(null)}>Cancel</button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
