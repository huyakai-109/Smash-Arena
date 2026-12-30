# Smash Arena

A starter repository for a full-stack product: an ASP.NET Core 10 API in layers (`BE/`) and a React 19 single-page
app (`FE/`). It keeps only what any project needs: authentication and permissions, account administration,
paging and search, caching, background jobs, file storage, email, realtime notifications, observability and CI.
One `Example` feature shows every pattern end to end; copy it for the first real feature, then delete it.

## What is inside

| Area | Included |
|---|---|
| API | Versioned REST (`/api/v1/...`), one response envelope (`ExecutionRes` / `ResultRes<T>` / `PaginationResultRes<T>`), error codes per action, model validation returned in the same envelope, Swagger with a Bearer button |
| Auth | ASP.NET Identity + JWT: login, refresh token in an HttpOnly cookie (one per device), logout, lockout, forced password change for server-generated passwords |
| Permissions | Permissions are data: role claims seeded by migration, carried in the token, one authorization policy per permission |
| Accounts | `me` (profile, password, avatar) and `users` (list, create with a temporary password, change role, deactivate/activate, reset password, unlock, avatar) |
| Data | MySQL 8.4 with EF Core 9 (Pomelo), unit of work that stamps `CreatedBy/At` and `UpdatedBy/At`, soft delete, optimistic concurrency, async paging, an initial migration |
| Infrastructure | Redis cache, Quartz.NET clustered scheduler (own database), MinIO (public and private buckets), SMTP email with HTML templates, typed HTTP client for external APIs, SignalR hub with per-user groups |
| Observability | Serilog (console, file, Loki) with access-token redaction, OpenTelemetry traces and metrics, Prometheus `/metrics`, `/healthz` |
| Frontend | Vite, TypeScript strict, React Router, TanStack Query, Tailwind CSS v4 over design tokens (light/dark), one API client (in-memory access token, single-flight refresh), auth session store, permission guards, SignalR connection factory, oxlint with layer rules |
| Dev and CI | Docker Compose for every dependency (with Mailpit, Grafana, Prometheus), GitHub Actions: format + build for the API, lint + typecheck + build for the app |

Not included on purpose: a test project, business features, screens (the app is an empty shell), a deployment
target.

## Structure

```text
BE/
  SmashArena.sln
  SmashArena.Api/            controllers, request/response models, mappers, filters, configuration, SignalR hub
  SmashArena.BusinessLogic/  services, DTOs, cache, storage, email, scheduler and jobs, external HTTP client
  SmashArena.Repositories/   generic repository and unit of work
  SmashArena.DataAccess/     entities, EF configurations, DbContexts, migrations (MyDbContext + QuartzContext)
  SmashArena.Common/         constants, error codes, enums, helpers (no dependency on other layers)
  SmashArena.Docker/         docker-compose for development, Prometheus and Grafana provisioning
FE/
  src/api/        the API client, envelope types, auth calls, SignalR connection
  src/app/        providers, router, layout, route guards, pages that compose features
  src/features/   one folder per feature (empty)
  src/shared/     components, hooks, lib, utils used by several features
  src/styles/     design tokens and the Tailwind entry
```

References go one way: `Api → BusinessLogic → Repositories → DataAccess → Common`. In the app: `shared → features → app`
(enforced by oxlint).

## Run it locally

Requirements: .NET SDK 10, Node.js 22.22+ (24 LTS recommended), Docker.

```bash
# 1. Dependencies: MySQL, Redis, MinIO (+ buckets), Mailpit
docker compose -f BE/SmashArena.Docker/docker-compose.yml up -d smasharena.mysql smasharena.redis smasharena.minio smasharena.minio-init smasharena.mailpit

# 2. API on http://localhost:5198 (Swagger at /swagger). AutoMigration applies both databases' migrations
#    and the first administrator is created from Seed:Admin (Development: admin / Admin@123456).
dotnet run --project BE/SmashArena.Api

# 3. App on http://localhost:5173
npm --prefix FE install
npm --prefix FE run dev
```

`BE/SmashArena.Api/SmashArena.Api.http` has ready requests (login, profile, examples). Mail sent in development
appears at http://localhost:8025. The whole stack, API included: `docker compose -f BE/SmashArena.Docker/docker-compose.yml up -d --build`.

## Configuration and secrets

`appsettings.json` holds no secret: every key is present with an empty or safe value. `appsettings.Development.json`
holds development-only values that match docker-compose. Anywhere else, set secrets through user secrets or
environment variables (`Security__Jwt__Secret`, `ConnectionStrings__MyDatabase`, ...).

The API refuses to start when a required setting is missing or unsafe (JWT secrets shorter than 64 characters or equal
to each other, password length under 8, an unknown time zone, no CORS origin).

| Setting | Purpose |
|---|---|
| `ConnectionStrings:MyDatabase` / `QuartzDatabase` / `RedisDatabase` | application database, Quartz job store, Redis |
| `Security:Jwt:*` | access and refresh token secrets, lifetimes, issuer, audience |
| `Security:Lockout:*`, `Security:Password:RequiredLength` | failed-login lockout and password policy |
| `Seed:Admin:UserName` / `Password` | first administrator, created at startup when no Admin exists |
| `Cors:AllowedOrigins` | the app's origins (the refresh cookie needs credentials, so never `*`) |
| `App:TimeZone` | zone for turning UTC instants into local dates |
| `MinIO:*` | endpoint, keys, public `Bucket` and `PrivateBucket` |
| `Email:*` | SMTP host, port, credentials, sender |
| `Quartz:Jobs:ExampleJob:Cron` | schedule of the sample job (empty = not scheduled) |
| `AutoMigration`, `EnableSwagger` | off by default; on in Development |
| `LuckyPennyLicense` | AutoMapper licence key |

## Adding a feature

Backend, following `Example`:

1. Entity in `DataAccess/Entities` (inherit `BaseEntity`, add `IIsDeletedEntity` for soft delete), its configuration
   in `DataAccess/Configurations` (column limits from `Common/Constants/FieldLimits`, query filter), one line in
   `MyDbContext.OnModelCreating`, then `dotnet ef migrations add <Name> ... --context MyDbContext`
   (see `BE/SmashArena.DataAccess/README.md`).
2. Error codes in `Common/Constants/Messages/<Feature>ControllerMS.cs`, permissions in `Permissions.cs` and
   `RolePolicies.cs` (new claim ids, then a migration).
3. DTOs and a service in `BusinessLogic` (interface and class in one file, registered in
   `CoreDependencyConfiguration.AddServices`): return an error code for business failures, validate before mutating,
   project entities to DTOs.
4. Request/response models, an AutoMapper profile and a controller in `Api` (inherit `BaseController`, one policy per
   action, `try/catch → Logger.LogError(ex, ...) → InternalServerError`).

Frontend: API calls in `src/api/<feature>.ts` (through `request`), query and mutation hooks and components in
`src/features/<feature>/`, the page added to `src/app/router.tsx`.

## Conventions worth knowing

- A business failure is HTTP 400 with `errorCode` (`<Feature>.<Action>.<Reason>`); the client branches on the code,
  `error` is for humans. Validation failures carry `Common.ValidationFailed` and a `validates` list.
- Never set audit fields in a service: `UnitOfWork.SaveChanges()` stamps them (user `0` in jobs), trims strings, turns
  blanks into `null` and turns `Remove` on a soft-deletable entity into `IsDeleted = true`.
- Times are stored in UTC (`DateTimeHelper.GetDtOffset()`); local dates come from `App:TimeZone`.
- The access token is never stored in the browser: it lives in memory, and a reload refreshes it through the cookie.
- Jobs are resolved from the root provider: register them as transient and open a scope inside `Execute`.
- Two databases, two migration histories: always pass `--context`.

## Versions

| | |
|---|---|
| Backend | .NET 10, ASP.NET Core 10.0.16, EF Core 9.0.21 + Pomelo 9.0.0 (Pomelo has no EF Core 10 release yet), Asp.Versioning 10.2.1, AutoMapper 16.2.0, Swashbuckle 10.3.1, Serilog.AspNetCore 10.0.0, OpenTelemetry 1.20, Quartz 3.22.7, Minio 7.0.0, MailKit 5.2.0, ClosedXML 0.105.1 |
| Frontend | React 19.3, React Router 8.5, TanStack Query 5.108, Vite 8.4, TypeScript 7.1, Tailwind CSS 4.3, oxlint 1.99, @microsoft/signalr 10.0 |
| Services | MySQL 8.4, Redis 7.4, MinIO, Mailpit, Loki, Prometheus, Grafana (pinned tags in docker-compose) |

Quartz 4 is out but changes the API and the job-store schema; moving to it is a separate piece of work.

## Built from

The layer layout, envelope and infrastructure come from `api-base-net8`; the hardened versions of auth, accounts,
paging, storage, scheduling and the frontend shell come from TaskFlow; the file-validation attributes and the
Excel helper come from Seft-TBP. Every business feature of those projects was left out.
