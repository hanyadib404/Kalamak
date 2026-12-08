# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Kalamak is a speech-therapy and parents-community platform: .NET 8 / ASP.NET Core + EF Core 8 on SQL Server, with an Angular 21 Arabic-first RTL client. It serves **one** seeded, approved center (Anba Thomas Center) with **no branches**. Do not reintroduce center registration or branch selection.

`docs/HANDOFF.md` records the latest project state and open next steps; read it when resuming work. `.github/copilot-instructions.md` holds the same conventions as this file.

## Commands

The .NET SDK is pinned to `8.0.428` in `global.json`. Run these from the repo root:

```powershell
dotnet restore Kalamak.sln
dotnet build Kalamak.sln
dotnet test Kalamak.sln

# single test (xUnit)
dotnet test tests/Kalamak.IntegrationTests/Kalamak.IntegrationTests.csproj --filter "FullyQualifiedName~Parent_can_list_their_owned_children"

# run API (https://localhost:7099, http://localhost:5164)
dotnet run --project src/Kalamak.API/Kalamak.API.csproj --launch-profile https

# EF migrations (a local dotnet-ef is also in .tools/dotnet-ef.exe)
dotnet ef migrations add <Name> --project src/Kalamak.Infrastructure --startup-project src/Kalamak.API --context KalamakDbContext
dotnet ef database update --project src/Kalamak.Infrastructure --startup-project src/Kalamak.API --context KalamakDbContext
```

Frontend commands run from `src/Kalamak.Web`:
- `npm install`
- `npm start` serves on http://localhost:4200.
- `npm run build`
- `npm test` runs Vitest. To run a single spec: `npm test -- --include src/app/features/<x>/<x>.component.spec.ts`.

No lint script is configured.

Tests:
- `Kalamak.UnitTests` covers domain behaviour.
- `Kalamak.IntegrationTests` runs the services against EF Core's in-memory provider.
- `Kalamak.ArchitectureTests` checks layer boundaries.

## Configuration

Supply `ConnectionStrings__Kalamak` and `Jwt__SigningKey` (at least 32 characters) through environment variables or a secret store. The same applies to the Firebase and WhatsApp (`WhatsApp__*`) credentials. `.env.example` lists every key. The local dev database is `KalamakDB` on SQL Server with a trusted connection.

When the API starts it:
1. applies pending migrations (`MigrateAsync`);
2. seeds roles with `RoleSeeder`;
3. seeds the single center with `CenterSeeder`.

It does not seed user accounts.

## Architecture

The backend is a modular monolith with Clean Architecture layers. Each feature has a folder with the same name in every layer: Auth, Centers, Children, Appointments, Notifications, Social, Progress and Admin.

- **Domain**: entities. Inherit `BaseEntity` to get a generated ID, timestamps and soft delete. `KalamakDbContext` applies a soft-delete query filter to every `BaseEntity` type.
- **Contracts**: request and response DTOs. These form the API/application boundary.
- **Application**: feature service interfaces, such as `IChildService` and `IAppointmentService`.
- **Infrastructure**: implements those interfaces. It also owns:
  - EF Core persistence: `Persistence/KalamakDbContext.cs`, plus `IEntityTypeConfiguration<T>` classes under `Persistence/Configurations`, which are discovered by assembly scan;
  - migrations;
  - ASP.NET Identity.
- **API**: controllers that map routes onto Application interfaces.
  - All routes are under `/api/v1`.
  - Service registrations (`AddScoped<IX, X>`), JWT auth and the role policies are all in `Program.cs`. The policies are `ParentOnly`, `CenterStaff`, `CenterAdminOnly`, `SpecialistOnly`, `ReceptionistOnly` and `PlatformAdminOnly`.
  - The SignalR hub is at `/hubs/notifications`. JWT is read from the `access_token` query string for that path only.
  - Uploaded images are written to `wwwroot/uploads/posts` and served at `/api/v1/uploads`.
- **Worker**: a Hangfire server plus a hosted `Worker`, sharing the same DbContext and SQL storage. Notification queues (in-app, Firebase push, WhatsApp) use retry, idempotency and dead-letter status.

Adding a feature service means: a DTO in Contracts, an interface in Application, an implementation in Infrastructure, a registration in `Program.cs`, and a controller in API. Pass `CancellationToken` from the controller all the way through to EF async calls.

Frontend (`src/Kalamak.Web`): a standalone Angular app.
- Routes are lazy-loaded from `src/app/app.routes.ts`.
- API, auth and realtime services, guards and the bearer interceptor are in `src/app/core`. Screens are in `src/app/features`.
- `ApiService` targets the relative path `/api/v1`. `proxy.conf.json` forwards `/api` and `/hubs` (with WebSockets) to `https://localhost:7099`. Keep browser calls relative; never hardcode the API origin.
- No refresh-token handling exists yet, so an expired access token simply returns 401.

## Domain rules to preserve

- **Account creation:** public parent registration is disabled. CenterAdmin provisions parent and specialist accounts, and the API returns a generated temporary password once. A phone number is contact information only and is never used as a password.
- **Children:** a child is created for an existing parent only after parental consent is recorded. Child data is sensitive. Administrative reads and writes must be logged in `SensitiveDataAccessLog`, attributed to the acting CenterAdmin, not to the parent. Keep guardian-scoped access checks.
- **Appointments:** parent and specialist appointment queries are scoped to the caller's identity; don't widen them to the whole center. Booking runs in a serializable SQL Server transaction and checks for overlaps on both the specialist and the therapy room. Rescheduling or cancelling invalidates reminders that haven't been sent.
- **Clinical writes** (Progress module) require an active specialist with an authorized appointment or assignment relationship, and are audit logged.
- **Social posts:** only CenterAdmin can publish them. A post can have an optional JPEG, PNG or WebP image and a WhatsApp contact number.
- **Cascades:** SQL Server rejects multiple cascade paths, so use `NO ACTION` relationships where needed (see the `FixSocialCascadePaths` migration). `docs/KalamakAllMigrations.sql` holds the generated migration SQL.
- **Docker:** containerized deployment (Phase 12) is deliberately deferred. Do not add Dockerfiles, Compose or Nginx config unless asked.
