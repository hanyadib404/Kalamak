# Kalamak Project Handoff

Updated: 2026-12-07

This note records the current project state and the latest work so development can resume later.

## Project and local setup

- Workspace: `D:\test projects\tomas`
- Backend: .NET 8 / ASP.NET Core, EF Core 8, SQL Server
- Frontend: Angular 21, Arabic-first RTL
- SDK: .NET SDK 8.0.428 (`global.json`)
- SQL connection used for local development:
  `Server=DESKTOP-8TJO6OM;Database=KalamakDB;Trusted_Connection=True;TrustServerCertificate=True`
- API HTTPS launch profile: `https://localhost:7099` (also exposes `http://localhost:5164`)
- Angular development server: `http://localhost:4200`

Run the API from the workspace root:

```powershell
dotnet run --project .\src\Kalamak.API\Kalamak.API.csproj --launch-profile https
```

Run the frontend from its project folder:

```powershell
Set-Location .\src\Kalamak.Web
npm start
```

Angular calls relative `/api/v1` and `/hubs` routes. `src/Kalamak.Web/proxy.conf.json` forwards both to
`https://localhost:7099`; the hub proxy has WebSocket forwarding enabled. Keep this proxy approach
for local development rather than hardcoding a cross-origin API URL in browser code.

## Implemented project scope

The solution follows a Clean Architecture / modular-monolith layout with API, Application, Contracts,
Domain, Infrastructure, Worker, Angular Web, and Unit/Integration/Architecture test projects.

Phases 1-11 were developed incrementally:

1. .NET 8 solution and Angular workspace setup.
2. Domain model, EF Core persistence, SQL Server migrations, and ERD.
3. Identity, JWT/refresh-token flows, roles, policies, and authentication endpoints.
4. The single Anba Thomas Center, specialists, services, schedules, and search/admin APIs; branches are not used.
5. Children, guardians, consent controls, and sensitive-access logging.
6. Appointment booking, availability/conflict checks, transactions, cancellation, rescheduling,
   and reminders.
7. Notifications, worker/queue integrations, SignalR, and provider webhook support.
8. CenterAdmin-only post publishing with optional image and WhatsApp contact, plus comments, likes,
   groups, reports, and authorization.
9. Clinical evaluations, goals, progress, session reports, and home assignments.
10. Angular RTL frontend, authentication, directory, parent-facing pages, API proxy, and SignalR.
11. Platform/center administration APIs and admin frontend route.

The SQL Server multiple-cascade-path issue was corrected with `NO ACTION` relationships and a
`FixSocialCascadePaths` migration. The generated migrations SQL is in
`docs/KalamakAllMigrations.sql`.

Phase 12 containerized deployment is intentionally deferred. The user explicitly asked not to add
Dockerfiles or Docker configuration; do not resume Docker work without a new request.

## Database accounts created

The database was reachable and had all five application roles. Five Identity users were then created
directly through ASP.NET Identity `UserManager` and assigned one role each:

| Role | Email |
|---|---|
| Parent | `parent@kalamak.local` |
| CenterAdmin | `centeradmin@kalamak.local` |
| Specialist | `specialist@kalamak.local` |
| Receptionist | `receptionist@kalamak.local` |
| PlatformAdmin | `platformadmin@kalamak.local` |

All five user-role assignments were verified in SQL Server. Temporary passwords were generated and
shown to the user in the conversation; they are deliberately not copied into this file or source
control. Reset them securely if they are no longer available. The `.local` addresses are development
login identifiers, not deliverable email addresses.

`RoleSeeder` creates the role records at API startup; it does not seed these user accounts.

## Latest fixes and behavior

- CenterAdmin provisions parent and specialist accounts with one-time generated temporary passwords,
  registers children against a selected parent with consent recorded, and schedules appointments.
- A parent's phone number is contact information only, never a password. The generated temporary
  password is shown separately to CenterAdmin when the account is created.
- Parent registration is no longer public. Parents and assigned specialists can read their own
  appointment lists; child access remains guardian-scoped and administrative access is audit logged.
- The Angular `/center-admin` page manages parent/specialist accounts, children, services, schedules,
  and appointment creation. Parent and specialist accounts can change their passwords after sign-in.
- `src/Kalamak.API/Program.cs`: JWT bearer authentication now reads SignalR's `access_token` query
  parameter only for `/hubs/notifications`. SignalR browser clients cannot attach a normal bearer
  header to WebSocket requests.
- `src/Kalamak.Web/src/app/features/appointments/appointments.component.ts`: loading/data state uses
  Angular Signals, and API failures display an error instead of leaving the page spinner indefinitely.
- `/app/appointments` is the frontend route. It calls
  `GET /api/v1/appointments/my`, which requires an authenticated bearer token.
- The access token in the browser log shared during debugging had expired. Sign out and sign in again
  to obtain a fresh token. The frontend currently does not automatically refresh expired access
  tokens.
- Restart the API process from Visual Studio (or stop it normally and run the HTTPS launch profile)
  before testing the SignalR JWT change. The existing API process held its output assemblies open,
  so the API was compiled successfully to a temporary isolated output directory but was not restarted
  during this work.

## Verification performed

- SQL Server `KalamakDB` connection succeeded; all five accounts and role assignments were present.
- API `/health` returned `Healthy`.
- Integration tests: 12 passed, 0 failed; unit tests: 2 passed; architecture tests: 1 passed.
- Full solution build: succeeded with 0 warnings and 0 errors.
- Angular production build: succeeded.
- Browser smoke check: `/app/appointments` renders; with an invalid token the request gets 401 and the
  page now clears its spinner and displays the sign-in/retry message.

## Next steps

1. Restart the API so the SignalR `access_token` handler is active.
2. Sign in again to replace the expired access token.
3. Verify `GET /api/v1/appointments/my` returns 200 with a fresh token; an empty result is expected if
   the signed-in user has no appointments.
4. Verify SignalR connection to `/hubs/notifications` through the Angular proxy.
5. Consider implementing frontend refresh-token handling and a clearer global 401-to-login flow.
6. Keep production JWT signing keys and any real credentials in environment variables or a secret
   store, not in source files or this handoff.
