# Initial Plan: Requirements to Open Questions

> This is the original planning answer (sections 1–6), saved for later reading. The approved, maintained versions of this content are in `product-brief.md`, `architecture.md`, and `backlog.md`. If anything here differs from those files, those files win.

---

## 1. Requirements

### Functional
| # | Requirement |
|---|---|
| F1 | Customers can browse salon **services** (name, description, duration, price) and **staff**, including which services each staff member performs. |
| F2 | Every service lasts a **multiple of 30 minutes** (30, 60, 90…). |
| F3 | Admins set each staff member's **weekly working hours** (per weekday) and **time off** (date ranges). |
| F4 | Customers can see **available 30-minute start slots** for a service on a date, for one staff member or for "any staff". |
| F5 | Customers can **book** an appointment with their name, email and phone. No login is needed. They get a booking reference. |
| F6 | No double-booking: a staff member can never have overlapping active appointments, even when two people book at the same moment. |
| F7 | Customers can **look up and cancel** a booking with the reference plus their email, up to a cutoff (for example, 2 hours before the start). |
| F8 | Booking and cancelling each trigger a **mock notification** (email or SMS) that is logged and stored, not actually sent. |
| F9 | Admins can create and edit services and staff, and deactivate them rather than delete them. |
| F10 | Admins can see the appointments for a given staff member and day. |

### Business rules
- Slots start on :00 and :30 in the salon's local time zone (one configured time zone). Times are stored as UTC `datetimeoffset`.
- An appointment must fit entirely inside the staff member's working hours, must not overlap their time off, and must not be in the past. Bookings open up to N days ahead (configurable, default 60).
- The staff member must offer the service, and both the staff member and the service must be active.
- Each appointment stores a **snapshot** of the service name, duration and price at booking time, so later catalog edits don't change past bookings.

### Non-functional
- Three independent services, each with its own SQL Server database and no shared `DbContext`.
- Publishing events is reliable: a booking is never saved without its event being published eventually (transactional **outbox**).
- The notification consumer is idempotent: a message delivered twice produces one notification (**inbox** / processed-message table).
- ProblemDetails for all errors, validation at the API boundary, async calls with `CancellationToken` throughout.
- Local development runs SQL Server and RabbitMQ in Docker. Secrets live in User Secrets or environment variables.
- All seed data is fictional.
- **Out of scope for now:** gateway, authentication and roles, real email/SMS, payments, reminders, rescheduling (cancel and rebook instead).

---

## 2. Service boundaries and data ownership

The main design decision is that **Catalog owns *what* is offered and by *whom*, and Booking owns *when***. Staff schedules live in **Booking**, not Catalog. Availability is "working hours − time off − existing appointments". If all three are in one database, the double-booking check and the schedule check run in a single transaction, with no cross-service consistency problem.

| Service | Responsibility | Owns (database) | Doesn't own |
|---|---|---|---|
| **Catalog API** | Reference data for the salon | `Salon_Catalog`: `Service` (Id, Name, Description, DurationMinutes, Price `decimal(10,2)`, IsActive), `Staff` (Id, DisplayName, Bio, IsActive), `StaffService` (StaffId, ServiceId) | Schedules, appointments |
| **Booking API** | Schedules, availability, appointment lifecycle | `Salon_Booking`: `WorkingHours` (StaffId, DayOfWeek, Start, End), `TimeOff` (StaffId, StartUtc, EndUtc, Reason), `Appointment` (Id, Reference, StaffId, ServiceId, snapshot fields, Customer name/email/phone, StartUtc, EndUtc, Status, CancelledAtUtc, RowVersion), `AppointmentSlot` (AppointmentId, StaffId, SlotStartUtc), `OutboxMessage` | Service or staff definitions (it refers to them by ID only) |
| **Notification Worker** | Consumes booking events and sends mock notifications | `Salon_Notification`: `NotificationLog` (Id, AppointmentReference, Channel, Recipient, Template, Body, CreatedAtUtc), `ProcessedMessage` (MessageId) | Everything else; it never calls the other services |

**How double-booking is prevented:** each appointment writes one `AppointmentSlot` row per 30-minute block it occupies. A **unique index on `(StaffId, SlotStartUtc)`** guarantees that only one of two concurrent bookings for the same slot can be inserted. The loser gets a `409 Conflict`. Cancelling deletes the appointment's slot rows in the same transaction, which frees the slots.

**How Booking reads Catalog data (v1):** a typed `HttpClient` call to Catalog when a booking is created and when availability is computed, using the standard .NET resilience handler. This keeps v1 simple and maps cleanly onto the gateway later. A possible v2 is replacing this call with a local read model kept up to date by Catalog events, which removes the runtime dependency. This is listed as a later ticket, not built into v1.

---

## 3. API surface

**Catalog API**
```
GET    /api/services                    ?activeOnly=true
GET    /api/services/{id}
POST   /api/services                    (admin)
PUT    /api/services/{id}               (admin)
POST   /api/services/{id}/deactivate    (admin)
GET    /api/staff                       ?serviceId=
GET    /api/staff/{id}                  (includes service IDs)
POST   /api/staff                       (admin)
PUT    /api/staff/{id}                  (admin)
PUT    /api/staff/{id}/services         (admin; replaces the staff member's service list)
POST   /api/staff/{id}/deactivate       (admin)
```

**Booking API**
```
GET    /api/staff/{staffId}/working-hours
PUT    /api/staff/{staffId}/working-hours          (admin; replaces the weekly pattern)
GET    /api/staff/{staffId}/time-off?from=&to=
POST   /api/staff/{staffId}/time-off               (admin)
DELETE /api/staff/{staffId}/time-off/{id}          (admin)

GET    /api/availability?serviceId=&date=&staffId=   → [{ startUtc, staffId }]
POST   /api/appointments                             → 201 { reference, ... } | 409 slot taken | 422 rule violation
GET    /api/appointments/{reference}?email=          → appointment details (404 if the email doesn't match)
POST   /api/appointments/{reference}/cancel          body { email } → 200 | 409 past cutoff / already cancelled
GET    /api/appointments?staffId=&date=              (admin day view)
```

---

## 4. Event flow (RabbitMQ)

- **Exchange:** `salon.events` (topic, durable).
- **Routing keys:** `booking.appointment.booked`, `booking.appointment.cancelled`.
- **Queue:** `notification.booking-events`, bound to `booking.appointment.*`, with a dead-letter queue `notification.booking-events.dlq`.
- **Contracts:** live in a small `Salon.Contracts` project (event DTOs only, no logic).

Example event body:
```json
{
  "messageId": "guid", "occurredAtUtc": "...", "type": "AppointmentBooked",
  "appointmentId": "guid", "reference": "SAL-7K3Q9P",
  "staffId": "guid", "staffName": "Avery Lane",
  "serviceName": "Cut & Finish", "startUtc": "...", "endUtc": "...",
  "customerName": "Jordan Example", "customerEmail": "jordan@example.test"
}
```
The event carries everything the worker needs, so the worker never calls back into Booking.

**Booking a slot:**
```
Angular ──POST /appointments──▶ Booking API
                                 ├─ GET service/staff ──▶ Catalog API   (validate; take snapshot)
                                 ├─ check working hours, time off, horizon, past
                                 └─ one DB transaction:
                                      INSERT Appointment
                                      INSERT AppointmentSlot × n   (unique index → 409 on conflict)
                                      INSERT OutboxMessage (AppointmentBooked)
         ◀── 201 { reference } ─┘
Outbox dispatcher (BackgroundService in Booking) ──publish──▶ salon.events
Notification Worker ◀── notification.booking-events
   ├─ already in ProcessedMessage? → ack and skip
   └─ one transaction: INSERT NotificationLog + ProcessedMessage → log "mock email" → ack
```
Cancelling follows the same path: `Status=Cancelled`, the slot rows are deleted, and an `AppointmentCancelled` message goes into the outbox, all in one transaction.

---

## 5. Implementation tickets

Each ticket is meant to be one small, reviewable change. Each one starts with a plan that needs approval before any code is written.

### Foundation
| # | Ticket | Done when |
|---|---|---|
| **T01** | Add a salon-specific `CLAUDE.md`, `.gitignore`, `README.md`, `git init` | The rules reflect the salon domain and the three services |
| **T02** | Add `docker-compose.yml` for SQL Server and RabbitMQ (management UI), with secrets in `.env` (gitignored) | `docker compose up` starts both and the RabbitMQ UI is reachable |
| **T03** | Root solution, `Directory.Build.props` (nullable, warnings as errors), central package management | `dotnet build` passes on an empty solution |

### Catalog API
| # | Ticket | Done when |
|---|---|---|
| **T04** | Catalog skeleton: Api, Application, Domain, Infrastructure and Tests projects; ProblemDetails; health check; OpenAPI | `/health` returns 200; one test passes |
| **T05** | Domain entities and EF configurations, migration `InitialCatalog`, fictional seed data (`HasData`) | Migration generated; domain rules unit-tested (duration is a multiple of 30, price ≥ 0) |
| **T06** | Read endpoints (services, staff, `?serviceId=` filter), returning DTOs | Integration tests cover the read endpoints |
| **T07** | Admin write endpoints, validation, deactivation, staff-to-service assignment | 400/404 cases return ProblemDetails; tests pass |

### Booking API
| # | Ticket | Done when |
|---|---|---|
| **T08** | Booking skeleton: same layout as Catalog, plus salon time zone and booking horizon settings | `/health` returns 200 |
| **T09** | `WorkingHours` and `TimeOff` entities, migration `AddStaffSchedules`, schedule endpoints | Overlapping or inverted ranges are rejected; tests pass |
| **T10** | Typed Catalog client with resilience handler and base URL from config | Unit tests against a stubbed handler pass |
| **T11** | **Slot calculator**: pure domain logic for slots from hours − time off − busy slots, handling the time zone and DST | Thorough unit tests, including edge cases (end-of-day fit, DST change) |
| **T12** | `GET /api/availability` endpoint, single staff member or any staff | Integration test with seeded schedule data |
| **T13** | `Appointment` and `AppointmentSlot` entities, migration `AddAppointments`, `POST /api/appointments` with the unique index | Concurrency test: two parallel bookings for one slot → one 201 and one 409 |
| **T14** | Lookup, cancel (cutoff rule) and admin day view | Tests cover the cutoff, a wrong email and a double cancel |

### Messaging
| # | Ticket | Done when |
|---|---|---|
| **T15** | `Salon.Contracts` project with the two event records | Builds; no domain logic in it |
| **T16** | Outbox table (migration `AddOutbox`), writes in the book and cancel transactions, dispatcher publishing to RabbitMQ | Event visible in the RabbitMQ UI after a booking; at-least-once delivery |
| **T17** | Notification Worker skeleton (Worker SDK): `Salon_Notification` DB, `NotificationLog` and `ProcessedMessage`, migration | Worker starts and connects |
| **T18** | Consumer: idempotent handling, mock email/SMS sender (logs plus DB row), DLQ after N failures | Duplicate message → one log row; a poison message ends up in the DLQ |

### Angular frontend
| # | Ticket | Done when |
|---|---|---|
| **T19** | Scaffold Angular 22 workspace (standalone, strict); environment files with both API base URLs; **CORS on both APIs** (touches backend and frontend, so it is flagged in that ticket's plan) | `ng serve` loads a shell and can reach both APIs |
| **T20** | `catalog` feature: services list, staff list (feature services wrap `HttpClient`) | Component and service tests pass |
| **T21** | `booking` feature: service → staff/any → date → slot picker → customer details → confirmation | Happy path and 409 "slot just taken" handled |
| **T22** | `manage-booking` feature: look up by reference and email, then cancel | Cutoff error shown clearly |
| **T23** | `admin` feature: staff working hours and time off editor, day view | Tests pass |
| **T24** | `admin` feature: service and staff CRUD | Tests pass |

### Wrap-up
| # | Ticket |
|---|---|
| **T25** | README: architecture diagram, run instructions, a scripted end-to-end smoke test (book → event → notification row) |

**Later, as separate tickets:** API gateway (YARP), authentication and admin role, Catalog → Booking events with a local read model, reminder notifications, rescheduling, observability (OpenTelemetry).

---

## 6. Open questions (as originally asked)

1. **Where staff schedules live:** they are in Booking (reasons in section 2). Agree, or move them to Catalog?
2. **Admin auth:** are the admin endpoints fine unauthenticated until the gateway and Identity work arrive?
3. **Messaging library:** raw `RabbitMQ.Client` (more code, nothing hidden) or a library such as MassTransit? MassTransit's newer major versions have moved to a commercial license, so check that before choosing it. The recommendation is raw `RabbitMQ.Client` with a hand-written outbox, because it shows more of your own work in a portfolio.
4. **Salon time zone and cancellation cutoff:** are a single configured time zone and a 2-hour cutoff OK?
5. **Testing infrastructure:** Testcontainers for SQL Server and RabbitMQ integration tests (needs Docker), or SQL Server LocalDB?

**Resolution after approval:** questions 1–4 were accepted as recommended: schedules in Booking, no admin auth in v1, raw `RabbitMQ.Client`, a single time zone with a 2-hour cutoff. The default time zone value is chosen in T08. Question 5 is still open and will be decided in T04.
