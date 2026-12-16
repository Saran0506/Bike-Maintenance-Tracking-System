import React, { useEffect, useState } from 'react';
import { api } from '../api/client.js';

export default function ExpensesPage() {
  const [summary, setSummary] = useState(null);
  const [expenses, setExpenses] = useState([]);
  const [bikes, setBikes] = useState([]);
  const [bikeId, setBikeId] = useState('');
  const [year, setYear] = useState('');
  const [error, setError] = useState('');

  const load = async () => {
    setError('');
    try {
      const params = {};
      if (bikeId) params.bikeId = bikeId;
      if (year) params.year = year;
      const [s, e] = await Promise.all([api.getExpenseSummary(params), api.getExpenses(params)]);
      setSummary(s);
      setExpenses(e);
    } catch (err) {
      setError(err.message);
    }
  };

  useEffect(() => {
    api.getBikes().then(setBikes).catch(() => {});
  }, []);

  useEffect(() => {
    load();
  }, [bikeId, year]);

  return (
    <div>
      <div className="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <h2 className="h4 mb-0">Expense Management</h2>
        <div className="d-flex gap-2">
          <select className="form-select form-select-sm" value={bikeId} onChange={(e) => setBikeId(e.target.value)}>
            <option value="">All Bikes</option>
            {bikes.map((b) => <option key={b.bikeId} value={b.bikeId}>{b.bikeNumber}</option>)}
          </select>
          <input
            type="number"
            className="form-control form-control-sm"
            placeholder="Year (e.g. 2026)"
            style={{ width: 130 }}
            value={year}
            onChange={(e) => setYear(e.target.value)}
          />
        </div>
      </div>
      {error && <div className="alert alert-danger">{error}</div>}

      {summary && (
        <>
          <div className="row g-3 mb-4">
            <div className="col-md-4">
              <div className="card"><div className="card-body">
                <div className="text-muted small">Service Cost</div>
                <div className="h4 mb-0">{summary.totalServiceCost}</div>
              </div></div>
            </div>
            <div className="col-md-4">
              <div className="card"><div className="card-body">
                <div className="text-muted small">Parts Cost</div>
                <div className="h4 mb-0">{summary.totalPartsCost}</div>
              </div></div>
            </div>
            <div className="col-md-4">
              <div className="card border-primary"><div className="card-body">
                <div className="text-muted small">Grand Total</div>
                <div className="h4 mb-0 text-primary">{summary.grandTotal}</div>
              </div></div>
            </div>
          </div>

          <div className="row g-4 mb-4">
            <div className="col-lg-6">
              <div className="card">
                <div className="card-header fw-semibold">Monthly Breakdown</div>
                <div className="table-responsive">
                  <table className="table table-sm mb-0">
                    <thead><tr><th>Year-Month</th><th>Service</th><th>Parts</th><th>Total</th></tr></thead>
                    <tbody>
                      {summary.monthlyBreakdown.length === 0 ? (
                        <tr><td colSpan="4" className="text-muted text-center py-3">No monthly data.</td></tr>
                      ) : summary.monthlyBreakdown.map((m) => (
                        <tr key={`${m.year}-${m.month}`}>
                          <td>{m.year}-{String(m.month).padStart(2, '0')}</td>
                          <td>{m.serviceCost}</td>
                          <td>{m.partsCost}</td>
                          <td className="fw-semibold">{m.totalCost}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>
            </div>

            <div className="col-lg-6">
              <div className="card">
                <div className="card-header fw-semibold">Yearly Breakdown</div>
                <div className="table-responsive">
                  <table className="table table-sm mb-0">
                    <thead><tr><th>Year</th><th>Service</th><th>Parts</th><th>Total</th></tr></thead>
                    <tbody>
                      {summary.yearlyBreakdown.length === 0 ? (
                        <tr><td colSpan="4" className="text-muted text-center py-3">No yearly data.</td></tr>
                      ) : summary.yearlyBreakdown.map((y) => (
                        <tr key={y.year}>
                          <td>{y.year}</td>
                          <td>{y.serviceCost}</td>
                          <td>{y.partsCost}</td>
                          <td className="fw-semibold">{y.totalCost}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </div>
            </div>
          </div>
        </>
      )}

      <div className="card">
        <div className="card-header fw-semibold">Itemized Expenses</div>
        <div className="table-responsive">
          <table className="table table-hover mb-0">
            <thead>
              <tr><th>Date</th><th>Bike</th><th>Service Cost</th><th>Parts Cost</th><th>Total</th></tr>
            </thead>
            <tbody>
              {expenses.length === 0 ? (
                <tr><td colSpan="5" className="text-muted text-center py-3">No expenses recorded.</td></tr>
              ) : expenses.map((e) => (
                <tr key={e.expenseId}>
                  <td>{e.expenseDate.slice(0, 10)}</td>
                  <td>{e.bikeNumber} ({e.bikeBrandModel})</td>
                  <td>{e.serviceCost}</td>
                  <td>{e.partsCost}</td>
                  <td className="fw-semibold">{e.totalCost}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  );
}
