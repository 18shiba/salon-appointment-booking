# CLAUDE.md

Guidance for Claude Code when working in this repository.

> **Precedence:** The parent folder (`D:\Claude Project`) has a `CLAUDE.md` that describes a different project (a stationery inventory app). For this repository, follow **this** file for project-specific guidance: domain, services, naming, and the workflow rules below.

## Project overview

A **fictional salon appointment booking app**, built as a portfolio project. Customers browse salon services and staff, see available 30-minute slots, book appointments, and cancel them. Admins manage services, staff, and staff schedules. Booking events trigger **mock** notifications.

> This is a fictional/demo project. Don't use real salon names, real people, real customer data, or real credentials anywhere, including seed data. Use reserved domains such as `example.test` for emails.

Read these before starting any ticket:
- `docs/product-brief.md`: requirements, business rules, scope
- `docs/architecture.md`: service boundaries, data ownership, APIs, events, decisions
- `docs/backlog.md`: the ticket list (T01–T25) and their acceptance criteria

## Tech stack

| Layer          | Technology                                                    |
|----------------|---------------------------------------------------------------|
| Backend        | ASP.NET Core 10 Web APIs plus a .NET 10 Worker Service         |
| Data access    | Entity Framework Core, **code-first** with migrations         |
| Database       | SQL Server, one database per service                          |
| Messaging      | RabbitMQ via `RabbitMQ.Client` (transactional outbox and inbox) |
| Frontend       | Angular 22 (standalone components, strict TypeScript)         |
| Local infra    | Docker Compose (SQL Server and RabbitMQ)                      |

## Current state

Only documentation exists so far. Don't scaffold solutions, projects, Docker files, or the Angular workspace until the ticket for it is being worked on.

## Workflow rules (always follow)

1. **One ticket at a time.** Work only on the ticket you've been given (see `docs/backlog.md`). Don't start the next ticket, and don't bundle extra tickets in, until the user asks.
2. **Plan before editing.** Before creating, editing, or deleting any file, give a short plan:
   - Goal of the ticket in one or two sentences
   - Files to create or modify (exact paths)
   - Approach, including any EF Core migrations, API contract changes, event contract changes, or Angular changes
   - How the change will be verified (build, tests, manual check)
   - Open questions or assumptions

   **Wait for the user to approve the plan** before editing. If the plan has to change significantly during the work, stop and confirm again.
3. **Explain in Bengali.** Write all explanations, plans, questions, and end-of-ticket reports to the user in **Bengali (বাংলা)**. Keep code, identifiers, file paths, commands, command output, code comments, commit messages, and the files in `docs/` in **English**.
4. **Avoid unrelated changes.** Touch only what the ticket needs. Don't reformat, rename, refactor, upgrade packages, or "clean up" anything outside the ticket's scope. If you notice something worth fixing, mention it at the end instead of changing it.
5. **Stay in scope across layers.** A backend-only ticket must not change the frontend, and the reverse, unless the approved plan says so.
6. **Report commands and results at the end.** When a ticket is finished, report:
   - A summary of what changed
   - Every file created or modified
   - **Every command run and its result** (pass/fail, plus the key output, such as test counts, build errors, or the migration name)
   - What was verified and what wasn't (for example, "migration generated but not applied", "UI not checked manually")
   - Follow-ups or issues noticed but left alone
7. **Review, test, commit, and push every code change.** After every code change, make sure it is properly reviewed, tested, and committed and pushed to the GitHub repository using the Git workflow below. Follow best practices for commit messages, branch management, and code quality. **Do not push incomplete or unverified changes.**

## Git workflow

Remote `origin`: `https://github.com/18shiba/salon-appointment-booking.git`. Default branch: `main`.

1. **Branch.** Start from an up-to-date `main` and use one short-lived branch per ticket or fix: `feature/T12-availability-endpoint`, `fix/<short-name>`, `docs/<short-name>`. Don't commit code changes directly to `main`.
2. **Review.** Read the full diff before committing. Check correctness, ticket scope, code quality, and that no secrets, personal data, or build output are included.
3. **Test.** `dotnet build Salon.slnx` must finish without errors or warnings and `dotnet test --solution Salon.slnx` must pass (integration tests need Docker). For frontend changes, `ng build` and `ng test` must pass. For documentation-only changes, reviewing the diff is enough.
4. **Commit.** Make small, focused commits in English using Conventional Commits, with the ticket number when there is one: `feat(booking): add availability endpoint (T12)`. Stage only the files that belong to the change.
5. **Push.** Push the branch and open a pull request into `main`. The user decides when to merge. Never force-push or rewrite pushed history without being asked.
6. **If something fails** (review, build, tests, or authentication), don't push around it. Stop and report what failed.

The approved plan for a ticket covers these commit and push steps.

## Architecture conventions (summary; details in `docs/architecture.md`)

### Services and data ownership
- **Catalog API** owns *what* is offered and *by whom*: services, staff, and which staff perform which service. Database: `Salon_Catalog`.
- **Booking API** owns *when*: staff working hours, time off, availability, appointments, and the outbox. Database: `Salon_Booking`.
- **Notification Worker** consumes booking events and records mock notifications. Database: `Salon_Notification`. It never calls the other services.
- Services never share a database, a `DbContext`, or tables. Booking refers to Catalog data by ID only.
- In v1, Booking reads Catalog over HTTP through a typed `HttpClient` with a resilience handler. Appointments store a snapshot of the service name, duration, and price.
- Events go to the `salon.events` topic exchange. Booking publishes through a **transactional outbox**; the worker is idempotent through a **processed-message (inbox)** table.
- Event contracts live only in `src/Shared/Salon.Contracts`: plain records, no domain logic.
- No gateway yet. Angular calls both APIs directly, with CORS enabled for the Angular dev origin. The gateway is a later ticket.

### Layout (create each part only when its ticket requires it)
```
/src
  /Services
    /Catalog/Catalog.{Api,Application,Domain,Infrastructure}
    /Booking/Booking.{Api,Application,Domain,Infrastructure}
    /Notification/Notification.Worker (+ Notification.Infrastructure if needed)
  /Shared
    /Salon.Contracts
  /Web
    /salon-app                      # Angular 22 workspace
/tests
  /Catalog.Tests
  /Booking.Tests
  /Notification.Tests
/docs
docker-compose.yml
```

### Backend
- Configure entities with `IEntityTypeConfiguration<T>` classes, not data annotations.
- Every schema change is an **EF Core migration** in the service's Infrastructure project. Never edit the database by hand or change a migration that has already been applied or shared; add a new one. Give migrations descriptive names (e.g. `AddStaffSchedules`).
- Money: `decimal(10,2)`, with precision set in the entity configuration.
- Time: store instants as UTC `datetimeoffset`. Slots start at :00 and :30 in the salon's configured time zone. Service durations are multiples of 30 minutes.
- Expose DTOs from the APIs, never EF entities.
- Use async EF Core calls throughout and pass `CancellationToken` through.
- Validate requests at the API boundary and return ProblemDetails for every error (400 validation, 404 not found, 409 conflict, 422 business rule).
- Keep secrets out of source control: use User Secrets, environment variables, or a gitignored `.env`. `appsettings.json` holds only non-secret defaults.

### Frontend
- Use standalone components and follow the Angular CLI conventions for the installed version.
- Organize by feature: `catalog`, `booking`, `manage-booking`, `admin`.
- Wrap all HTTP calls in feature services; components never call `HttpClient` directly.
- Keep API base URLs in environment configuration, not hard-coded.
- Use strict TypeScript and avoid `any`.

## Commands (reference; use once the projects exist)

```bash
# Local infrastructure
docker compose up -d
docker compose down

# Backend
dotnet build Salon.slnx
dotnet test --solution Salon.slnx   # xUnit v3 on Microsoft.Testing.Platform (see global.json)
dotnet ef migrations add <Name> --project <Service>.Infrastructure --startup-project <Service>.Api
dotnet ef database update --project <Service>.Infrastructure --startup-project <Service>.Api

# Frontend (from src/Web/salon-app)
npm install
ng serve
ng test
ng build
```

Run `dotnet ef database update` only against the local Docker SQL Server, and **ask before applying migrations**.

## Testing
- Add or update tests for the behavior the ticket changes. Don't rewrite unrelated tests.
- Backend: unit tests for domain and application logic (especially the slot calculator and booking rules); integration tests for API, EF, and messaging behavior where the ticket warrants it.
- Frontend: component and service tests for new or changed features.

## Things to avoid
- Starting work without an approved plan
- Changes outside the current ticket's scope
- Sharing databases, `DbContext` classes, or domain logic between services
- Committing secrets, real personal data, or real business data
- Package upgrades or framework changes unless the ticket asks for them
- Sending real emails or SMS; notifications are mock only
