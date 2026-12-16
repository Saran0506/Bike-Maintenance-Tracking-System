# Tech Stack & Module Implementation Guide (CV Reference)

All backend modules reside in the `BikeMaintenance/` single Web API project (`namespace BikeMaintenance`).

---

## 1. Tech Stack → Exact Module & File Mapping

| Technology / Pattern | Where Used (Module) | Exact Files & Implementation Details |
| --- | --- | --- |
| **ASP.NET Core Identity** | Module 1 (Authentication & Users) | `Models/ApplicationUser.cs`, `Data/AppDbContext.cs`, `Data/DbInitializer.cs`, `Controllers/AuthController.cs`, `Controllers/UsersController.cs` — Custom `ApplicationUser` (`FullName`, `Specialization`), mapped to `Users`, `Roles`, `UserRoles` tables; seeds `Customer`, `Mechanic`, `ServiceAdmin` roles and default admin. |
| **JWT Bearer Authentication & Claims** | Module 1 (Authentication) & Cross-Cutting | `Services/JwtTokenService.cs`, `Program.cs` — Signs HMAC-SHA256 JWTs embedding `Sub`, `Email`, `NameIdentifier`, `Name`, and `Role` claims; enforced via `[Authorize(Roles = ...)]` across all controllers. |
| **Entity Framework Core & Code-First Migrations** | All Backend Modules (1–10) | `Data/AppDbContext.cs`, `Migrations/` — SQLite provider with fluent entity configurations, decimal precision (`decimal(18,2)`), enum-to-string conversions, unique indexes (`BikeNumber`, `BookingId`), and cascade/restrict delete rules. |
| **Repository Pattern** | Module 2 (Bike Management) | `Repositories/IBikeRepository.cs`, `Repositories/BikeRepository.cs`, `Controllers/BikesController.cs` — Abstracts `Bike` CRUD, normalized `BikeNumber` uniqueness checks, and soft-delete history checks (`HasHistoryAsync`). |
| **FluentValidation** | Modules 1–5 (Auth, Bikes, Bookings, Assignments, Service Records) | `Validators/AuthValidators.cs`, `Validators/BikeValidators.cs`, `Validators/BookingValidators.cs`, `Validators/AssignmentValidators.cs`, `Validators/ServiceRecordValidators.cs` — Auto-validates DTOs (password complexity, purchase/expiry date ordering, future booking dates, nested task lists). |
| **Global Exception Handling Middleware** | Cross-Cutting | `Middleware/ExceptionHandlingMiddleware.cs`, `Program.cs` — Catches unhandled exceptions and returns standardized RFC 7807 `ProblemDetails` JSON responses. |
| **State Machine & Approval Workflow** | Modules 3, 4, 5 (Bookings → Assignments → Review) | `Models/ServiceBooking.cs`, `Controllers/BookingsController.cs`, `Controllers/AssignmentsController.cs`, `Controllers/ServiceRecordsController.cs` — Enforces `Pending → Approved → Assigned → PendingReview → Completed` (plus `Cancelled` / `Rejected` and Admin revision loop `PendingReview → Assigned`). |
| **Automated Expense Sync & Aggregation** | Modules 5, 6, 7 (Service Records, Spare Parts, Expenses) | `Services/ExpenseService.cs`, `Controllers/ExpensesController.cs` — Automatically recalculates `ServiceCost` (labor + tasks) and `PartsCost` (`Quantity * UnitCost`) whenever records or parts change, exposing monthly and yearly breakdowns. |
| **`BackgroundService` (`IHostedService`)** | Module 8 (Reminder Engine) | `Services/ReminderBackgroundService.cs`, `Services/ReminderEvaluator.cs` — Periodic hosted service (6-hour interval) evaluating `NextServiceDate`, `InsuranceExpiryDate`, `RcExpiryDate`, and `Battery` warranty windows. |
| **In-App Notification System & Deduplication** | Modules 3, 4, 5, 8, 9 | `Services/NotificationService.cs`, `Controllers/NotificationsController.cs` — Event-driven workflow alerts + scheduled reminders with `ReminderKey` deduplication and extensible `NotificationChannel` (`InApp`, future `Email`). |
| **Swagger / OpenAPI** | API Documentation & Testing | `Program.cs` — Configured with `OpenApiSecurityScheme` (`Bearer` JWT) for interactive endpoint testing. |
| **React 19 + React Router 7 + Bootstrap 5** | Module 10 (Frontend UI & Dashboards) | `frontend/src/api/client.js`, `frontend/src/context/AuthContext.jsx`, `frontend/src/components/Navbar.jsx`, `frontend/src/pages/*` — Role-based SPA with Vite `/api` proxy, protected routes, live unread notification badge, and responsive Bootstrap 5 UI. |

---

## 2. Module-by-Module Functional Summary

1. **Authentication & User Management**: Customer self-registration, JWT login, profile management (`GET/PUT /api/auth/profile`), and Admin user/role management (`GET/POST/PUT/DELETE /api/users`).
2. **Bike Management**: Customer-only bike CRUD with `InsuranceExpiryDate` and `RcExpiryDate` status computation (`Valid`, `ExpiringSoon`, `Expired`) and soft-delete when service history exists.
3. **Service Booking**: Customer booking requests with duplicate-slot prevention (`409 Conflict`), Customer cancellation, and Admin approval/rejection.
4. **Mechanic Assignment**: Admin assigns or reassigns approved bookings to Mechanics and exposes a dedicated `GET /api/assignments/my-jobs` queue.
5. **Service Record**: Mechanics log multiple tasks (`OilChange`, `BrakeService`, `ChainLubrication`, `GeneralService`), odometer, and next service date; transitions booking to `PendingReview` until Admin reviews & shares (`Completed`) or requests revision (`Assigned`).
6. **Spare Parts Tracking**: Tracks replaced parts (`Battery`, `Tyre`, `BrakePad`, `AirFilter`) with quantity, unit cost, and warranty months.
7. **Expense Management**: Auto-synced itemized expenses with bike/year filters and monthly/yearly aggregations (visible to Customers only after Admin review).
8. **Reminder Engine**: Background scheduler generating deduplicated alerts for service due dates, insurance/RC expiries, and battery replacement.
9. **Notifications**: Real-time in-app alerts for workflow events and reminders with unread count tracking and mark-as-read actions.
10. **Role Dashboards**: Dedicated summary endpoints (`GET /api/dashboard/{customer|mechanic|admin}`) and React dashboard views.

---

## 3. CV / Resume Ready Highlights

### Project Title
**Bike Maintenance Tracking System** *(ASP.NET Core Web API, EF Core, JWT, React, Bootstrap)*

### Resume Bullet Points (Copy-Paste Ready)
- **Architected and built a full-stack Bike Maintenance Tracking System** using **ASP.NET Core Web API**, **Entity Framework Core (SQLite)**, and **React 19 + Bootstrap 5** with role-based access control (`Customer`, `Mechanic`, `ServiceAdmin`).
- **Implemented secure authentication and authorization** using **ASP.NET Core Identity** and **JWT Bearer tokens** with role/claim policies, **FluentValidation** DTO validators, and global `ProblemDetails` exception handling middleware.
- **Designed an end-to-end service workflow state machine** (`Pending → Approved → Assigned → PendingReview → Completed`) featuring duplicate-booking prevention, mechanic reassignment, and an Admin quality-review gate before sharing service records and expenses with customers.
- **Developed an automated cost & expense engine** (`ExpenseService`) synchronizing labor, service tasks, and spare-part replacement costs into monthly and yearly financial breakdowns.
- **Built a background `IHostedService` Reminder Engine** (`ReminderBackgroundService`) with idempotent `ReminderKey` deduplication to trigger in-app alerts for upcoming service dates, insurance/RC expiries, and battery replacements.
