# Kalamak

Kalamak is a specialized speech therapy and parents community platform.

## Technology

- .NET 8 / ASP.NET Core
- Angular 21
- Entity Framework Core 8
- SQL Server
- Modular Monolith and Clean Architecture
- One approved center (Anba Thomas Center), no branches

## Structure

- `src/Kalamak.API`
- `src/Kalamak.Application`
- `src/Kalamak.Contracts`
- `src/Kalamak.Domain`
- `src/Kalamak.Infrastructure`
- `src/Kalamak.Worker`
- `src/Kalamak.Web`
- `tests/Kalamak.UnitTests`
- `tests/Kalamak.IntegrationTests`
- `tests/Kalamak.ArchitectureTests`

## Development

```powershell
dotnet restore Kalamak.sln
dotnet build Kalamak.sln
dotnet test Kalamak.sln
dotnet ef database update --project src/Kalamak.Infrastructure --startup-project src/Kalamak.API --context KalamakDbContext
cd src/Kalamak.Web
npm install
npm start
```

Default SQL Server connection uses LocalDB. Override `ConnectionStrings__Kalamak` for production.

## Phase 2 status

The EF Core migrations cover Identity, the single center and its services, specialists and schedules, children and guardians, appointments, social content, notifications, and audit logs. Branches are not part of the application model.

## Authentication

Set `Jwt__SigningKey` through the environment or secret store. The key must be at least 32 characters.
The API exposes `login`, `refresh`, `logout`, `GET /api/v1/auth/me`, and authenticated password changes.
CenterAdmin provisions parent and specialist accounts; the API returns a generated temporary password
once, and the account holder can change it after signing in. The phone number is optional contact
information only; it is not used as the password.

## Phase 5 status

CenterAdmin creates child records for an existing parent account after recording parental consent.
Parents can view their linked children; child access retains guardian authorization and sensitive-access
audit logging.

## Phase 6 status

CenterAdmin selects an existing parent and child, specialist, service, and available time to schedule
appointments. Parents and the assigned specialist can view their appointments. Booking uses a
serializable SQL Server transaction plus overlap checks for specialists and therapy rooms.
Rescheduling and cancellation invalidate unsent reminders.

## Phase 7 status

Notification queues support in-app, Firebase Push, and WhatsApp delivery with retry, provider IDs,
dead-letter status, and idempotency. SignalR is available at `/hubs/notifications`. WhatsApp delivery
status webhook verification and signed payload callbacks are exposed under
`/api/v1/notifications/whatsapp/webhook`. Firebase and WhatsApp credentials must be supplied through
environment variables or secret stores.

## Phase 8 status

The social module provides paginated feeds, likes, comments and replies, parent groups, join/leave
operations, post reports, and moderator deletion permissions. Only CenterAdmin can publish posts;
each post may include a JPEG, PNG, or WebP image and a WhatsApp contact number. Uploaded images are
stored under the API's `wwwroot/uploads/posts` directory.

## Phase 9 status

The progress module provides specialist evaluations, therapy goals, progress records, completed
session reports, and home assignments. Clinical writes require an active specialist and an
authorized appointment or assignment relationship; sensitive accesses are audit logged.

## Phase 10 status

Angular 21 standalone application now includes Arabic-first RTL shell, route guards, HTTP bearer
interceptor, login, a public home feed (`/app/feed`, open to visitors) and centers directory, a CenterAdmin care-management page, parent
dashboard, parent/specialist appointment views, children, social feed, notifications, and SignalR.
The API is proxied through `proxy.conf.json` during local Angular development.

## Phase 11 status

Platform-admin APIs provide dashboard metrics, user role assignment, center approval, moderation
queue resolution, system settings, and audit logs. Center-admin APIs manage accounts, child records,
specialists, services, schedules, and appointments for the single approved center.
## Phase 12 status

Containerized deployment is deferred at the user's request. Dockerfiles, Docker Compose, and Nginx
deployment configuration are not part of the current workspace; do not add them unless requested.
