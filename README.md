# Salon Appointment Booking

A portfolio project: a **fictional** salon appointment booking system built as small microservices with .NET 10, EF Core, SQL Server, RabbitMQ, and Angular 22.

Customers browse services and staff, pick a free 30-minute slot, and book or cancel. Admins manage services, staff, and working hours. Each booking or cancellation publishes an event, and a background worker turns it into a mock email or SMS notification.

> **Status:** Planning. Only documentation exists so far. Implementation follows the tickets in [`docs/backlog.md`](docs/backlog.md).

## Architecture at a glance

```
                ┌──────────────────────┐
                │   Angular 22 app     │
                └─────────┬────────────┘
           HTTP (CORS)    │     HTTP (CORS)        (gateway comes later)
        ┌─────────────────┴──────────────────┐
        ▼                                    ▼
┌───────────────┐   HTTP (typed client) ┌───────────────┐
│  Catalog API  │◀──────────────────────│  Booking API  │
│ services,     │                       │ schedules,    │
│ staff, skills │                       │ availability, │
└──────┬────────┘                       │ appointments, │
       │                                │ outbox        │
  Salon_Catalog                         └──────┬────────┘
                                               │ Salon_Booking
                                               │ publish
                                               ▼
                                   ┌──────────────────────┐
                                   │ RabbitMQ salon.events│
                                   └──────────┬───────────┘
                                              ▼
                                   ┌──────────────────────┐
                                   │ Notification Worker  │
                                   │ mock email/SMS, inbox│
                                   └──────────────────────┘
                                         Salon_Notification
```

| Service | Responsibility | Database |
|---|---|---|
| Catalog API | Services, staff, and which staff perform which service | `Salon_Catalog` |
| Booking API | Working hours, time off, availability, appointments, outbox | `Salon_Booking` |
| Notification Worker | Consumes booking events and records mock notifications | `Salon_Notification` |

Features worth looking at:
- **No double-booking.** Each appointment reserves one row per 30-minute slot, protected by a unique index on `(StaffId, SlotStartUtc)`.
- **Reliable events.** A transactional outbox in Booking and an idempotent consumer (inbox) in the worker.
- **Clean service boundaries.** Each service has its own database and no shared `DbContext`.

## Tech stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core 10 Web API, .NET 10 Worker Service |
| Data | EF Core (code-first migrations), SQL Server |
| Messaging | RabbitMQ (`RabbitMQ.Client`) |
| Frontend | Angular 22 |
| Local infra | Docker Compose |

## Documentation

- [Product brief](docs/product-brief.md): requirements, business rules, scope
- [Architecture](docs/architecture.md): boundaries, data ownership, APIs, events, decisions
- [Backlog](docs/backlog.md): implementation tickets T01–T25
- [CLAUDE.md](CLAUDE.md): working rules for AI-assisted development in this repo

## Getting started

### Local infrastructure (SQL Server and RabbitMQ)

Prerequisite: Docker Desktop.

1. Copy `.env.example` to `.env` and set your own passwords. `.env` is gitignored; never commit it.
2. Start the containers:
   ```bash
   docker compose up -d
   docker compose ps        # both services should show "healthy"
   ```
3. Endpoints (localhost only):
   - SQL Server: `localhost,1433` (user `sa`)
   - RabbitMQ AMQP: `localhost:5672`
   - RabbitMQ management UI: http://localhost:15672
4. Stop with `docker compose down`. Data is kept in the `salon-sqlserver-data` and `salon-rabbitmq-data` volumes; `docker compose down -v` deletes it.

If a port is already in use, change `SQL_PORT`, `RABBITMQ_PORT`, or `RABBITMQ_UI_PORT` in `.env`.

The databases themselves are created later by EF Core migrations (code-first). Nothing has to be created by hand.

### .NET solution and tools

Prerequisite: .NET 10 SDK (pinned in `global.json`).

```bash
dotnet tool restore      # installs the repo-local dotnet-ef 10.x from dotnet-tools.json
dotnet build Salon.slnx
```

### Connection strings (User Secrets)

Connection strings are never stored in the repo. Set them once, using your own SA password from `.env`:

```bash
dotnet user-secrets set "ConnectionStrings:CatalogDb" "Server=127.0.0.1,1433;Database=Salon_Catalog;User Id=sa;Password=<your SA password>;TrustServerCertificate=True" --project src/Services/Catalog/Catalog.Api
dotnet user-secrets set "ConnectionStrings:BookingDb" "Server=127.0.0.1,1433;Database=Salon_Booking;User Id=sa;Password=<your SA password>;TrustServerCertificate=True" --project src/Services/Booking/Booking.Api
```

Use `127.0.0.1`, not `localhost`: Docker publishes the port on IPv4 only, and on Windows `localhost` resolves to IPv6 `::1` first, which makes the connection time out.

Then create or upgrade the databases from the EF Core migrations (local Docker SQL Server only):

```bash
dotnet ef database update --project src/Services/Catalog/Catalog.Infrastructure --startup-project src/Services/Catalog/Catalog.Api
dotnet ef database update --project src/Services/Booking/Booking.Infrastructure --startup-project src/Services/Booking/Booking.Api
```

Shared build settings live in `Directory.Build.props` (nullable, implicit usings, warnings as errors). Package versions are managed centrally in `Directory.Packages.props`.

### Running the APIs (Development)

```bash
dotnet run --project src/Services/Catalog/Catalog.Api --launch-profile http   # http://localhost:5101/swagger
dotnet run --project src/Services/Booking/Booking.Api --launch-profile http   # http://localhost:5102/swagger
```

Booking settings (`Salon:TimeZone`, `Booking:HorizonDays`, `Booking:CancellationCutoffMinutes`) have defaults in `appsettings.json` and are validated on startup; an invalid value stops the API with a clear error.

Run instructions for the worker and the Angular app will be added as the code lands, with an end-to-end walkthrough in T25.

## Disclaimer

All names, people, and data in this project are fictional. Notifications are simulated; no real email or SMS is sent.
