# Bike Maintenance Tracking System

A full-stack **Bike Maintenance Tracking System** built with **ASP.NET Core Web API**, **Entity Framework Core (SQLite)**, **JWT Authentication**, **FluentValidation**, and **React + Bootstrap 5**. It manages the complete vehicle maintenance lifecycle—from customer bike registration and service booking requests to admin approvals, mechanic job assignments, spare parts & expense tracking, and automated expiry/service reminders.

---

## Key Features

- **Role-Based Access Control (`Customer`, `Mechanic`, `ServiceAdmin`)** via ASP.NET Core Identity & JWT Bearer claims.
- **Bike Management (Customer)**: Register and manage bikes with `InsuranceExpiryDate` and `RcExpiryDate` status tracking (`Valid`, `ExpiringSoon`, `Expired`), plus soft-delete preservation when maintenance history exists.
- **Controlled Service Workflow**:
  - **Customer** requests a service booking (`Pending`, duplicate-slot protected, cancellable).
  - **Service Admin** reviews and approves (`Approved`) or rejects (`Rejected` with reason), then assigns (`Assigned`) or reassigns a **Mechanic**.
  - **Mechanic** logs multiple service tasks (`OilChange`, `BrakeService`, `ChainLubrication`, `GeneralService`), replaced spare parts (`Battery`, `Tyre`, `BrakePad`, `AirFilter`), odometer, and next service date (`PendingReview`).
  - **Service Admin** reviews completed work—either requesting revision (`Assigned`) or approving & sharing (`Completed`) with the Customer.
- **Expense Management**: Automatically calculates labor, task, and spare-parts costs with monthly and yearly breakdowns.
- **Automated Reminder Engine & In-App Notifications**: `BackgroundService` evaluates `NextService`, `Insurance`, `RcRenewal`, and `BatteryReplacement` windows with `ReminderKey` deduplication, alongside real-time workflow notifications.
- **Role-Specific Dashboards**: Tailored views for Customer, Mechanic, and Service Admin.

---

## Tech Stack

| Layer | Technology |
| --- | --- |
| **Backend** | ASP.NET Core Web API (`.NET 10`), C# |
| **ORM & Database** | Entity Framework Core, SQLite (development) |
| **Auth & Security** | ASP.NET Core Identity, JWT Bearer Authentication, Role & Claim Authorization |
| **Validation** | FluentValidation (`FluentValidation.AspNetCore`) |
| **Background Jobs** | `BackgroundService` (`IHostedService`) |
| **API Docs** | Swashbuckle / Swagger OpenAPI with JWT Bearer support |
| **Frontend** | React 19, React Router 7, Bootstrap 5, Vite |

---

## Project Structure

```text
BikeMaintenanceTracking/
├── BikeMaintenance/
│   ├── Controllers/        # Auth, Users, Bikes, Bookings, Assignments, ServiceRecords, SpareParts, Expenses, Notifications, Dashboard
│   ├── Data/               # AppDbContext & DbInitializer (roles + default admin seed)
│   ├── DTOs/               # Request/Response records
│   ├── Middleware/         # Global ExceptionHandlingMiddleware (ProblemDetails)
│   ├── Migrations/         # EF Core code-first migrations
│   ├── Models/             # Domain entities & status enums
│   ├── Repositories/       # IBikeRepository & BikeRepository
│   ├── Services/           # JwtTokenService, ExpenseService, NotificationService, ReminderEvaluator, ReminderBackgroundService
│   └── Validators/         # FluentValidation validators
└── frontend/
    └── src/
        ├── api/            # Fetch client with JWT injection
        ├── components/     # Role-aware Navbar with live unread badge
        ├── context/        # AuthContext
        └── pages/          # Dashboards, Bikes, Bookings, Mechanic Jobs, Service History, Expenses, Notifications, Profile, Admin Users
```

---

## Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) (v18+)

### 1. Run the Backend
```powershell
dotnet run --project BikeMaintenance
```
- On startup, `DbInitializer.SeedAsync` automatically runs pending EF Core migrations (`bikemaintenance.db` is created if absent) and seeds roles + the default Service Admin (`admin@bikemaintenance.local` / `Admin@123`).
- API runs at `http://localhost:5125`
- Swagger UI at `http://localhost:5125/swagger`

### 2. Run the Frontend
```powershell
cd frontend
npm install
npm run dev
```
- Frontend runs at `http://localhost:5173` and proxies `/api/*` to `http://localhost:5125`.

### 3. Live Demo / Production Deployment Notes
- Local `*.db` files are gitignored so test data is never committed; cloning and running the app automatically initializes a clean database via EF Core migrations and `DbInitializer`.
- For production/live demo hosting, override `Jwt:Key` via environment variables (`Jwt__Key`) and optionally switch `ConnectionStrings:DefaultConnection` to a managed database (e.g., PostgreSQL or Azure SQL).

---

## Documentation
For a detailed module-by-module mapping of where each technology and pattern is implemented (along with CV/resume highlights), see [TECH_STACK_AND_CV_GUIDE.md](file:///c:/Users/dlali/Downloads/BikeMaintenanceTracking/TECH_STACK_AND_CV_GUIDE.md).
