# Architecture: Salon Appointment Booking

## 1. Overview

Three backend services plus an Angular frontend. Each service owns its own SQL Server database. Booking publishes domain events to RabbitMQ, and the Notification Worker consumes them. There is no gateway yet; the Angular app calls the Catalog and Booking APIs directly (CORS).

```
Angular 22 ──HTTP──▶ Catalog API ──▶ Salon_Catalog
     │
     └──────HTTP──▶ Booking API ──▶ Salon_Booking
                       │  ▲
                       │  └── HTTP (typed client): validate service and staff
                       ▼
                 RabbitMQ: exchange "salon.events" (topic)
                       ▼
               Notification Worker ──▶ Salon_Notification
```

## 2. Service boundaries

The guiding split: **Catalog owns *what* is offered and *by whom*; Booking owns *when*.**

| Service | Responsibility | Talks to |
|---|---|---|
| **Catalog API** | Services, staff, staff ↔ service skills. Reference data that changes rarely. | Nobody (it is called by Booking and Angular) |
| **Booking API** | Working hours, time off, availability, the appointment lifecycle, the outbox | Catalog (HTTP), RabbitMQ (publish) |
| **Notification Worker** | Consumes booking events and writes mock notifications | RabbitMQ (consume) only |

### ADR-01: Staff schedules live in Booking
Availability = working hours − time off − existing appointments. Keeping all three in `Salon_Booking` means the schedule check and the double-booking check run in **one database transaction**, with no cross-service consistency problem. Catalog still owns the staff member's identity and skills.

### ADR-02: Booking reads Catalog over HTTP (v1)
Booking calls Catalog through a typed `HttpClient` with the standard .NET resilience handler (retry, timeout, circuit breaker) to validate the service and staff member and to read the duration and price. This keeps v1 simple. **Later option:** Catalog publishes `ServiceChanged` and `StaffChanged` events and Booking keeps a local read model, which removes the runtime dependency.

### ADR-03: Snapshot catalog data on the appointment
The appointment stores the service name, duration, price, and staff display name at booking time, so history doesn't change when the catalog is edited. It also lets events carry everything the worker needs.

### ADR-04: Database-enforced slot reservation
Each appointment inserts one `AppointmentSlot` row per 30-minute block, and a **unique index on `(StaffId, SlotStartUtc)`** rejects conflicting concurrent inserts. The API maps the unique-constraint violation to `409 Conflict`. Cancellation deletes the slot rows in the same transaction.

### ADR-05: Transactional outbox and idempotent consumer
Booking writes an `OutboxMessage` in the same transaction as the state change. A `BackgroundService` dispatcher publishes pending messages with publisher confirms and marks them sent, which gives at-least-once delivery. The worker records each `MessageId` in `ProcessedMessage` in the same transaction as the `NotificationLog` row, so duplicates are skipped.

### ADR-06: Messaging library
Use `RabbitMQ.Client` directly. The outbox and inbox are small and written by hand, which keeps the mechanics visible for the portfolio and avoids library licensing concerns.

## 3. Data ownership and model

### Catalog: `Salon_Catalog`
| Table | Columns (key ones) |
|---|---|
| `Services` | `Id` (guid), `Name` (100), `Description` (500), `DurationMinutes` (int, multiple of 30, > 0), `Price` decimal(10,2) ≥ 0, `IsActive` |
| `Staff` | `Id` (guid), `DisplayName` (100), `Bio` (500), `IsActive` |
| `StaffServices` | `StaffId`, `ServiceId` (composite PK) |

### Booking: `Salon_Booking`
| Table | Columns (key ones) |
|---|---|
| `WorkingHours` | `Id`, `StaffId`, `DayOfWeek`, `StartLocal` (time), `EndLocal` (time). Times are on a :00/:30 boundary and start < end; one row per staff member and day in v1 |
| `TimeOff` | `Id`, `StaffId`, `StartUtc`, `EndUtc` (datetimeoffset), `Reason` (200) |
| `Appointments` | `Id`, `Reference` (unique, e.g. `SAL-7K3Q9P`), `StaffId`, `StaffName`, `ServiceId`, `ServiceName`, `DurationMinutes`, `Price` decimal(10,2), `CustomerName`, `CustomerEmail`, `CustomerPhone`, `StartUtc`, `EndUtc`, `Status` (`Booked` / `Cancelled`), `CreatedAtUtc`, `CancelledAtUtc`, `RowVersion` |
| `AppointmentSlots` | `AppointmentId`, `StaffId`, `SlotStartUtc`, with a **unique (StaffId, SlotStartUtc)** index |
| `OutboxMessages` | `Id` (= MessageId), `Type`, `RoutingKey`, `Payload` (json), `OccurredAtUtc`, `SentAtUtc` (null until sent), `Attempts`, `LastError` |

### Notification: `Salon_Notification`
| Table | Columns (key ones) |
|---|---|
| `NotificationLogs` | `Id`, `MessageId`, `AppointmentReference`, `Channel` (`Email` / `Sms`), `Recipient`, `Template`, `Body`, `CreatedAtUtc` |
| `ProcessedMessages` | `MessageId` (PK), `ProcessedAtUtc` |

## 4. Time handling

- All instants are stored as UTC `datetimeoffset`.
- Working hours are stored as local `time` values and interpreted in the salon's configured time zone (`Salon:TimeZone`).
- The slot calculator converts the local day to UTC per slot, so daylight-saving changes are handled correctly. DST is covered by unit tests.
- Configuration: `Salon:TimeZone`, `Booking:HorizonDays` (default 60), `Booking:CancellationCutoffMinutes` (default 120).

## 5. API contracts

All errors are returned as ProblemDetails: 400 validation, 404 not found, 409 conflict, 422 business rule violation.

### Catalog API
| Method | Route | Notes |
|---|---|---|
| GET | `/api/services?activeOnly=true` | List services |
| GET | `/api/services/{id}` | |
| POST | `/api/services` | Admin. 201 + `Location`; 400 invalid body; 409 name already used (case-insensitive); 422 business rule (e.g. duration not a multiple of 30) |
| PUT | `/api/services/{id}` | Admin. 200; 400; 404; 409; 422 |
| POST | `/api/services/{id}/deactivate` | Admin. 204 (idempotent); 404 |
| GET | `/api/staff?serviceId=&activeOnly=true` | List staff with their `serviceIds`, optionally only those who perform a service. An unknown `serviceId` returns an empty list; a malformed one returns 400 |
| GET | `/api/staff/{id}` | Includes `serviceIds` (active services only) |
| POST | `/api/staff` | Admin. 201 + `Location`; 400 |
| PUT | `/api/staff/{id}` | Admin. 200; 400; 404 |
| PUT | `/api/staff/{id}/services` | Admin; replaces the skill set. 200; 400; 404; 422 unknown or inactive service |
| POST | `/api/staff/{id}/deactivate` | Admin. 204 (idempotent); 404 |

### Booking API
| Method | Route | Notes |
|---|---|---|
| GET | `/api/staff/{staffId}/working-hours` | Weekly pattern in salon local time, Monday first; empty list if none |
| PUT | `/api/staff/{staffId}/working-hours` | Admin; replaces the weekly pattern (`{ days: [{ dayOfWeek, start, end }] }`, unlisted days are days off). 200; 400; 422 start ≥ end, off the :00/:30 grid, or a day listed twice |
| GET | `/api/staff/{staffId}/time-off?from=&to=` | Time off overlapping `[from, to)`, ordered by start; both optional. 400 if `from` ≥ `to` |
| POST | `/api/staff/{staffId}/time-off` | Admin. 201 + `Location`; 400; 422 start ≥ end, off the :00/:30 grid in salon time, or overlapping existing time off (back-to-back is allowed) |
| DELETE | `/api/staff/{staffId}/time-off/{id}` | Admin. 204; 404 if it doesn't exist for this staff member |
| GET | `/api/availability?serviceId=&date=&staffId=` | `date` is the salon-local day (`yyyy-MM-dd`). Returns `[{ startUtc, staffId }]` ordered by start, then staff; `staffId` is optional (any active staff member who performs the service). 200 with an empty list for past dates and dates beyond the horizon; 400 missing or malformed query; 404 unknown service or staff; 422 inactive service or staff, or the staff member doesn't perform the service; 503 Catalog unavailable |
| POST | `/api/appointments` | Body `{ serviceId, staffId, startUtc, customerName, customerEmail, customerPhone }` (`staffId` required; for "any staff" send the id from the chosen availability slot). 201 + `Location: /api/appointments/{reference}` with the appointment (snapshot and customer details); 400 validation (name 1–100, valid email ≤ 254, phone 7–20 of digits, spaces, `+ - ( )`); 409 if the time is taken (pre-check or unique index); 422 if a rule is violated, including an unknown service or staff id in the body; 503 Catalog unavailable |
| GET | `/api/appointments/{reference}?email=` | 404 if the email doesn't match |
| POST | `/api/appointments/{reference}/cancel` | Body `{ email }`; 409 if past the cutoff or already cancelled |
| GET | `/api/appointments?staffId=&date=` | Admin day view |

## 6. Events

- **Exchange:** `salon.events` (topic, durable)
- **Queue:** `notification.booking-events`, bound to `booking.appointment.*`, with a dead-letter queue `notification.booking-events.dlq`
- **Contracts:** `src/Shared/Salon.Contracts` (records only)

| Event | Routing key | Producer | Consumer |
|---|---|---|---|
| `AppointmentBooked` | `booking.appointment.booked` | Booking | Notification Worker |
| `AppointmentCancelled` | `booking.appointment.cancelled` | Booking | Notification Worker |

Example payload:
```json
{
  "messageId": "3f1c…",
  "occurredAtUtc": "2027-01-10T09:00:00Z",
  "type": "AppointmentBooked",
  "appointmentId": "a7b2…",
  "reference": "SAL-7K3Q9P",
  "staffId": "c19d…",
  "staffName": "Avery Lane",
  "serviceName": "Cut & Finish",
  "startUtc": "2027-01-15T10:00:00Z",
  "endUtc": "2027-01-15T11:00:00Z",
  "customerName": "Jordan Example",
  "customerEmail": "jordan@example.test",
  "customerPhone": "+000 0000 0000"
}
```
Events carry everything the worker needs (event-carried state transfer), so the worker never calls back into Booking.

## 7. Key flows

### Book an appointment
1. Angular calls `POST /api/appointments` with the service, staff, start time, and customer details.
2. Booking calls Catalog to check that the service and staff member are active and that the staff member performs the service, and takes the snapshot data.
3. Booking checks the rules: the time is on a slot boundary, not in the past, within the horizon, within working hours, and not during time off.
4. In **one transaction**, Booking inserts the `Appointment`, its `AppointmentSlot` rows, and an `OutboxMessage` (`AppointmentBooked`).
5. If the unique index is violated, the API returns `409 Conflict`; otherwise it returns `201` with the reference.
6. The outbox dispatcher publishes the message to `salon.events` and marks it sent.
7. The worker receives it. If the `MessageId` is already processed, it acks and stops. Otherwise it inserts a `NotificationLog` row and a `ProcessedMessage` row in one transaction, logs the mock email, and acks.

### Cancel an appointment
1. Angular calls `POST /api/appointments/{reference}/cancel` with the email.
2. Booking checks the email match (404 otherwise), the status, and the cutoff (409 otherwise).
3. In **one transaction**, Booking sets `Status = Cancelled`, deletes the slot rows, and inserts an `OutboxMessage` (`AppointmentCancelled`).
4. The message is dispatched and consumed as in the booking flow.

### Availability
For each qualified staff member on the date: build the candidate slots from working hours, remove slots that overlap time off, remove slots already in `AppointmentSlots`, and keep only start times where `duration / 30` consecutive slots are free and the time is inside the horizon and in the future.

## 8. Failure handling

- **Catalog unavailable:** Booking returns `503` ProblemDetails after the resilience policies give up. No booking is created.
- **RabbitMQ unavailable:** the outbox keeps the message and the dispatcher retries with backoff. The API isn't affected.
- **Consumer failure:** the message is nacked and retried; after N attempts it goes to the DLQ.

## 9. Configuration and secrets

- Connection strings and RabbitMQ credentials come from User Secrets or environment variables, and Docker credentials come from a gitignored `.env`.
- `appsettings.json` holds only non-secret defaults (the Catalog base URL, time zone, horizon, cutoff).
- The Angular `environment.ts` files hold the `catalogApiUrl` and `bookingApiUrl` values.

## 10. Repository layout (target)

```
/src/Services/Catalog/Catalog.{Api,Application,Domain,Infrastructure}
/src/Services/Booking/Booking.{Api,Application,Domain,Infrastructure}
/src/Services/Notification/Notification.Worker
/src/Shared/Salon.Contracts
/src/Web/salon-app
/tests/{Catalog,Booking,Notification}.Tests
/docs
docker-compose.yml
```

## 11. Open questions

- None at the moment.

### Resolved
- **Integration test infrastructure (T04):** Testcontainers (real SQL Server and RabbitMQ images in Docker). Packages are added by the first ticket that needs a database or broker in tests.
- **Endpoint style (T04):** Minimal APIs with endpoint groups (`MapGroup`).
- **Test framework (T04):** xUnit v3 on Microsoft.Testing.Platform (enabled in `global.json`); run with `dotnet test --solution Salon.slnx`.
- **Currency (T05):** INR. Prices are stored as plain `decimal(10,2)` with no currency column; the UI shows them in INR.
- **Health endpoints (T05):** `/health` is liveness only (no checks); `/health/ready` includes the database check.
- **Catalog writes (T07):** service names are unique (unique index `IX_Services_Name`, migration `AddUniqueServiceName`); staff names are not. Request shape is validated with the built-in .NET 10 minimal API validation (`AddValidation()`, DataAnnotations) → 400; domain rules → 422; duplicates → 409. Deactivating a service keeps staff links in the database but hides it from `serviceIds`. No reactivate endpoint yet. Catalog edits are last-write-wins (no optimistic concurrency).
- **API explorer:** Swagger UI (`Swashbuckle.AspNetCore.SwaggerUI`) at `/swagger`, Development only, reading the built-in OpenAPI document `/openapi/v1.json`. Swashbuckle is used only for the UI; the document itself comes from `Microsoft.AspNetCore.OpenApi`.
- **Local ports (T04, T08):** Catalog API `http://localhost:5101` / `https://localhost:7101`; Booking API `http://localhost:5102` / `https://localhost:7102`.
- **Booking settings (T08):** `Salon:TimeZone` defaults to `Asia/Kolkata` (IST, UTC+5:30, no daylight saving), stored as an IANA id and checked with `TimeZoneInfo.TryFindSystemTimeZoneById`. `Booking:HorizonDays` defaults to 60 (allowed 1–365) and `Booking:CancellationCutoffMinutes` to 120 (allowed 0–1440). All three are validated on startup (`ValidateOnStart`), so invalid values stop the app with an `OptionsValidationException`. DST behaviour is still unit-tested in T11 using another zone (e.g. `Europe/London`).
- **Booking database timing (T08):** the Booking skeleton has no `DbContext` or connection string yet; `Salon_Booking`, the first migration (`AddStaffSchedules`) and `/health/ready` arrive in T09.
- **Staff schedules (T09):** migration `AddStaffSchedules` creates `WorkingHours` (unique `(StaffId, DayOfWeek)`, `time(0)` columns) and `TimeOff` (index `(StaffId, StartUtc)`). Connection string `ConnectionStrings:BookingDb` via User Secrets. Booking does not check staff ids against Catalog yet (any GUID is accepted; the typed Catalog client arrives in T10). Fictional seed: the four Catalog seed staff work 10:00–19:00 six days a week, each with a different day off; no seeded time off. Rule violations return 422 (including overlapping time off). Overlap checks run in the application only, so two simultaneous admin requests could both succeed; accepted for v1. Changing working hours does not yet look at existing appointments (revisit after T13).
- **Catalog client (T10):** `ICatalogClient` (Application) with a typed `HttpClient` implementation (Infrastructure) for `GET /api/services/{id}`, `GET /api/staff/{id}` and `GET /api/staff?serviceId=&activeOnly=true`. Base URL from `Catalog:BaseUrl` (default `http://localhost:5101`, absolute http(s) URL validated on startup; override with `Catalog__BaseUrl`). Standard resilience handler (`Microsoft.Extensions.Http.Resilience`) tuned to 10 s total, 3 s per attempt, 2 retries with exponential backoff, default circuit breaker. 404 on a single item → `null`; every other failure (5xx after retries, timeout, connection error, open circuit, unexpected status, unreadable body) → `CatalogUnavailableException` → **503** ProblemDetails with a generic message; a cancellation by the caller is passed through. Booking keeps its own minimal DTOs (`CatalogService`, `CatalogStaff`) and returns inactive items as-is; the "inactive can't be booked" rule is applied where the client is used (T12/T13).
- **Slot calculator (T11):** `Booking.Domain.Availability.SlotCalculator.GetAvailableStarts(SlotRequest)` is a pure function (no database, HTTP or clock; "now" is an input) for one staff member and one salon-local date. Inputs: the staff member's `WorkingHours` and `TimeOff` entities, the UTC starts of busy 30-minute slots, `NowUtc`, `HorizonDays` and the salon `TimeZoneInfo`. Output: available start instants in UTC (offset zero), ascending; converting to local time for display is the caller's job (T12/Angular). The duration must be a positive multiple of 30 (otherwise `DomainException`). A start `s` is kept when `s + duration` fits inside that day's working hours, `[s, s + duration)` does not overlap time off (half-open, so back-to-back is fine), none of its `duration / 30` slots is busy, `s > now` (no minimum notice), and `s <= now + HorizonDays` (compared as instants, not dates). Working hours are converted to UTC first and walked in 30-minute UTC steps, so DST days get the real elapsed hours. A local time inside a spring-forward gap maps to the first instant after the gap; an ambiguous fall-back time maps to its first occurrence for a start and its second occurrence for an end. DST behaviour is unit-tested with `Europe/London`.
- **Availability endpoint (T12):** `AvailabilityService` (Application) reads the service and staff from Catalog, loads working hours and time off for all candidate staff in one query (`IAvailabilityScheduleQueries`, domain entities; time off within a ±1-day UTC window around the date), runs the slot calculator per staff member, and merges the results. "Now" comes from `TimeProvider` (`TimeProvider.System` in the app, a fixed clock in tests). Unknown service/staff → `NotFoundException` → 404; inactive or unqualified → `DomainException` → 422; out-of-range dates → empty list. Busy slots come from `AppointmentSlots` (since T13). Response has only `startUtc` and `staffId`; clients get staff names from Catalog.
- **Appointments (T13):** migration `AddAppointments` creates `Appointments` (unique `IX_Appointments_Reference`, index `(StaffId, StartUtc)`, `Status` stored as a string, `RowVersion`) and `AppointmentSlots` (key `(AppointmentId, SlotStartUtc)`, cascade delete, unique `IX_AppointmentSlots_StaffId_SlotStartUtc`). `BookingService` checks Catalog (R6, shared with availability through `CatalogRules`), then the scheduling rules through `SlotCalculator.CheckStart`, which is the same rule set `GetAvailableStarts` uses, so availability and booking can't disagree. A taken slot → 409; any other rule → 422 with a specific message. The appointment and its `duration / 30` slot rows are inserted in one `SaveChanges`; a unique violation (SQL 2601/2627) on the slot index → 409, on the reference index → retry with a new reference (up to 3 attempts). References are `SAL-` plus 6 characters from `23456789ABCDEFGHJKMNPQRSTUVWXYZ` (no 0/O/1/I/L), generated with `RandomNumberGenerator`. The `Location` header points at `GET /api/appointments/{reference}`, which arrives in T14. No outbox yet (T16).

## 12. Future work

- API gateway (YARP) in front of Catalog and Booking
- Identity, and authentication for admin endpoints
- Catalog → Booking events with a local read model (replacing ADR-02)
- Reminder notifications, rescheduling
- Observability (OpenTelemetry tracing across HTTP and RabbitMQ)
