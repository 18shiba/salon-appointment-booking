# Backlog

Work on **one ticket at a time**, in order unless agreed otherwise. Each ticket starts with a plan that the user approves (see `CLAUDE.md`).

Status values: `Todo`, `In progress`, `Done`.

| # | Ticket | Area | Status |
|---|---|---|---|
| T01 | Repo foundation docs and git setup | Repo | Done |
| T02 | Docker Compose for SQL Server and RabbitMQ | Infra | Done |
| T03 | Root solution and shared build settings | Backend | Done |
| T04 | Catalog service skeleton | Catalog | Done |
| T05 | Catalog domain, EF model, initial migration, seed data | Catalog | Done |
| T06 | Catalog read endpoints | Catalog | Done |
| T06a | Swagger UI for the Catalog API (Development only) | Catalog | Done |
| T07 | Catalog admin write endpoints | Catalog | Done |
| T08 | Booking service skeleton and settings | Booking | Done |
| T09 | Working hours and time off | Booking | Done |
| T10 | Typed Catalog client in Booking | Booking | Done |
| T11 | Slot calculator (domain logic) | Booking | Done |
| T12 | Availability endpoint | Booking | Done |
| T13 | Create appointment with double-booking protection | Booking | In progress |
| T14 | Look up, cancel, admin day view | Booking | Todo |
| T15 | Shared event contracts | Messaging | Todo |
| T16 | Outbox and RabbitMQ publisher in Booking | Messaging | Todo |
| T17 | Notification Worker skeleton and database | Notification | Todo |
| T18 | Idempotent consumer and mock sender | Notification | Todo |
| T19 | Angular workspace and CORS | Frontend (+ API CORS) | Todo |
| T20 | Catalog feature (browse) | Frontend | Todo |
| T21 | Booking flow | Frontend | Todo |
| T22 | Manage booking (look up, cancel) | Frontend | Todo |
| T23 | Admin: schedules and day view | Frontend | Todo |
| T24 | Admin: services and staff CRUD | Frontend | Todo |
| T25 | README run guide and end-to-end smoke test | Docs | Todo |

---

## Foundation

### T01: Repo foundation docs and git setup
- **Done so far:** `CLAUDE.md`, `README.md`, `docs/product-brief.md`, `docs/architecture.md`, `docs/backlog.md`.
- **Remaining:** `.gitignore` (.NET, Angular, `.env`), `git init`, first commit.
- **Acceptance:** the docs reflect the approved plan; `git status` is clean after the first commit; no secrets are committed.

### T02: Docker Compose for SQL Server and RabbitMQ
- `docker-compose.yml` with SQL Server and RabbitMQ (with the management UI); credentials come from `.env` (gitignored), and a `.env.example` is committed.
- **Acceptance:** `docker compose up -d` starts both; the RabbitMQ UI is reachable; SQL Server accepts a connection.

### T03: Root solution and shared build settings
- A root `.sln` (or `.slnx`), `Directory.Build.props` (nullable on, implicit usings, warnings as errors), and `Directory.Packages.props` (central package management).
- **Acceptance:** `dotnet build` succeeds.

## Catalog API

### T04: Catalog service skeleton
- Projects `Catalog.Api`, `Catalog.Application`, `Catalog.Domain`, `Catalog.Infrastructure`, and `tests/Catalog.Tests`; ProblemDetails, a health check, and OpenAPI.
- Decide the integration test infrastructure (Testcontainers or LocalDB).
- **Acceptance:** `/health` returns 200; `dotnet test` runs at least one passing test.

### T05: Catalog domain, EF model, initial migration, seed data
- `Service`, `Staff`, and `StaffService` entities; `IEntityTypeConfiguration` classes; `CatalogDbContext`; migration `InitialCatalog`; fictional seed data through `HasData`.
- **Acceptance:** the migration is generated (applied locally only with the user's approval); unit tests cover the duration rule (multiple of 30, > 0) and the price rule (≥ 0).

### T06: Catalog read endpoints
- `GET /api/services`, `GET /api/services/{id}`, `GET /api/staff?serviceId=`, `GET /api/staff/{id}`, returning DTOs.
- **Acceptance:** integration tests cover the list, the filter, and 404.

### T07: Catalog admin write endpoints
- Create, update, and deactivate for services and staff; `PUT /api/staff/{id}/services`; request validation.
- **Acceptance:** 400 and 404 return ProblemDetails; tests pass.

## Booking API

### T08: Booking service skeleton and settings
- The same four-project layout plus `tests/Booking.Tests`; options for `Salon:TimeZone`, `Booking:HorizonDays`, and `Booking:CancellationCutoffMinutes`, validated on startup. Choose the default time zone.
- **Acceptance:** `/health` returns 200; invalid settings make startup fail.

### T09: Working hours and time off
- `WorkingHours` and `TimeOff` entities; migration `AddStaffSchedules`; endpoints for both.
- **Acceptance:** start ≥ end, times off a slot boundary, and overlapping time off are rejected; tests pass.

### T10: Typed Catalog client in Booking
- A `CatalogClient` (get a service; get a staff member with service IDs; list staff by service) with a resilience handler and the base URL from config.
- **Acceptance:** unit tests with a stubbed `HttpMessageHandler` cover success, 404, and failure (503 mapping).

### T11: Slot calculator (domain logic)
- A pure function: working hours + time off + busy slots + duration + date + time zone + "now" + horizon → available starts.
- **Acceptance:** unit tests cover the end-of-day fit, time-off overlap, busy slots, the past and the horizon, and a DST transition day.

### T12: Availability endpoint
- `GET /api/availability?serviceId=&date=&staffId=`, for one staff member or any qualified staff.
- **Acceptance:** integration test with seeded schedules; an inactive service or staff member gives 404/422.

### T13: Create appointment with double-booking protection
- `Appointment` and `AppointmentSlot` entities; migration `AddAppointments` (unique index on `StaffId, SlotStartUtc`); `POST /api/appointments`; reference generator; snapshot fields.
- **Acceptance:** two parallel requests for the same slot give one 201 and one 409; each rule violation gives 422.

### T14: Look up, cancel, admin day view
- `GET /api/appointments/{reference}?email=`, `POST /api/appointments/{reference}/cancel`, `GET /api/appointments?staffId=&date=`.
- **Acceptance:** tests cover a wrong email (404), past the cutoff (409), a double cancel (409), and a freed slot showing in availability again.

## Messaging

### T15: Shared event contracts
- `src/Shared/Salon.Contracts` with `AppointmentBooked` and `AppointmentCancelled` records, plus routing key constants.
- **Acceptance:** builds; contains no domain logic.

### T16: Outbox and RabbitMQ publisher in Booking
- `OutboxMessage` entity; migration `AddOutbox`; outbox writes in the book and cancel transactions; a `BackgroundService` dispatcher with publisher confirms and retry/backoff; exchange declaration.
- **Acceptance:** a booking produces a message visible in RabbitMQ; with RabbitMQ stopped, messages stay pending and are sent after it restarts.

### T17: Notification Worker skeleton and database
- A `Notification.Worker` project, `NotificationDbContext`, `NotificationLog` and `ProcessedMessage`, migration `InitialNotification`, and `tests/Notification.Tests`.
- **Acceptance:** the worker starts and connects to RabbitMQ; the migration is generated.

### T18: Idempotent consumer and mock sender
- Queue and DLQ declaration and bindings; consume both events; inbox check; `IMockNotificationSender` (log plus DB row) for email and SMS; manual ack/nack.
- **Acceptance:** a duplicate message creates one log row; a poison message ends up in the DLQ after N attempts.

## Frontend

### T19: Angular workspace and CORS
- Scaffold `src/Web/salon-app` (Angular 22, standalone, strict); environment files with `catalogApiUrl` and `bookingApiUrl`; a basic shell and routes. **Cross-layer:** add a CORS policy for the dev origin to the Catalog and Booking APIs.
- **Acceptance:** `ng serve` loads the shell; `ng build` and `ng test` pass; both APIs are reachable from the browser.

### T20: Catalog feature (browse)
- The `catalog` feature: services list and staff list, through a `CatalogService` that wraps `HttpClient`.
- **Acceptance:** component and service tests pass.

### T21: Booking flow
- The `booking` feature: service → staff or "any" → date → slot picker → customer details → confirmation with the reference.
- **Acceptance:** the happy path works; a 409 shows "slot just taken" and refreshes the slots; tests pass.

### T22: Manage booking (look up, cancel)
- The `manage-booking` feature: a reference and email form, the booking details, and a cancel button.
- **Acceptance:** not-found and cutoff errors are shown clearly; tests pass.

### T23: Admin: schedules and day view
- The `admin` feature: weekly working hours editor, time-off list and form, and the day view per staff member.
- **Acceptance:** tests pass.

### T24: Admin: services and staff CRUD
- The `admin` feature: forms to create, edit, and deactivate services and staff, and to assign services to staff.
- **Acceptance:** validation errors from ProblemDetails are shown on the form; tests pass.

## Wrap-up

### T25: README run guide and end-to-end smoke test
- Run instructions, an architecture diagram, and a scripted smoke test: book → event → notification row → cancel → cancellation notification.
- **Acceptance:** a new clone can follow the README and see the full flow.

---

## Later (not scheduled)
- API gateway (YARP)
- Identity service and admin authentication
- Catalog → Booking events with a local read model
- Reminder notifications
- Rescheduling
- OpenTelemetry tracing across HTTP and RabbitMQ
