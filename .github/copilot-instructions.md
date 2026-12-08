# Copilot instructions

## Build, test, and run

The repository pins .NET SDK `8.0.428` in `global.json`.

From the repository root:

```powershell
dotnet restore Kalamak.sln
dotnet build Kalamak.sln
dotnet test Kalamak.sln
```

Run one backend test by filtering on its method name, for example:

```powershell
dotnet test tests/Kalamak.IntegrationTests/Kalamak.IntegrationTests.csproj --filter "FullyQualifiedName~Parent_can_list_their_owned_children"
```

The backend tests use xUnit. `Kalamak.UnitTests` covers domain behavior; `Kalamak.IntegrationTests` exercises services with EF Core's in-memory provider; `Kalamak.ArchitectureTests` is a separate test project.

Run the API from the root with `dotnet run --project src/Kalamak.API/Kalamak.API.csproj --launch-profile https`. Run the Angular app from `src/Kalamak.Web`:

```powershell
npm install
npm start
npm run build
npm test
```

To run one Angular spec, pass its path to the CLI's include option, for example `npm test -- --include src/app/features/example/example.component.spec.ts`. Angular's test setup is Vitest-based. There is no repository lint script configured.

For local development, Angular proxies `/api` and `/hubs` to the API at `https://localhost:7099`; keep browser API calls relative rather than hardcoding a cross-origin API URL. Configure `ConnectionStrings__Kalamak` and `Jwt__SigningKey` through environment variables or a secret store, not source files. The JWT signing key must be at least 32 characters.

## Architecture

The backend is a .NET 8 modular monolith organized around Clean Architecture boundaries:

- `Kalamak.Domain` owns domain entities and shared behavior such as `BaseEntity`.
- `Kalamak.Contracts` holds request/response DTOs grouped by feature; these are the API/application boundary types.
- `Kalamak.Application` defines feature service interfaces and depends on Domain and Contracts.
- `Kalamak.Infrastructure` implements those interfaces and owns EF Core persistence, Identity integration, and migrations.
- `Kalamak.API` composes dependency injection, authentication/authorization, controllers, health checks, and the notifications SignalR hub. Controllers map HTTP routes and policies onto Application interfaces; implementations are registered in `Program.cs`.
- `Kalamak.Worker` hosts background processing and reuses Application/Infrastructure.

For persistence changes, update the Domain model and EF configuration in Infrastructure, then create an EF migration with:

```powershell
dotnet ef migrations add MigrationName --project src/Kalamak.Infrastructure --startup-project src/Kalamak.API --context KalamakDbContext
```

Apply migrations locally with `dotnet ef database update --project src/Kalamak.Infrastructure --startup-project src/Kalamak.API --context KalamakDbContext`. `KalamakDbContext` discovers entity configurations from its assembly and applies a soft-delete query filter to `BaseEntity` types.

The Angular 21 client is a standalone application. Routes are lazy-loaded from `src/app/app.routes.ts`; shared API/auth/realtime concerns live under `src/app/core`, while screens live under `src/app/features`. `ApiService` uses `/api/v1`; `AuthService` handles auth endpoints and token storage, and the HTTP interceptor attaches the access token. The UI is Arabic-first and RTL.

The application has one seeded, approved center (Anba Thomas Center) and no branch concept. Keep center services, specialists, and schedules associated with that center; do not reintroduce center registration or branch selection.

CenterAdmin provisions parent and specialist accounts with generated temporary passwords, creates children linked to a parent after consent is recorded, and schedules appointments. Parent and assigned-specialist appointment queries are scoped by identity; do not broaden them to center-wide access.

## Project-specific conventions and constraints

- Keep feature contracts, Application interfaces, Infrastructure implementations, and API routes in their corresponding feature areas. API endpoints use the `/api/v1` prefix; notifications realtime uses `/hubs/notifications`.
- Pass request cancellation tokens from controllers through service methods and EF Core async calls.
- Domain entities inherit `BaseEntity` when they need its generated ID, timestamps, and soft-delete behavior. EF mappings belong in `IEntityTypeConfiguration<T>` implementations; migrations belong in Infrastructure.
- Authorization is role/policy based and declared in API setup. Preserve existing ownership/center checks, parental consent, and sensitive-data audit behavior when changing child or clinical-data flows.
- Child records are sensitive: administrative reads and writes must record the acting CenterAdmin in `SensitiveDataAccessLog`, not attribute the action to the parent. Public parent registration is disabled; account creation goes through CenterAdmin.
- Keep frontend calls on the relative API paths so the development proxy continues to handle both HTTP and SignalR traffic.
- Containerized deployment is explicitly deferred in the project docs; do not add Docker or deployment configuration unless requested.
