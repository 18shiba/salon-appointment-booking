# Product Brief: Salon Appointment Booking

## 1. Summary

A web app for a single fictional salon. Customers book appointments online in 30-minute slots and can cancel them. Admins manage the catalog of services, the staff, and staff schedules. Booking and cancellation trigger mock notifications.

The project is a portfolio piece. Its purpose is to demonstrate clean microservice boundaries, reliable messaging, and correct handling of concurrent bookings.

## 2. Users

| Persona | Needs |
|---|---|
| **Customer** (anonymous) | See what the salon offers, find a free time, book quickly, and cancel without creating an account |
| **Salon admin** | Keep services and staff up to date, set working hours and time off, and see the day's appointments |

## 3. Scope

### In scope (v1)
- Service and staff catalog
- Staff weekly working hours and time off
- Availability in 30-minute slots, for one staff member or "any staff"
- Booking without an account (name, email, phone)
- Look-up and cancellation by booking reference plus email
- Mock email and SMS notifications on booking and cancellation
- Admin screens for the catalog, schedules, and the daily appointment view

### Out of scope (for now)
- API gateway (planned next)
- Authentication and roles; admin endpoints are open in v1
- Real email or SMS delivery
- Payments and deposits
- Reminders before appointments
- Rescheduling (cancel and book again instead)
- Multiple salon locations or multiple time zones

## 4. Functional requirements

| ID | Requirement |
|---|---|
| F1 | Customers can browse active **services** (name, description, duration, price) and active **staff**, including which services each staff member performs. |
| F2 | Every service lasts a **multiple of 30 minutes** (30, 60, 90 …). |
| F3 | Admins can set each staff member's **weekly working hours** (per weekday) and **time off** (date and time ranges). |
| F4 | Customers can see **available start slots** for a chosen service on a chosen date, for one staff member or for any qualified staff. |
| F5 | Customers can **book** an appointment by giving their name, email, and phone. No login is needed. A unique **booking reference** is returned (e.g. `SAL-7K3Q9P`). |
| F6 | **No double-booking**: a staff member can never have overlapping active appointments, even when two people book at the same moment. |
| F7 | Customers can **look up and cancel** a booking using the reference and email, up to the cancellation cutoff. |
| F8 | Booking and cancellation each trigger a **mock notification**, which is logged and stored, not sent. |
| F9 | Admins can create and edit services and staff, and **deactivate** them (no hard delete). |
| F10 | Admins can view all appointments for a given staff member and date. |

## 5. Business rules

| ID | Rule |
|---|---|
| R1 | Slots start at :00 and :30 in the salon's single configured time zone. |
| R2 | An appointment occupies `duration / 30` consecutive slots. |
| R3 | An appointment must fit **entirely** within the staff member's working hours for that day. |
| R4 | An appointment must not overlap the staff member's time off. |
| R5 | Appointments can't start in the past, and can't start more than the **booking horizon** ahead (configurable, default 60 days). |
| R6 | The staff member must perform the chosen service, and both must be active. |
| R7 | An appointment stores a **snapshot** of the service name, duration, and price at booking time, so later catalog edits don't change existing bookings. |
| R8 | Cancellation is allowed until the **cutoff** before the start (configurable, default 2 hours). After that, or if already cancelled, the request is rejected. |
| R9 | Cancelling frees the slots immediately. |
| R10 | Looking up or cancelling a booking needs both the reference and the matching email. A mismatch returns "not found" so that it doesn't reveal whether the booking exists. |

## 6. Non-functional requirements

- **Independence:** three services, each with its own SQL Server database. No shared tables or `DbContext`.
- **Reliability:** a booking is never saved without its event eventually being published (transactional outbox). Consumers are idempotent (inbox).
- **Consistency:** double-booking is prevented by the database (unique constraint), not only by application checks.
- **API quality:** validation at the boundary, ProblemDetails for every error, DTOs only, async with `CancellationToken`.
- **Security hygiene:** no secrets in source control; fictional data only.
- **Testability:** the slot calculation is pure domain logic with thorough unit tests; key flows have integration tests.
- **Local developer experience:** `docker compose up` provides SQL Server and RabbitMQ.

## 7. Success criteria (portfolio)

- A full flow works locally: browse → book → the event appears in RabbitMQ → a notification row is recorded → cancel → a cancellation notification is recorded.
- A concurrency test shows that two simultaneous bookings for the same slot produce exactly one success and one `409 Conflict`.
- A duplicate event delivery produces exactly one notification.
- The README explains the architecture and how to run the app in a few minutes.

## 8. Decisions and assumptions

- Staff schedules belong to **Booking**, not Catalog (see `architecture.md`, ADR-01).
- Admin endpoints have no authentication in v1.
- Messaging uses `RabbitMQ.Client` directly, with a hand-written outbox and inbox.
- There is a single salon time zone; the default value is chosen in T08.
- All seed data is fictional (e.g. staff "Avery Lane", customer emails at `example.test`).
