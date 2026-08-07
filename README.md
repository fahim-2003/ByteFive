# Event & Parking Reservation System
### FINAL DELIVERY — All 9 Modules Complete (per BRD v1.3)

Built per the BRD (v1.3), following the suggested build order: Customer Management and
Auth/Email-Verification/Password-Reset are shipped together since login and booking both
depend on a verified, active account.

## Tech Stack
- ASP.NET Core 8 Web API
- SQL Server + raw ADO.NET (Microsoft.Data.SqlClient) — no ORM, parameterized queries only
- BCrypt.Net-Next for password hashing
- JWT Bearer authentication
- Vanilla HTML/CSS/JS frontend (Fetch API)

## What's included

**Backend** (`/src`)
- `Controllers/CustomersController.cs` — register, get/update profile, admin search, deactivate/reactivate
- `Controllers/AuthController.cs` — login, verify-email, resend-verification, forgot/reset-password
- `Services/CustomerService.cs`, `Services/AuthService.cs` — business rules
- `Repositories/CustomerRepository.cs` — all SQL, fully parameterized
- `Helpers/SecurityHelpers.cs` — BCrypt hashing, secure random token generation (SHA-256 hashed at rest), JWT issuing
- `Middleware/ExceptionMiddleware.cs` — converts `ServiceException` into correct HTTP status + JSON body
- `Services/IEmailService.cs` — `ConsoleEmailService` logs verification/reset links to the console so you can test
  without real SMTP. Swap in your own `IEmailService` implementation for production.

**Database** (`/database`)
- `01_Schema.sql` — full schema for all 9 modules (so later deliveries don't require another migration)
- `02_Seed.sql` — category seed data + instructions for creating your first Admin account

**Frontend** (`/frontend/pages`)
- `register.html`, `login.html`, `verify-email.html`, `resend-verification.html`,
  `forgot-password.html`, `reset-password.html`, `profile.html`

## Business rules implemented (traceable to BRD Section 6)
| # | Rule | Where |
|---|------|-------|
| 14 | Customer with active future bookings can't be deactivated | `CustomerService.DeactivateAsync` |
| 17 | Can't log in until email verified | `AuthService.LoginAsync` |
| — | Deactivated account can't log in | `AuthService.LoginAsync` |
| 18 | Password reset only with valid, unexpired, single-use token | `AuthService.ResetPasswordAsync` |
| — | Forgot-password always returns generic success (no email enumeration) | `AuthService.ForgotPasswordAsync` |
| — | Resending verification invalidates the previous token | `AuthService.ResendVerificationAsync` (overwrites) |
| — | Email unique across customers | DB `UNIQUE` constraint + repository check on register |

## Run it

1. Update `src/appsettings.json`:
   - `ConnectionStrings:DefaultConnection` → your SQL Server instance
   - `Jwt:Key` → a long random secret (32+ chars)
2. Run the SQL scripts in order: `01_Schema.sql`, then `02_Seed.sql`
3. From `/src`: `dotnet restore && dotnet run`
4. Open `https://localhost:7070/swagger` to test endpoints
5. Open `frontend/pages/login.html` (e.g. via VS Code Live Server) — update `API_BASE_URL` in
   `frontend/js/api.js` if your port differs
6. Register a customer → check console output for the verification link → visit it → log in

## Module 2 — Venue & Category Management
- `Controllers/VenuesController.cs`, `Controllers/CategoriesController.cs`
- `Services/VenueService.cs`, `Repositories/VenueRepository.cs`
- Rules: venue can't be deleted with upcoming events; category can't be deleted while in use;
  `GET /api/venues/available` checks overlap for a given date/time window
- Frontend: `manage-venues.html`, `manage-categories.html` (admin only)

## Module 3 — Event Management
- `Controllers/EventsController.cs`, `Services/EventService.cs`, `Repositories/EventRepository.cs`
- Rules enforced in `EventService`:
  - Event Capacity must not exceed the venue's Capacity
  - Capacity cannot drop below already-booked seats (on update)
  - Two events cannot overlap at the same venue (checked on create/update, exclude self on update)
  - Filterable by name, date, venue, category
- Frontend: `manage-events.html` (admin), `browse-events.html` (customer-facing, with filters)

## Module 4 — Seat Reservation
- `Controllers/SeatsController.cs`, `Services/SeatService.cs`, `Repositories/SeatRepository.cs`
- Rule: generated seat count must exactly equal the event's `Capacity` (rejected otherwise)
- Rule: a seat with an active booking cannot be deleted
- Bulk insert wrapped in a SQL transaction
- Frontend: `admin-generate-seatmap.html` (row/count/type builder with live preview),
  `select-seats.html` (customer clickable grid, part of the combined seat+parking selector)

## Module 5 — Parking Reservation
- `Controllers/ParkingSlotsController.cs`, `Services/ParkingService.cs`, `Repositories/ParkingSlotRepository.cs`
- Rule: parking is optional — selecting a slot is never required to proceed
- Rule: a slot with an active reservation cannot be deleted
- Frontend: `admin-generate-parking.html` (zone/count builder with live preview),
  parking grid embedded in `select-seats.html`

## Combined customer flow
`browse-events.html` → **Select Seats** button → `select-seats.html` (click seats + optional
parking slot, running total shown in a sticky summary bar) → selection saved to
`sessionStorage` as `bookingDraft` → **Continue to Booking** button links to `checkout.html`
(built in the next delivery, Module 6).

## Module 6 — Booking Management
- `Repositories/BookingRepository.cs` — the core transactional logic:
  - `CreateWithHoldAsync`: locks seats/slot with `UPDLOCK, ROWLOCK`, verifies availability, inserts
    Booking (Pending) + BookingSeats + ParkingReservation, sets seats/slot to `Held`, all in one transaction
  - `ExpirePendingBookingsAsync`: called every minute by the background service; re-locks each
    booking row before releasing, so it can't double-release if payment lands at the same instant
  - `ConfirmAfterPaymentAsync`: flips seats to `Booked`, slot to `Reserved`, booking to `Confirmed`
- `BackgroundServices/BookingExpiryBackgroundService.cs` — hosted service, runs every 60s
- Rules enforced: booking needs ≥1 seat; parking optional; hold period configurable via
  `appsettings.json → BookingSettings:HoldMinutes` (default 15)
- Frontend: `checkout.html` (creates booking, live hold countdown, cancel), `my-bookings.html`
  (history, resume payment, cancel)

## Module 7 — Payment Processing (Simulation)
- `Controllers/PaymentsController.cs`, `Services/PaymentService.cs`, `Repositories/PaymentRepository.cs`
- Rules: booking can't be Confirmed until paid; can't pay an Expired/Cancelled booking; can't pay twice
  (service check + DB `UNIQUE` constraint on `Payments.BookingId`)
- `POST /api/bookings/{id}/payment` is the simulated "Pay Now" — no real gateway
- Payment success triggers `BookingRepository.ConfirmAfterPaymentAsync` in the same call

## Module 8 — Notifications
- `Controllers/NotificationsController.cs`, `Services/NotificationService.cs`, `Repositories/NotificationRepository.cs`
- **No public "create notification" endpoint** — `NotificationService.CreateAsync` is called
  internally by `BookingService` (hold created, cancelled), `PaymentService` (payment confirmed),
  and `EventService` (event details changed → notifies every customer with an active booking)
- `GET /api/notifications/customer/{id}` scoped so a customer only ever sees their own
- Frontend: `notifications.html` (unread highlighting, click-to-mark-read)

## Dashboards (BRD Section 5)
- `Controllers/DashboardController.cs`, `Services/DashboardService.cs`, `Repositories/DashboardRepository.cs`
- Customer dashboard composes data from Booking/Payment/Notification services already built —
  no new business logic, just aggregation
- Admin dashboard runs one aggregate SQL query (`DashboardRepository.GetAdminCountsAsync`) covering
  total events, bookings, available seats, occupied parking, revenue, customers
- Frontend: `dashboard.html` (customer), `admin-dashboard.html` (admin)

## All 9 Modules — Traceability
| Module | Backend | Frontend |
|---|---|---|
| 1. Customer Management | `CustomersController/Service/Repository` | `register.html`, `profile.html` |
| 2. Venue & Category | `VenuesController`, `CategoriesController` | `manage-venues.html`, `manage-categories.html` |
| 3. Event Management | `EventsController/Service/Repository` | `manage-events.html`, `browse-events.html` |
| 4. Seat Reservation | `SeatsController/Service/Repository` | `admin-generate-seatmap.html`, `select-seats.html` |
| 5. Parking Reservation | `ParkingSlotsController/Service/Repository` | `admin-generate-parking.html`, `select-seats.html` |
| 6. Booking Management | `BookingsController/Service/Repository` + `BookingExpiryBackgroundService` | `checkout.html`, `my-bookings.html` |
| 7. Payment Processing | `PaymentsController/Service/Repository` | `checkout.html` (Pay Now) |
| 8. Notifications | `NotificationsController/Service/Repository` | `notifications.html` |
| 9. Auth & Account Security | `AuthController/Service` | `login.html`, `verify-email.html`, `forgot/reset-password.html` |
| Dashboards | `DashboardController/Service/Repository` | `dashboard.html`, `admin-dashboard.html` |

## Full end-to-end test flow
1. Register → verify email (console link) → log in
2. Admin: promote self to Admin via SQL, create Venue → Category → Event
3. Admin: generate seat map (must equal event Capacity) + parking layout
4. Customer: browse events → select seats + optional parking → checkout (15-min hold countdown)
5. Customer: Pay Now → booking Confirmed, seats Booked, parking Reserved, notification created
6. Check `dashboard.html` (customer) and `admin-dashboard.html` (admin) for live stats
7. Try letting a hold expire (or shorten `BookingSettings:HoldMinutes` in appsettings.json for
   testing) → confirm the background service releases seats back to Available within ~60s
