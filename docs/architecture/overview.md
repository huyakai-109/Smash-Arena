---
doc: architecture
source: ai
status: draft
---

# Architecture overview: Smash Arena

<!-- The system AS BUILT, written and kept current by the AI (system-architect with the leads and DevOps), arc42 and
     C4, kept lean. Reviewed by people in pull requests. Decisions people take live in docs/architecture/decisions/
     (ADR, MADR format); the AI may add ADRs only with status "proposed". Check: python3 .claude/scripts/spectra.py lint

     System design diagrams: five diagrams in this file (context, containers, runtime, deployment, data model), so anyone
     sees how the system is built without reading code. Mermaid is the only source: GitHub and VS Code draw it, and a
     change shows in the pull request as text. To edit by dragging or to present, import a diagram into draw.io or
     Excalidraw (both import Mermaid); copy a changed diagram back here as Mermaid, never keep a second source.
     How to draw each one: .claude/references/architecture/diagrams.md. Lint warns when a diagram is missing. -->

**State of the code (HEAD 731952d).** The repository is a generic .NET 10 + React template skeleton: sign-in, user
administration, profile, a sample CRUD area (`Example*`), a sample Quartz job and SignalR notifications. None of the
court booking domain (venues, courts, slots, orders, payments, venue websites) is built yet; it exists only in
`docs/product/vision.md`, `docs/product/roadmap.md` and `docs/requirements/brs-smash-arena.md` (BRS). Everything named
`Example*` (entity, controller, service, mapper, job, hosted service, `ViewExamples`/`ManageExamples` permissions,
`Api/Templates/Email/Example.html`) is a template example meant to be replaced by the first real feature.
Paths below are relative to the repository root; `Api/...` means `BE/SmashArena.Api/...`, and so on for the other projects.

## 1. Goals and quality goals
Top quality goals for the product, taken from BRS §14 (NFR-01..NFR-11). "Today" says how far the code meets each one.

| Priority | Quality goal (ISO/IEC 25010) | Scenario / measure |
|----------|------------------------------|--------------------|
| 1 | Functional suitability: correctness and data integrity (NFR-01, NFR-02, NFR-04, NFR-06) | Of two requests for the same court slot from any channel, exactly one succeeds; prices, availability and refunds are computed on the server; times in Asia/Ho_Chi_Minh; a duplicate payment notification never confirms an order twice. Today: no slot or order model exists; only the time zone setting (`App:TimeZone`) and optimistic concurrency on `Example.Version` are in place. |
| 2 | Security: confidentiality, accountability (NFR-05, NFR-06, NFR-10) | Customer names and phone numbers reach only the right venue and role (Decree 13/2023/ND-CP); no card numbers stored; every money and status action has an audit row (who, when, what, which object). Today: JWT + permission policies exist; no venue scoping, no audit log table, no payment code. |
| 3 | Performance efficiency: time behaviour (NFR-03, NFR-09) | Search and court picker show the schedule within 2 s on 4G; a new booking shows on the owner's Today and Schedule screens within 5 s. Today: SignalR push and Redis cache exist; nothing measured, no budget in CI. |
| 4 | Interaction capability: user interface, accessibility (NFR-07, NFR-08, NFR-11) | Works on phones and counter tablets; keyboard and screen reader usable, 44 px targets; Vietnamese text and formats (`157.500đ`, `19:00`, `24/12`). Today: Tailwind tokens and two pages (Home, 404); no i18n setup. |
| 5 | Maintainability: modifiability, testability (architect's goal, no NFR) | The template parts can be replaced feature by feature without touching the layers; each feature ships with tests. Today: clear layering; no test project in BE or FE. |

## 2. Constraints
- **Stack in place:** .NET 10 / ASP.NET Core (`BE/SmashArena.sln`), React 19 + Vite 8 + TypeScript (`FE/package.json`,
  Node >= 22.22), MySQL 8.4 (`Repositories/UoW/UnitOfWorkInjection.cs` pins `MySqlServerVersion(8,4,0)`).
- **Business (BRS, vision):** Vietnamese UI, Vietnam time zone, personal data under Decree 13/2023/ND-CP, payments through
  a Vietnamese gateway (VietQR, e-wallets, cards; BRS INT-03), daily payouts to owners, one owner per venue in the MVP,
  a website per venue on `{venue}.smasharena.vn` (F-SITE-04). Budget and deadline: TBD.
- **Licences:** AutoMapper 16 needs a commercial licence key (`LuckyPennyLicense` in `Api/appsettings.json`, read in
  `Api/Program.cs`).
- **Process (Spectra, `.claude/CLAUDE.md`, `.claude/spectra.toml`):** code changes only with an approved `tasks.md`;
  people approve; the AI never deploys; deployment only through `.github/workflows/deploy.yml`; docs in English.
- **Startup guards:** the API refuses to start with missing or short JWT secrets (< 64 chars, or equal), bad expiry,
  lockout or password settings, an invalid time zone (`Api/Configurations/StartupValidationConfiguration.cs`) or no CORS
  origins (`Api/Configurations/CorsConfiguration.cs`).

## 3. Context (C4 level 1)

```mermaid
%%{init: {"flowchart": {"nodeSpacing": 45, "rankSpacing": 70, "curve": "linear"}}}%%
flowchart LR
  admin([Admin]) -- "web browser" --> system[Smash Arena]
  user([Signed-in user]) -- "web browser" --> system
  system -- "SMTP: emails" --> mail[Email server - Mailpit in dev]
  system -- "HTTP: logs push, metrics scrape" --> obs[Observability - Loki, Prometheus, Grafana]
  player([Player, court owner, staff - planned]) -.-> system
  system -.-> pay[Payment gateway VietQR - planned]
  system -.-> sms[SMS provider - planned]
  classDef planned stroke-dasharray: 5 5
  class player,pay,sms planned
```

Today two kinds of users sign in to the web app: an Admin (all permissions) and a User (`ViewExamples` only), see
`Common/Constants` (Permissions, Roles) and `DataAccess/Configurations/RoleClaimConfiguration.cs`. The configured
external systems are an SMTP server (`Email` in `Api/appsettings.json`, Mailpit in dev) and the observability stack
(Serilog Loki sink, Prometheus `/metrics`, optional OTLP exporter via `OTEL_*`). Object storage (MinIO) runs with the API
in `BE/SmashArena.Docker/docker-compose.yml`, so it is drawn inside the system in section 5; a managed S3 service in
production would move it outside. Dashed boxes are planned by the BRS (§2, §15) and not in the code.

## 4. Solution strategy
- **One deployable API (layered monolith):** a single ASP.NET Core process hosts the REST API (`/api/v1`), the SignalR
  hub (`/hubs/notifications`), the Quartz scheduler and hosted services (`Api/Program.cs`). Layers:
  `Api -> BusinessLogic -> Repositories -> DataAccess`, with `Common` shared. Domain features will be added as folders in
  each layer (proposed ADR-0001).
- **Separate SPA:** React SPA built by Vite (`FE/`), talks to the API over REST/JSON and SignalR; base URL from
  `VITE_API_BASE_URL` (`FE/.env.example`).
- **One relational store as the source of truth:** MySQL through EF Core (Pomelo) with a generic Repository + Unit of
  Work that sets audit fields and soft deletes (proposed ADR-0002). This is where NFR-01/NFR-02 will be enforced
  (transactions, unique constraints or row locks on slots); not built yet.
- **Stateless auth:** short-lived JWT access token kept in browser memory, rotating refresh token in an HttpOnly cookie
  per device, permissions as claims checked by one policy per permission (proposed ADR-0003).
- **Supporting stores:** Redis as a distributed cache (`BusinessLogic/Cache`), MinIO for files (`BusinessLogic/Storage`).
- **Observability built in:** Serilog (console, file, Loki), OpenTelemetry traces and metrics, `/metrics` for Prometheus
  (`Api/Configurations/MetricConfiguration.cs`).

| Quality goal | How it is met today | Still needed |
|--------------|---------------------|--------------|
| Correctness and integrity | Server-side services; DB transactions via Unit of Work; optimistic concurrency (`Example.Version`) | Slot model with a DB-level guarantee against double booking; idempotent payment webhook handling |
| Security | JWT + permission policies, lockout, startup secret checks, CORS allow-list, upload filters | Venue/role scoping of personal data, audit log, rate limiting, security headers, hashed refresh tokens |
| Performance | Redis cache, SignalR push | Budgets and measurements; Redis backplane for SignalR when more than one API instance runs |
| Usability | Tailwind tokens, responsive layout shell | i18n (vi), accessibility checks |
| Maintainability | Clear layers, composition root `Api/Configurations/CoreDependencyConfiguration.cs`, error-code constants | Test projects in BE and FE |

## 5. Building blocks (C4 level 2: containers)

![Containers](overview-containers.svg)

<details><summary>Diagram source</summary>

```spectra-draw containers
title: Smash Arena - containers
web    web       "Web app"         [React 19 SPA, Vite]      @ 1,2.5
api    service   "API"             [ASP.NET Core, .NET 10]   @ 2,2.5
cache  cache     "Cache"           [Redis 7.4]               @ 3,1.5
db     db        "Database"        [MySQL 8.4]               @ 3,2.5
files  files     "Object storage"  [MinIO, S3 API]           @ 3,3.5
mail   mail      "Email server"    [SMTP, Mailpit in dev]    @ 3,4.6
obs    analytics "Observability"   [Loki, Prometheus, Grafana] @ 2,4.6
group system "Smash Arena" [Software System]: api cache db files
note mods "REST /api/v1: auth, me, users, examples | SignalR hub /hubs/notifications | Quartz scheduler, ExampleJob" @ 2,1.2 -> api
web -> api "Use the app [REST/JSON, SignalR]"
api -> cache "Cache reads [Redis]"
api -> db "Read, write, Quartz store [SQL]"
api -> files "Avatars, attachments [S3 API]"
api -> mail "Send email [SMTP]"
api -> obs "Logs, metrics [HTTP]"
```
</details>

The SPA calls one API process; the API owns MySQL, Redis and MinIO and sends email and telemetry out of the system.

| Container | Technology | Responsibility | Interfaces |
|-----------|------------|----------------|------------|
| Web app | React 19, Vite 8, TypeScript, Tailwind 4, React Router, TanStack Query, `@microsoft/signalr` (`FE/`) | UI shell, sign-in session (`FE/src/shared/lib/authSession.ts`), route guards (`RequireAuth`, `RequirePermission`), fetch client with one refresh-and-retry (`FE/src/api/client.ts`). Pages today: Home, 404 | Dev server port 5173 (`FE/vite.config.ts`); calls `VITE_API_BASE_URL` |
| API | ASP.NET Core on .NET 10, EF Core 9 (Pomelo), Identity, Quartz 3.22, SignalR, Serilog, OpenTelemetry (`BE/SmashArena.Api`) | All business rules; REST controllers in `Api/Controllers/V1` (auth, me, users, examples); hub `Api/Realtime/NotificationHub.cs`; `ExampleHostedService` + `ExampleJob` (template); migrations and admin seed at startup | HTTP 8080 in the container (5198 on the host in compose): `/api/v1/*`, `/hubs/notifications`, `/healthz`, `/metrics`, Swagger (dev or `EnableSwagger`) |
| Database | MySQL 8.4 | Two databases: `mydb` (Identity tables + `Example`, `ConnectionStrings:MyDatabase`) and `quartz` (`QRTZ_*` tables, clustered job store) | SQL via EF Core and Quartz AdoJobStore |
| Cache | Redis 7.4 | Distributed cache (`ICacheManager`, used by `ExampleService` for single-item reads) | `ConnectionStrings:RedisDatabase` |
| Object storage | MinIO (S3 API) | `public` bucket (anonymous read, example attachments) and `private` bucket (avatars served through `GET /api/v1/users/{id}/avatar`); buckets created by `minio-init` in compose | `MinIO:*` settings, `BusinessLogic/Storage/StorageInjection.cs` |
| Email server (external) | SMTP via MailKit; Mailpit in dev | Sends HTML emails from `Api/Templates/Email` | `Email:*` settings |
| Observability (external) | Loki 3.4, Prometheus 3.2, Grafana 11.5 in dev compose; OTLP exporter optional | Log store, metrics scrape of `/metrics`, dashboards (datasources only, no dashboards: `BE/SmashArena.Docker/observability/`) | Loki push HTTP 3100, Prometheus pull, OTLP via `OTEL_*` |

Not containers today: no reverse proxy, load balancer or gateway; no queue; no FE container (the SPA has no
Dockerfile); `IApiService` (`BusinessLogic/ApiClient`) is registered but has no callers.

## 6. Runtime view

**Sign-in and token refresh** (`Api/Controllers/V1/AuthController.cs`, `BusinessLogic/Services/AuthService.cs`,
`FE/src/api/client.ts`). A deactivated account gets the same `InvalidCredential` answer as a wrong password; an
unknown user name is distinguishable through the lockout codes and timing. Refresh needs the expired access token in the
body, so after a page reload (token gone from memory) refresh fails with 400 and the user signs in again.

```mermaid
sequenceDiagram
  actor U as User
  participant W as Web app
  participant A as API
  participant D as MySQL
  U->>W: Username and password
  W->>A: POST /api/v1/auth/login (deviceGuid, username, password)
  A->>D: Identity password sign-in, lockout on failure
  alt wrong password, locked or must change password
    A-->>W: 400 Auth.Login.InvalidCredential or WillBeLockedOut or LockedOut or PasswordChangeRequired
    Note over W,A: PasswordChangeRequired: POST /api/v1/auth/password/change-required, then log in again
  else ok
    A->>D: Save refresh token for user and device (UserToken)
    A-->>W: 200 ResultRes with access token and permissions, Set-Cookie refreshToken (HttpOnly, SameSite=Strict, Path=/api/v1/auth)
  end
  Note over W: Access token kept in memory only, 15 min lifetime
  W->>A: Any call with Bearer token after it expired
  A-->>W: 401
  W->>A: PUT /api/v1/auth/refresh (deviceGuid, old token) with cookie
  alt cookie missing or mismatched, expired, user deactivated or must change password
    A-->>W: 400 Auth.Refresh.InvalidToken
    W-->>U: Signed out, back to login
  else ok
    A->>D: Rotate refresh token
    A-->>W: 200 new access token, new cookie
    W->>A: Retry the original call once
  end
```

**An authorized write with permission policy and validation** (`Api/Controllers/V1/ExampleController.cs`,
`Api/Configurations/SecurityConfiguration.cs`, `Api/Configurations/ApiBehaviorConfiguration.cs`,
`Repositories/UoW/UnitOfWork.cs`). The same pattern holds for every controller: business failures are 400 with an
error code, unexpected exceptions 500 `Common.InternalError` style codes.

```mermaid
sequenceDiagram
  actor U as Admin
  participant W as Web app
  participant A as API
  participant R as Redis
  participant D as MySQL
  U->>W: Save example
  W->>A: PUT /api/v1/examples/{id} with Bearer token
  Note over A: JWT checked, then policy ManageExamples (RolePolicy claim)
  alt no or invalid token
    A-->>W: 401 (empty body)
  else permission missing
    A-->>W: 403 (empty body)
  else model invalid
    A-->>W: 400 Common.ValidationFailed with Validates (key, errors)
  else valid
    A->>D: ExampleService.Update, UnitOfWork SaveChanges sets UpdatedBy and UpdatedAt, checks Version
    alt name taken or stale Version
      A-->>W: 400 Example.Update.NameTaken or Example.Update.Conflict
    else saved
      A->>R: Remove cached example
      A-->>W: 200 ResultRes with ExampleRes
    end
  end
```

**Force logout over SignalR** (`BusinessLogic/Services/UserService.cs`, `Api/Realtime/RealtimeNotifier.cs`,
`Api/Realtime/NotificationHub.cs`, `FE/src/api/realtime.ts`). Each connection joins the group `user:{id}`; the token
travels as `?access_token=` on `/hubs` only and the server closes the connection when it expires.

```mermaid
sequenceDiagram
  actor M as Admin
  participant W as Admin web app
  participant A as API
  participant D as MySQL
  participant H as Hub /hubs/notifications
  participant T as Target user's tabs
  M->>W: Deactivate user
  W->>A: PUT /api/v1/users/{id}/deactivate (policy ManageUsers)
  alt self, last admin or concurrent change
    A-->>W: 400 User.Deactivate.Self or LastAdmin or Conflict
  else ok
    A->>D: Set DeactivatedAt, new security stamp, revoke refresh tokens
    A->>H: SendToUser(id, forceLogout, reason deactivated)
    H-->>T: forceLogout to every connection in group user:{id}
    A-->>W: 200 ResultRes with the user
  end
  Note over T,A: The access token itself stays valid until expiry (max 15 min). The SPA has createNotificationConnection but no page starts it yet.
```

## 7. Deployment

```mermaid
%%{init: {"flowchart": {"nodeSpacing": 45, "rankSpacing": 70, "curve": "linear"}}}%%
flowchart LR
  subgraph laptop[Developer machine]
    vite[Vite dev server :5173]
    subgraph compose[Docker Compose - development only]
      apiC[smasharena.api :5198 to 8080]
      mysql[(mysql 8.4 :3306)]
      redis[(redis 7.4 :6379)]
      minio[(minio :9000 + minio-init)]
      mailpit[mailpit :1025, UI :8025]
      obsC[loki :3100, prometheus :9090, grafana :3000]
    end
  end
  vite -- "REST, SignalR" --> apiC
  apiC --> mysql
  apiC --> redis
  apiC --> minio
  apiC --> mailpit
  apiC --> obsC
  pr[Pull request] -- "spectra-check: verify, security.yml" --> gh[GitHub Actions]
  gh -- "merge to main: deploy.yml" --> envs[dev, staging, production jobs - commands empty, nothing deployed]
```

Only the local stack exists: `BE/SmashArena.Docker/docker-compose.yml` (plus an override that sets env vars) builds the
API from `BE/SmashArena.Api/Dockerfile` (multi-stage, runs as non-root `app`) and starts its dependencies; the SPA runs
on the Vite dev server. CI: `.github/workflows/spectra-check.yml` runs the verify command from `.claude/spectra.toml`,
`.github/workflows/security.yml` runs dependency review, TruffleHog, Semgrep and an SBOM. `.github/workflows/deploy.yml`
runs dev, then staging, then production behind GitHub Environments, but `[deploy]` in `.claude/spectra.toml` is empty, so
every job is skipped. No image is built or pushed, and there is no registry, hosting or FE build artefact yet.

Checked against the repository: the diagram matches `docker-compose.yml` (service names, ports, `minio-init`, the override
file that only sets environment variables). The compose file has no profiles; Prometheus scrapes the API (the arrow from the
API to the observability box in the diagram is the Loki push only).

| Environment | Infrastructure | How deployed | Who may deploy | What it needs before it exists |
|-------------|----------------|--------------|----------------|--------------------------------|
| Local | Docker Compose on the developer machine + Vite dev server | `docker compose -f BE/SmashArena.Docker/docker-compose.yml up -d`, `npm --prefix FE run dev` | Developer; Claude may | Nothing; exists |
| dev | Not set up | `deploy.yml` job `dev`, `[deploy].dev` empty | Claude may (through the workflow only) | A host for the API container and one for the SPA files; managed or containerised MySQL, Redis, S3-compatible storage and SMTP; image registry; secret store; a `dev` GitHub Environment; a migration step; real `Loki`/`OTEL_*` endpoints |
| staging | Not set up | `deploy.yml` job `staging`, `[deploy].staging` empty | Claude asks first; GitHub Environment reviewers | Same shape as production at lower size; production-like config (HTTPS, `Secure` cookie, `AutoMigration=false`); required reviewers on the `staging` Environment; sandbox payment gateway when payments exist |
| production | Not set up | `deploy.yml` job `production`, refuses to run without protection rules | Humans only | Hosting with TLS and a reverse proxy, managed MySQL with backups, secret store, registry, monitoring and alerts, runbooks, required reviewers on the `production` Environment, a domain and wildcard certificate for `{venue}.smasharena.vn` |

## 8. Crosscutting concepts
### Domain model
Only template entities exist (`DataAccess/Entities`, `DataAccess/DbContexts/MyDbContext.cs`):
- **User** (ASP.NET Core Identity, `long` keys) with `DisplayName`, `AvatarObjectKey`, `DeactivatedAt`,
  `MustChangePassword`. Rules: 5 failed logins lock the account for 15 min; `MustChangePassword` blocks login and refresh
  until the password is changed; an admin cannot deactivate themself, and the last Admin cannot be deactivated or demoted
  (`BusinessLogic/Services/UserService.cs`).
- **Role** Admin (1) and User (2); **RoleClaim** carries permissions (`ViewUsers`, `ManageUsers`, `ViewExamples`,
  `ManageExamples`) as claim type `RolePolicy`.
- **UserToken**: one refresh token per user and device GUID.
- **Example** (template): soft delete (`IsDeleted`), audit fields from `BaseEntity`, optimistic concurrency `Version`.

The target domain (venue, court, slot, reservation, order, session, hold, waitlist, game, shift, payout, complaint,
audit log) is defined in BRS §3 and §13.

### Data model
Database `mydb` (`ConnectionStrings:MyDatabase`, `MyDbContext`, an Identity context with `long` keys), as built in
migration `DataAccess/Migrations/20261227035425_InitDatabase`. Table names come from `[Table]` attributes on the entities
in `DataAccess/Entities`; rules sit in `DataAccess/Configurations`. Columns shown are the ones that matter.

```mermaid
erDiagram
  Users ||--o{ UserRoles : "has"
  Roles ||--o{ UserRoles : "granted by"
  Roles ||--o{ RoleClaims : "carries permissions"
  Users ||--o{ UserClaims : "has"
  Users ||--o{ UserLogins : "has"
  Users ||--o{ UserTokens : "one per device"

  Users {
    bigint Id PK
    varchar UserName UK "NormalizedUserName, unique index UserNameIndex"
    varchar Email "NormalizedEmail, index EmailIndex"
    varchar DisplayName "max 100"
    varchar AvatarObjectKey "private MinIO key, max 200"
    datetimeoffset DeactivatedAt "null = active"
    bool MustChangePassword "blocks login and refresh"
    bool IsDeleted "soft delete, query filter"
    string ConcurrencyStamp "Identity concurrency token"
    bigint CreatedBy "audit"
    datetime CreatedAt "audit"
    bigint UpdatedBy "audit"
    datetime UpdatedAt "audit"
  }
  Roles {
    bigint Id PK "Admin 1, User 2"
    varchar Name
  }
  UserRoles {
    bigint UserId PK, FK
    bigint RoleId PK, FK
  }
  RoleClaims {
    int Id PK
    bigint RoleId FK
    varchar ClaimType "RolePolicy"
    varchar ClaimValue "permission name"
  }
  UserClaims {
    int Id PK
    bigint UserId FK
  }
  UserLogins {
    varchar LoginProvider PK
    varchar ProviderKey PK
    bigint UserId FK
  }
  UserTokens {
    bigint UserId PK, FK
    varchar LoginProvider PK
    varchar Name PK "device GUID as text"
    uuid DeviceGuid "one refresh token per user and device"
    varchar RefreshToken "max 5000, plaintext"
    datetimeoffset RefreshTokenExpiryTime
    datetimeoffset LastLogin
  }
  Examples {
    bigint Id PK
    varchar Name "indexed"
    varchar Description
    bool IsActive
    varchar AttachmentFileName "public bucket object"
    uuid Version "optimistic concurrency token"
    bool IsDeleted "soft delete, query filter"
    bigint CreatedBy "audit"
    datetime CreatedAt "audit"
    bigint UpdatedBy "audit"
    datetime UpdatedAt "audit"
  }
```

`Roles`, `UserRoles`, `RoleClaims`, `UserClaims`, `UserLogins` and `UserTokens` carry the same four audit columns as
`Users` (omitted from the drawing). `Examples` is the only non-Identity table and is template content. Role claims
(the four permissions) are seeded by `RoleClaimConfiguration`; the first admin user is not seeded in a migration but at
startup (`AdminSeedConfiguration`). No cross-table foreign key from `Examples` to a user: `CreatedBy` and `UpdatedBy`
are plain ids (0 when there is no signed-in user).

**Second database.** `quartz` (`ConnectionStrings:QuartzDatabase`, `QuartzContext`) holds the `QRTZ_*` tables of the
clustered Quartz job store. Its migrations are in `DataAccess/Quartz-Migrations` (`20240828071644_InitDatabase`,
`20261107142002_AlignQuartzSchemaWith3_22`). It is not drawn: nothing in the application reads or writes it except Quartz.

**Migrations.** EF Core migrations (Pomelo provider, MySQL 8.4). Create them with
`dotnet ef migrations add <Name> --project BE/SmashArena.DataAccess --startup-project BE/SmashArena.Api --context MyDbContext`
(add `--context QuartzContext --output-dir Quartz-Migrations` for Quartz); steps are in `BE/SmashArena.DataAccess/README.md`.
They are applied at API startup by `Api/Configurations/MigrationConfiguration.cs` (`Database.Migrate()` for both contexts)
only when `AutoMigration` is true, which is the case in `appsettings.Development.json` and false in `appsettings.json`.
For any other environment there is no automatic step: run `dotnet ef database update` or an idempotent script
(`dotnet ef migrations script --idempotent`) as a pipeline step before the new API version starts (risk R10).

### Security
**Authentication.** ASP.NET Core Identity for passwords (`Api/Configurations/SecurityConfiguration.cs`): minimum length
from `Security:Password:RequiredLength` (10, startup requires >= 8) plus Identity's complexity rules; lockout after 5
failures for 15 min. JWT access token HS512, 15 min, issuer, audience, lifetime and key validated, 30 s clock skew;
the signing algorithm is not pinned (`ValidAlgorithms` unset) and secrets must be ASCII (read with ASCII in some places
and UTF-8 in others). Refresh token: a separate JWT signed with `RefreshSecret`, stored per device in `UserToken`
(plaintext), valid 30 days from the last refresh (sliding, no absolute session limit), rotated on each refresh with no
reuse detection (a replayed old token is refused but the token family is not revoked). Refresh also requires the expired
access token in the body, so after a page reload, when the in-memory token is gone, refresh fails and the user must sign
in again. The cookie is HttpOnly, SameSite=Strict on `/api/v1/auth`, `Secure` outside Development
(`AuthController.SetRefreshTokenCookie`). The SPA keeps the access token in memory only. `PasswordSignInAsync` also sets
the Identity application cookie on the API origin; the Bearer API does not use it and logout does not clear it (not
exploitable today; `CheckPasswordSignInAsync` would avoid it). The admin account is seeded
only when `Seed:Admin:*` is set and no Admin exists, with `MustChangePassword` outside Development
(`Api/Configurations/AdminSeedConfiguration.cs`). No email confirmation, MFA or SMS sign-in (BRS F-ACC-01 needs SMS).

**Authorisation.** `BaseController` is `[Authorize]` by default; anonymous endpoints are login, refresh,
change-required password, `/healthz`, `/metrics`. One policy per permission (`RequireClaim(RolePolicy, permission)`);
permissions are read from role claims at login and refresh and returned to the SPA for UI gating (`useHasPermission`).
A role change takes effect at the next refresh (up to 15 min). There is no resource or tenant scoping (which venue a user
may see); NFR-05 needs it. `GET /users/{id}/avatar` needs only a signed-in user: with sequential ids any account can read
every user's avatar. Once players self-register this must be limited (same venue, or a relationship to the owner of the
photo). No `FallbackPolicy` is set, so an endpoint outside `BaseController` is anonymous unless it says otherwise; Swagger
UI and JSON are anonymous when enabled. Venue sites on `smasharena.vn` subdomains become trusted CORS origins and
same-site for the SameSite=Strict cookie: they must not run owner-supplied script, and an origin list built from the
venue table is preferred over a wildcard.

**Secrets.** Base `Api/appsettings.json` keeps secrets empty and the startup validation refuses to run without JWT
secrets. Development values (MySQL root password, JWT secrets, seeded admin password, MinIO keys, Grafana admin) are
committed in `Api/appsettings.Development.json` and the compose file; they must never be reused elsewhere.
`appsettings.Development.json` is copied into the published output and so into every image built from
`BE/SmashArena.Api/Dockerfile` (`BE/.dockerignore` does not exclude it). An image started with
`ASPNETCORE_ENVIRONMENT=Development` runs with the committed JWT secrets (anyone can mint an Admin token), the seeded
admin password without a forced change, Swagger and a non-Secure refresh cookie. Deployed environments must never use the
name `Development`, and the file must be kept out of the image
(`<Content Update="appsettings.Development.json" CopyToPublishDirectory="Never" />`, with compose supplying dev values
itself) (R16). Compose binds every service, including MySQL as root and Redis without auth, to 0.0.0.0; bind to
`127.0.0.1` on shared networks. No secret store is wired for deployed environments yet. `.claude/spectra.toml [guard]` blocks reading and committing secret files.

**Data protection.** In transit: `UseHttpsRedirection` is on, but the container listens on HTTP 8080 only and no TLS
terminator, HSTS or forwarded-headers handling is configured. At rest: passwords hashed by Identity; refresh tokens,
personal data and files are not encrypted by the application; MySQL and MinIO encryption depend on hosting (not set up).
The MinIO `public` bucket allows anonymous read and must not hold personal data; avatars use the `private` bucket.
Anything in `public` is readable forever by anyone who has the URL; use the private bucket plus an authorised endpoint
(or short-lived presigned URLs) for any file a real feature adds. No global security headers (the avatar endpoint alone
sets `nosniff` and `CSP sandbox`). The SPA host will need CSP (`script-src 'self'`, `connect-src` for the API and `wss`),
`frame-ancestors` and `Referrer-Policy`; HSTS at the TLS edge.

**Input validation.** Data annotations on request models; invalid model state returns 400 `Common.ValidationFailed` with
`Validates[]` (`Api/Configurations/ApiBehaviorConfiguration.cs`). Separate request/response models in `Api/Models`
prevent over-posting into entities. Uploads: avatars (`PUT /me/avatar`) are size-limited and sniffed by magic bytes
(`Common/Helpers/ImageContentSniffer.cs`: JPEG, PNG, WebP only) and served with `nosniff` and `CSP sandbox`, but not
re-encoded, so EXIF metadata (including location) is kept. Example attachments are checked only by extension and size
(`Api/Filters/AllowedExtensionsAttribute.cs`, `Api/Filters/MaxFileSizeAttribute.cs`), keep the client file name in the
key after a random GUID, and are stored in the anonymous-read `public` bucket under permanent URLs. SignalR messages are
capped at 32 KB. CORS allow-list with credentials; any-origin is refused.

**Audit and logging.** Every entity row carries `CreatedBy/CreatedAt/UpdatedBy/UpdatedAt` set by the Unit of Work, and soft
delete keeps rows. There is no audit log of actions (NFR-10 gap). `AccessTokenRedactionEnricher` (`Api/Logging`) redacts
`access_token=` in top-level string properties of Serilog events (not in exception objects). ASP.NET Core request logs
are filtered out by the level overrides, and OTel traces redact `url.query` by default (never set
`OTEL_DOTNET_EXPERIMENTAL_ASPNETCORE_DISABLE_URL_QUERY_REDACTION`). The OTel log exporter in `AddMetricLogging` receives
nothing because Serilog replaces the logger factory. Any reverse proxy or load balancer in front of the API must drop
the query string on `/hubs/*` from its access logs. Errors are logged with exception detail; clients get a generic message.

**System-level STRIDE**

| Threat | Where | Mitigation today | Gap |
|--------|-------|------------------|-----|
| Spoofing | Login, refresh, hub token, password change | Identity hashing, lockout, short JWT, refresh rotation bound to device GUID and to the user id of an expired access token, HttpOnly SameSite=Strict cookie | No rate limiting on `/auth/*`; refresh tokens stored in plaintext (a DB leak plus any old access token of the user, for example from a proxy log of `/hubs?access_token=`, gives a 30-day sliding session); no reuse detection; login responses (`WillBeLockedOut`, `LockedOut`, timing) reveal which user names exist; `PUT /me/password` checks the current password without lockout, so a stolen access token allows unlimited guesses; no MFA |
| Tampering | Request bodies, concurrent writes | Server-side rules, request models, optimistic concurrency (`Version`), DB transactions | Prices and availability must be computed server-side once built (NFR-01); no slot table yet; NFR-02 guard decided as a unique index on (court, date, slot), ADR-0002 |
| Repudiation | Admin and future money actions | Row audit fields (who, when last) | No append-only audit log (NFR-10) |
| Information disclosure | API responses, logs, buckets, ops endpoints | Generic 500 message, token redaction, private bucket for avatars, Swagger off by default | `/metrics` anonymous on the public API port (`/healthz` reveals nothing and can stay anonymous); no venue/role data scoping (NFR-05), avatars readable by any signed-in user; no security headers; public bucket is anonymous |
| Denial of service | Login, refresh, uploads, hub | Lockout, upload size limit, hub message size cap | No rate limiting or request size policy beyond uploads; lockout lets anyone lock a known account repeatedly; a malformed refresh token gives a 500 and an error log entry, so an anonymous caller can fill the error log; one instance, no autoscaling |
| Elevation of privilege | Admin endpoints | Default `[Authorize]`, one policy per permission, last-admin guard, seeded admin must change password | Access token keeps old permissions until expiry (max 15 min plus 30 s clock skew) after a role change or deactivation; the security stamp rotated on deactivation is not checked by the JWT bearer handler; no `FallbackPolicy` |
| Spoofing, tampering | Payment webhook (planned) | None | Verify the gateway signature or checksum and re-check amount and order on the server; ignore the return URL as proof of payment; unique gateway transaction id plus a processed-event table (NFR-06); use a hosted payment page so card data never reaches the API |
| Spoofing, denial of service | SMS sign-in (planned, F-ACC-01) | None | Rate limit per phone number and IP, cap on code attempts, cost alerts against SMS pumping |

**Supply chain.** `.github/workflows/security.yml`: dependency review on PRs, TruffleHog secret scan, Semgrep
`p/default`, SBOM (anchore). Actions are pinned by commit SHA. No Dependabot or Renovate config. `.github/CODEOWNERS` names
the project owner for `docs/product/`, `docs/requirements/`, `docs/features/`, `docs/architecture/`, `.github/`,
`.claude/`, `CLAUDE.md`, `BE/` and `FE/`, and `main` requires review from Code Owners. The Semgrep container (`semgrep/semgrep`) is not pinned.
`dependency-review` checks only new dependencies, so with no Dependabot nothing in CI reports known vulnerabilities in
existing packages. The `no-spectra` label skips the document gate, and anyone who can label a PR can use it (R17).
Several OpenTelemetry packages are prereleases (R11).

### Backend conventions
Folder layout is under "Conventions" below. Rules for agents are in `.claude/rules/backend/`.

- **API style and versioning.** REST/JSON, URL `api/v{version:apiVersion}/{feature}`, controllers in `Api/Controllers/V1`
  with `[ApiVersion("1.0")]` (`Api/Configurations/ApiVersioningConfiguration.cs`; header and media-type readers also on,
  default 1.0). One route per action, `{id:long}` ids, enums as strings. Lists use `SearchReq` (`Api/Models/Requests/Base`)
  and return `PaginationResultRes<T>`; sortable columns are an allow-list in the service.
- **Envelope and error codes.** Every action returns `ExecutionRes` / `ResultRes<T>` / `PaginationResultRes<T>`
  (`Api/Models/Responses/Base`). A business failure is `400` with `ErrorCode`; the unexpected is `500` with the action's
  `Exception` code and a generic message; 401 and 403 come from the auth pipeline with an empty body. Codes are
  `Area.Action.Reason` constants, one `<Feature>ControllerMS` class per feature and one struct per action, in
  `Common/Constants/Messages` (for example `ExampleControllerMS.Update.Conflict`). Adding a code is safe; renaming or
  removing one breaks clients. `BaseController` (`[Authorize]` by default) provides `BusinessFailure` and `InternalServerError`.
- **Validation.** Data annotations on `Req` models with limits from `Common/Constants/FieldLimits.cs` (same constants as the
  column sizes). Invalid model state becomes `400 Common.ValidationFailed` with `Validates[] {Key, Errors[]}`
  (`Api/Configurations/ApiBehaviorConfiguration.cs`). Rules that need data (name taken, state) live in the service and return a code.
- **Layering.** `Api -> BusinessLogic -> Repositories -> DataAccess`, `Common` used by all. Controller: map `Req` to a DTO,
  call one service method, map back, wrap in the envelope, inside try/catch. Service: returns `Task of string` (empty =
  success) or `(ErrorCode, Dto)`; reads project to DTOs and never return entities. Entities stay below BusinessLogic. Outward
  needs from Api go through a port (`BusinessLogic/Ports/IRealtimeNotifier`, implemented in `Api/Realtime`). Wiring is in
  `Api/Configurations/CoreDependencyConfiguration.cs` plus one `*Injection` class per concern in BusinessLogic and
  Repositories. Reference code: `ExampleController`, `ExampleService`, `ExampleMapper`.
- **Transactions.** `IUnitOfWork.SaveChanges()` (`Repositories/UoW/UnitOfWork.cs`) is one EF save and so one transaction;
  services validate first, mutate, then save once. For several saves use `unitOfWork.DbContext.Database.BeginTransactionAsync`
  (no example in the code yet; no execution strategy configured).
- **Soft delete and audit.** Entities implement `IIsDeletedEntity` and need a query filter in their configuration; `Delete`
  becomes `IsDeleted = true` in `SaveChangesSoftDelete`. `CreatedBy/At` and `UpdatedBy/At` are set by the Unit of Work from the
  JWT user id (0 if none) and UTC time (`DateTimeHelper.GetDtOffset`). The Unit of Work also trims strings and turns empty
  strings into null on every save.
- **Concurrency.** Opt-in per entity: a `Guid Version` with `[ConcurrencyCheck]`, a new `Guid` on every write, the client
  sends the version it read; mismatch or `DbUpdateConcurrencyException` returns `<Feature>.Update.Conflict`
  (`ExampleService.Update`). `Users` uses the Identity `ConcurrencyStamp`.
- **Idempotency.** Not built. Only natural idempotence exists: admin seed (no-op once an Admin exists) and
  activate/deactivate in `UserService`. There is no `Idempotency-Key` handling, no processed-event table and no outbox;
  payment webhooks and retried booking writes need them (risk R2). Unique indexes are the intended guard.
- **Migrations.** One migration per change, named for what it does; plan destructive changes as expand -> migrate ->
  contract across releases (add nullable or defaulted, backfill, switch code, drop later); never drop or rename what the
  running version reads. Review with an idempotent script. Apply as described under "Data model".
- **Background jobs.** Quartz clustered AdoJobStore on the `quartz` database, prefix `QRTZ_`
  (`BusinessLogic/Schedulers/ScheduleInjection.cs`). A hosted service registers the job (`BusinessLogic/HostedServices`),
  cron from `Quartz:Jobs:<Job>:Cron` (empty = off), time zone `App:TimeZone`. Jobs create their own scope. Several API
  instances are safe for jobs; make each job idempotent because a misfire can run it twice.
- **Configuration.** `Api/appsettings.json` keeps keys with empty secrets, `appsettings.Development.json` holds dev values,
  environment variables override (`Section__Key`). Keys are constants in `Common/Constants/ConfigKeys.cs`.
  `Api/Configurations/StartupValidationConfiguration.cs` stops the app on bad JWT, lockout, password or time zone settings.
- **Observability.** Serilog from configuration (console, rolling file, Loki), `AccessTokenRedactionEnricher`; OpenTelemetry
  traces (ASP.NET Core, HttpClient, EF Core) via OTLP when `OTEL_*` is set; metrics at `/metrics`
  (`Api/Configurations/MetricConfiguration.cs`); `/healthz` is liveness only. There is no per-endpoint RED dashboard, no
  alert and no explicit trace id in log lines yet.
- **Adding a feature** (`<Feature>` replaces `Example`; copy the Example files):
  1. `Common/Constants/Messages/<Feature>ControllerMS.cs`, permissions in `Common/Constants/Permissions.cs` and role claims in
     `DataAccess/Configurations/RoleClaimConfiguration.cs`, limits in `FieldLimits.cs`.
  2. Entity in `DataAccess/Entities` (`BaseEntity`, `IIsDeletedEntity`, `Version` if edited concurrently), configuration in
     `DataAccess/Configurations`, one `ApplyConfiguration` line in `MyDbContext`, then a migration.
  3. DTOs in `BusinessLogic/Dtos/<Feature>`, `I<Feature>Service` and service in `BusinessLogic/Services`, registered in the
     composition root.
  4. `Req`/`Res` in `Api/Models/{Requests,Responses}/<Feature>`, AutoMapper profile in `Api/Mappers`, controller in
     `Api/Controllers/V1` with one policy per action.
  5. Tests: no test project exists yet; the first feature adds `BE/tests/SmashArena.Tests` (see Test strategy).

### Frontend conventions
Built today (`FE/`): a React 19 single-page app on Vite 8, TypeScript 7 (strict, `noUncheckedIndexedAccess`),
Tailwind 4, React Router 8, TanStack Query 5 and `@microsoft/signalr`. Only the Home and 404 pages exist. Node >= 22.22.

**What the code does**
- Rendering: client-side SPA, no SSR (`FE/index.html`, `src/main.tsx`). Dev server on port 5173 with `strictPort`,
  because the API allow-lists that origin (`vite.config.ts`).
- Routing: `createBrowserRouter` in `src/app/router.tsx`, one `AppLayout` with an index route and a `*` 404. Guards
  exist but no route uses them yet: `RequireAuth` (redirects to `/login`, keeps `state.from`) and `RequirePermission`
  (hides content; presentation only, the API enforces). There is no `/login` page. Routes are not code-split yet.
- API client: `src/api/client.ts` is the only code that calls `fetch`. It unwraps the team envelope and throws
  `ApiError { status, errorCode, validates }`. The access token is held in memory only (never storage or URL);
  the refresh token is an HttpOnly cookie (`credentials: 'include'`). On a 401 with a token, one shared refresh
  (`PUT /auth/refresh` with the device GUID from `src/api/deviceGuid.ts`) runs for all waiting calls, then each call is
  retried once; if that fails the session ends. `requestBlob` fetches authenticated files. Types in `src/api/types.ts`
  are hand-written, not generated from OpenAPI.
- Session and permissions: `src/shared/lib/authSession.ts` (external store, read with `useSyncExternalStore` in
  `useAuthSession`), `useHasPermission`, `src/shared/lib/permissions.ts`. `src/api/` never imports React or `shared/`;
  it calls listeners that `authSession` registers.
- Server state: TanStack Query, one `QueryClient` in `src/app/providers.tsx`: `staleTime` 30 s,
  `refetchOnWindowFocus` on, retry once and only for transport or 5xx errors (a 4xx with an `errorCode` is not
  retried). Devtools load only in development. No query-key factory convention is set yet.
- Realtime: `src/api/realtime.ts` builds the notifications hub connection (`/hubs/notifications`, token as
  `access_token`, automatic reconnect). No page opens it yet, so nothing is realtime in the UI today.
- Styling: Tailwind utilities over CSS custom properties in `src/styles/tokens.css` (the only place colours, radii and
  shadows are defined), mapped in `src/styles/global.css` with `@theme inline`. Light by default; dark follows
  `prefers-color-scheme` or `data-theme="dark"`. `cn()` (`src/shared/utils/cn.ts`, clsx) joins class names.
- Layout: `src/app` (layout, guards, providers, router, pages), `src/api` (transport), `src/shared`
  (components, hooks, lib, utils), `src/features` (one folder per feature, README only today), alias `@` ->
  `src`. Direction `shared`/`api` -> `features` -> `app`, enforced by oxlint `no-restricted-imports`
  (`.oxlintrc.json`); features must not import each other (add an override per sibling or move the code to `shared`).
- Config: `VITE_API_BASE_URL` (`.env.example`, `.env.development`); `VITE_` values are public, never secrets.
  The SignalR origin is derived from it by removing `/api/v1`.
- Scripts: `dev`, `build` (`tsc -b && vite build`), `typecheck`, `lint` (oxlint), `preview`. CI runs lint, typecheck, build.

**Targets the code does not meet yet**
- Forms and validation: none exist. Decide one library (React Hook Form + Zod is the kit default), map `validates` and
  `errorCode` to fields, and keep messages in one `error-messages` file in Vietnamese.
- Accessibility (WCAG 2.2 AA, NFR-08): `index.html` has `lang="en"`; set `vi`. Touch targets at least 44 px, visible
  focus, contrast checked for both day and night themes, `prefers-reduced-motion`, axe scan in tests.
- Performance (NFR-09): Core Web Vitals at p75: LCP <= 2.5 s, INP <= 200 ms, CLS <= 0.1. Proposed bundle budget: initial
  JavaScript <= 170 KB gzip, each lazy route chunk <= 60 KB gzip, schedule view interactive in 2 s on 4G. Needs route-level
  `lazy` loading and a size check in CI (neither exists). SignalR is heavy: load it only on pages that need realtime.
- i18n and formatting (NFR-11): Vietnamese UI. One `Intl` helper set in `shared/lib` for `157.500đ`, `19:00`, `24/12`;
  the time zone is Asia/Ho_Chi_Minh and comes from server timestamps, not the device clock (NFR-03/04). No string catalogue
  yet; start with a flat `vi` dictionary and keep the shape ready for a second language.
- Venue sites (F-SITE-04): a per-venue subdomain of `smasharena.vn` means the venue comes from the host name. Resolve it once at start-up
  and carry it in the API calls; the CORS allow-list on the API must then accept wildcard subdomains.
- Responsive (NFR-07): phone first, counter tablet second; no layout breakpoints are defined beyond Tailwind defaults.
- Browser support: no `browserslist`; the TypeScript target is ES2023 and Vite 8 uses its default modern target
  (baseline widely available). Propose: last 2 versions of Chrome, Edge, Safari and Firefox, plus iOS Safari 16+ and
  Chrome Android; no IE and no legacy build.
- Tests: none. No runner is installed. Target: Vitest + Testing Library + MSW, one Playwright journey per key flow with
  an axe scan, wired into the `verify` command.

### Test strategy
**Current state.** There are no tests. `BE/SmashArena.sln` has no test project and `FE/` has no test runner. The `verify`
command runs `dotnet test` on the solution, and with no test project that step passes without running anything, so a green
`spectra-check / verify` today proves only that the code compiles, lints, type-checks and builds. Nothing guards the
non-functional requirements either: NFR-02 (never double-book), NFR-03 (realtime in 5 s), NFR-06 (idempotent payment
webhooks), NFR-08 (accessibility) and NFR-09 (2 s on 4G) have no test. Until the first tests land, a green check says
nothing about behaviour, and reviewers should not read it that way.

**Target pyramid.** Many fast tests at the bottom, few slow ones at the top. Each acceptance criterion gets at least one
automated test, tagged `[Trait("AC", "AC-n")]` (backend) or named `AC-n: ...` (frontend).

| Level | What it checks | Tool | Runs |
|-------|----------------|------|------|
| BE unit (service) | Every error code a service method returns, plus the success path; pure rules such as pricing and slot overlap | xUnit, `Assert` or Shouldly (not FluentAssertions 8+), real MySQL for anything that touches the database | local and CI |
| BE integration | HTTP through `WebApplicationFactory<Program>`: envelope (`Success`, `ErrorCode`, `Validates`), status, 401/403 per policy, migrations applied | xUnit, Testcontainers MySQL 8.4 | local (needs Docker) and CI |
| Contract | Response and error shapes match the published OpenAPI document; error codes are not renamed or removed | Swagger JSON from the test host compared with a committed snapshot, plus an envelope check on every error code | local and CI |
| FE unit and component | What the user sees and does on a screen, through its real route, with the API mocked at the network edge | Vitest (jsdom), Testing Library, `user-event`, MSW | local and CI |
| End-to-end | One journey per key flow (sign in, book a court, pay, see the schedule update) against the real API and database | Playwright in `FE/e2e/` | CI only |
| Accessibility | Axe scan of each key page and flow in both themes, keyboard path, 44 px targets | `@axe-core/playwright` in the e2e run; `jest-axe` for components | CI (axe in e2e), local (component) |
| Concurrency and idempotency | NFR-02 and NFR-06 (see below) | xUnit on the integration host | CI, tagged `Category=Nfr` |
| Realtime | NFR-03 | xUnit with a SignalR client against the test host | CI |
| Performance | NFR-09, API latency | Lighthouse CI with 4G throttling (budgets in "Frontend conventions"), k6 for the API | CI, nightly and on release; not on every pull request |

**Where tests live.**
- Backend: new project `BE/tests/SmashArena.Tests` (xUnit, net10.0), added to `SmashArena.sln`. One project at first; split
  into `SmashArena.IntegrationTests` only when run time passes about 5 minutes. Folders mirror the layers:
  `Services/`, `Api/` (endpoint and contract tests), `Nfr/`, `Support/` (factory, container fixture, builders).
  Contract snapshots in `Api/Contract/snapshots/`.
- Frontend: component tests next to the code as `FE/src/**/*.test.tsx`; shared helpers in `FE/src/testing/`
  (`handlers.ts`, `test-utils.tsx`, MSW server setup); Playwright in `FE/e2e/` with its own `playwright.config.ts`.
- Names: `<Method>_Returns<Code>_When<Condition>` for services; `AC-n: ` followed by the behaviour for FE tests.

**Test data and seeding.**
- One MySQL 8.4 container per test run (a shared xUnit collection fixture), migrations applied by `Database.Migrate()`
  so the tests run against the real schema, never the EF in-memory provider. Pin the image to `mysql:8.4` like compose.
- Reset between tests with a row-level reset (Respawn) that keeps migration history and the seeded roles and role claims;
  do not recreate the container per test.
- Data comes from small builders in `Support/` (one per entity, defaults valid, override what the test cares about), not
  from shared fixtures or a dump. Users and tokens are created through the same service code the app uses.
- The admin seed is switched on in the test host by configuration, never by committed dev credentials.
- FE: MSW handlers return the team envelope (`ok`, `fail`), in-memory data resets after each test, and
  `onUnhandledRequest: "error"`. E2E data is created through the API at the start of each test with a unique venue per
  worker, so tests run in parallel without sharing rows.
- Time: tests must not depend on the wall clock. The code reads time through the static `DateTimeHelper`
  (`Common`) and the Unit of Work; the first feature must put an injectable `TimeProvider` behind it. Booking and
  payment tests use a fixed clock in Asia/Ho_Chi_Minh.
- External services: MinIO, SMTP and Redis are replaced by fakes or Testcontainers only for tests that need them
  (Redis for cache and the future SignalR backplane); Mailpit is not used in tests.

**Tests for the non-functional requirements.**
- NFR-02, never double-book: fire N (for example 20) simultaneous booking requests for one court and slot with
  `Task.WhenAll` against the real database; assert exactly one success and N-1 `Conflict`-style error codes, and one row.
  Repeat for overlapping, not only identical, slots and for a booking against a hold that expires. This test also proves
  the unique index or lock exists, so write it before the booking service.
- NFR-06, idempotent payment webhooks: send the same signed event twice and in parallel; assert one state change, one
  receipt and a success response both times. Add tests for a bad signature, an out-of-order event and a late event for a
  cancelled booking. Needs the processed-event guard from risk R2.
- NFR-03, realtime under 5 s: a SignalR client connected to the test host receives the schedule update after another
  client books; wait on a `TaskCompletionSource` with a 5 s timeout (no sleeps), and also test a reconnect after a drop.
- NFR-08, accessibility: axe has zero serious or critical violations on each key page; keyboard-only run of the booking
  flow; contrast checked in day and night themes. Axe finds about a third of WCAG problems, so one manual pass per feature
  stays in the QA charter.
- NFR-09, performance: Lighthouse CI asserts the bundle and Core Web Vitals budgets from "Frontend conventions" on the
  schedule page with 4G throttling; k6 checks p95 on the schedule read endpoint at a stated load. Both give trends, so
  start them as warnings and make them failing gates once the baseline is stable.

**Coverage target.** Coverage is a signal, not the goal. Targets: every error code constant in use has a test (checked by a
small test that lists the `*MS` constants and the codes the suite asserts); line coverage at least 80 percent on
`SmashArena.BusinessLogic` and at least 70 percent on `FE/src/api` and `FE/src/shared`; 100 percent of acceptance criteria
mapped to a test. Measure with coverlet (cobertura) and Vitest v8 coverage. Do not set a global threshold on generated
code, migrations or `Program.cs`. Start by reporting only, then enforce the floor once the first feature is merged, and never
lower it to get green.

**What `verify` runs.**

| Where | Runs |
|-------|------|
| Local, today | `dotnet build`, `dotnet test` (nothing to run), `npm ci`, lint, typecheck, build |
| Local, after the first steps below | the same plus the BE tests and `npm run test` (Vitest). BE integration tests need Docker; they carry `[Trait("Category","Integration")]` so a machine without Docker can run `dotnet test --filter "Category!=Integration"` |
| `spectra-check / verify` in CI | the full `[commands].verify` including integration tests (the `ubuntu` runner has Docker) |
| CI only, new workflow `e2e.yml` (Proposal) | Playwright e2e with axe on a built SPA plus a started API and MySQL; Lighthouse CI; nightly k6 and NFR load tests. Becomes a required check when stable |

**Where the kit standard and this repo differ.**
- Backend: the kit says `tests/<Prefix>.Tests`; the solution lives in `BE/`, so the path is `BE/tests/SmashArena.Tests`
  (still matched by the kit's path rule `**/*.Tests/**/*.cs`). Recommended: follow the kit name, place it under `BE/`.
- Backend clock: the kit says "inject the clock"; the code uses a static `DateTimeHelper`, so the injectable clock is
  work for the first feature, not something tests can assume. Recommended: `TimeProvider` (built in to .NET 10), with the
  static helper delegating to it.
- Frontend: the kit assumes Vitest, Testing Library, MSW and Playwright plus an `src/testing/` folder and ESLint plugins.
  The repo has none of them and lints with oxlint, so the Testing Library and jest-dom lint rules cannot run. Recommended:
  keep the kit's runner and conventions; the rule that names each test after its AC is enforced by review, and a small
  script or lint-staged check can be added later. Do not add ESLint only for those plugins unless oxlint cannot cover them.
- The kit's FE example uses `chooseOption` for antd Select; this repo has no antd, so drop that helper until a select
  component exists.
- The kit's Playwright guidance says "each acceptance flow end to end". For this repo, limit e2e to the key journeys and
  cover each remaining criterion at component or integration level, which is faster and less flaky.

**First steps, in order.**
1. Add `BE/tests/SmashArena.Tests` to the solution with xUnit, Testcontainers.MySql, Microsoft.AspNetCore.Mvc.Testing,
   Respawn, Shouldly and coverlet; a `WebApplicationFactory<Program>` with a MySQL fixture; one smoke test that applies the
   migrations and calls `/healthz`. This turns the `dotnet test` step in `verify` from vacuous to real.
2. Add tests for what exists: auth login and refresh (every `Auth.*` code), the 401 and 403 envelope, validation errors
   (`Common.ValidationFailed` with `Validates[]`), user management and the `Example` flow as the pattern for later features.
3. Introduce `TimeProvider` behind `DateTimeHelper` and use it in the factory.
4. Add the contract snapshot test of the Swagger JSON (turn `EnableSwagger` on in the test host) and the error-code
   coverage check.
5. Add Vitest, Testing Library, `user-event`, jest-dom and MSW to `FE/`, `FE/src/testing/` (handlers, `renderRoute`), a
   `test` script, and add `npm --prefix FE run test` to `[commands].verify` in `.claude/spectra.toml` (a people-owned file;
   needs confirmation). First tests: `api/client.ts` (envelope unwrap, one shared refresh then retry, session end on a failed
   refresh) and the route guards.
6. Add Playwright, `@axe-core/playwright` and `e2e.yml`; first journey is sign in, then the booking journey with the
   first booking feature.
7. With the first booking feature: the NFR-02 concurrency test before the service, then the NFR-03 realtime test; with
   payments: the NFR-06 webhook tests. Add Lighthouse CI once the schedule page exists.
8. Turn on coverage reporting, then the floor above; add `Category=Nfr` runs to a nightly job.

**Test risks.** Docker is needed for integration tests, so slow or missing Docker on a laptop is the main friction; the
trait filter is the fallback. Realtime and concurrency tests can be flaky if they sleep, so they wait on completion signals
with a timeout. The hand-written FE types in `src/api/types.ts` can drift from the API; the contract snapshot catches API
changes but not the FE copy, so consider generating types from OpenAPI. A green `verify` stays weak until step 1 and 5 are
done.

### Delivery pipeline
Status: the checks below exist and run on pull requests; build once and promote, signing and any deploy do not exist yet.
Items marked **Proposal** are not decided and need people's confirmation.

**Branching.** Trunk-based. Work happens on short-lived `feat/NNNN-slug` branches (one per Spectra feature), merged to
`main` by pull request with auto-merge once required checks pass (`[autonomy] merge = "auto"` in `.claude/spectra.toml`).
`main` is protected by a GitHub ruleset that requires pull requests, the five checks below and review from Code
Owners (confirmed by the project owner, O1).

**Workflows** (`.github/workflows/`):

| Workflow | Trigger | What it does / gates |
|----------|---------|----------------------|
| `spectra-check.yml` | Pull request (opened, synchronize, reopened, edited, labeled, unlabeled, ready) | Job `spectra-gate`: `spectra.py check --ci` (approvals, tasks, traceability, QA, review; skipped with label `no-spectra`). Job `verify`: `spectra.py verify --ci`, which runs `[commands].verify` (dotnet build and test, `npm ci`, lint, typecheck, build) |
| `security.yml` | Pull request, push to main/master, weekly Mon 03:17, manual | Jobs `dependency-review` (PR only, fails on high severity), `secrets` (TruffleHog, verified and unknown), `sast` (Semgrep `p/default`, not for Dependabot), `sbom` (push only, SPDX artifact) |
| `claude-review.yml` | Pull request (not draft) | AI review comments; advisory |
| `claude-mention.yml` | `@claude` in issue or PR comments | AI makes the requested change; advisory |
| `claude-ci-fix.yml` | `workflow_run` on red checks of `feat/` branches | AI fixes the branch, up to `fix_rounds` (3) |
| `spectra-evals.yml` | Pull request touching `.claude/` | Evals of the kit |
| `spectra-maintain.yml` | Weekly Mon 02:17, manual | Audit; findings become a draft spec in a draft PR |
| `deploy.yml` | Push to `main`, manual | Jobs `dev`, `staging`, `production` in GitHub Environments; each runs its own `[deploy]` key (`dev`, `staging`, `production`) from `.claude/spectra.toml`; all three are empty, so each prints a notice and exits. `production` refuses to run if the Environment has no protection rule. Concurrency group `deploy`, no cancel |

**Required checks.** The job ids in the workflow files give these check names: `spectra-check / spectra-gate`,
`spectra-check / verify`, `security / secrets`, `security / sast`, `security / dependency-review`.
No name mismatch found: the five names above are what the workflow files produce (no job sets `name:`, so GitHub
shows the workflow name, a slash and the job id). Points to watch: `spectra-gate` is skipped when the PR has label `no-spectra` and `sast` is skipped for Dependabot, and a skipped required
check counts as passing, so a label can bypass the document gate. `dependency-review` only runs on pull requests.
`security / sbom` is not required (push only). These five are set as required on `main` (O1, confirmed).

**Build once, promote the same artifact. Not done yet.** No workflow builds or pushes an image or an SPA bundle. `verify`
compiles the code inside CI, and `BE/SmashArena.Api/Dockerfile` is only built locally by compose, so CI never builds the
Dockerfile and nothing tests the image that would be deployed. Proposal: one `build` job on merge to `main` that builds the
API image once, tags it with the commit SHA, pushes it to a registry (GHCR is the default if hosting is undecided), builds
the SPA once (`npm run build`, `VITE_API_BASE_URL` injected at deploy time or via runtime config, since `VITE_` values are
baked at build time), and uploads both as artifacts. Dev, staging and production then deploy that image digest; only
configuration differs. Add a container scan (Trivy or Grype) and Dockerfile build to pull request checks.

**Supply chain.**
- Actions are pinned to full commit SHA with a version comment in all eight workflows. Base images in the Dockerfile
  (`mcr.microsoft.com/dotnet/aspnet:10.0`, `sdk:10.0`) and compose images use tags, not digests; Semgrep runs as
  `semgrep/semgrep` unpinned. Proposal: pin images by digest once an updater exists.
- SBOM: yes for the source tree (Anchore, SPDX, on push to `main`, kept as a workflow artifact). Not per release and not for
  the container image, because no image is built.
- Provenance and signing: none (no build attestation, no cosign). Proposal: GitHub build provenance attestation and keyless
  cosign signing of the image in the `build` job; deploy verifies the signature.
- Dependabot or Renovate: none (no `.github/dependabot.yml`, no `renovate.json`). Proposal: Dependabot for `nuget`, `npm`,
  `github-actions` and `docker`, weekly, grouped. This also keeps action SHAs current. Do not rely on the `no-spectra`
  label for these PRs as it stands: with it, a Dependabot PR merges with neither the document gate nor SAST (R17).
- Scans on pull requests: dependency review, TruffleHog, Semgrep. Missing: container scan, IaC scan (no IaC yet), licence
  policy (`deny-licenses` is commented out).

**Secrets management, today.** There is no secret store. `Api/appsettings.json` keeps secrets empty and the API refuses to
start without JWT secrets. Development values are committed in `appsettings.Development.json` and the compose files for
local use only. GitHub holds `ANTHROPIC_API_KEY` for the AI workflows; pipelines use `GITHUB_TOKEN` with `permissions:`
set per workflow: read-only for `spectra-check`, `security` and `spectra-evals`; `contents: read`, `pull-requests: write`
and `id-token: write` for `claude-review`; `contents: write`, `pull-requests: write` and `id-token: write` for
`claude-mention`, `claude-ci-fix` and `spectra-maintain`; `deployments: write` for `deploy`. No cloud credentials exist, so no OIDC either. Proposal: when hosting is chosen,
use the host's secret manager (or GitHub Environment secrets as a first step), reference secrets by name in the deploy
config (`Security__Jwt__Secret`, `ConnectionStrings__MyDatabase`, `MinIO__*`, `Email__*`), authenticate the pipeline with
OIDC, one set per environment, and rotate JWT secrets by planned restart (they invalidate sessions).

**Release strategy (Proposal).**
- API: rolling update behind a load balancer for ordinary changes (the API is stateless except SignalR, which needs the Redis
  backplane before a second instance, R3). Canary or blue-green only for payment and booking changes once those exist.
- Deploy is separated from release with feature flags (a simple config-based flag first); new booking and payment features
  ship dark and are enabled per venue.
- Database: migrations run as a separate pipeline step before the new image starts, using an idempotent script reviewed in the
  PR (R10). Expand before the code, contract in a later release; the previous API version must work on the new schema, which
  is what makes rollback of the image safe.
- Rollback: redeploy the previous image digest; never roll a migration back in production, fix forward with a new migration.
- Promotion: dev automatically after merge, staging after dev smoke tests, production with required reviewers. Smoke test
  after each deploy: `/healthz` (readiness once added), sign in, one read, one write.
- Environments and the open questions O2 and O3 (hosting choice, registry) are for people to decide; TBD until the
  `/ship` setup.

### Conventions
- **Folder layout:** `BE/` holds the solution `SmashArena.sln` with `SmashArena.Api` (controllers, configuration,
  request/response models, mappers, realtime, filters, email templates), `SmashArena.BusinessLogic` (services, DTOs,
  ports, cache, storage, schedulers), `SmashArena.Repositories` (repository + Unit of Work), `SmashArena.DataAccess`
  (DbContexts, entities, configurations, migrations), `SmashArena.Common` (constants, helpers) and `SmashArena.Docker`
  (dev compose, observability config). `FE/src` has `app/` (layout, router, guards, pages), `api/` (client, auth,
  realtime), `shared/` (hooks, lib, utils) and `features/` (empty, one folder per feature). Docs in `docs/`
  (`docs/README.md`).
- **Naming:** projects `SmashArena.<Layer>`; API models end in `Req`/`Res`, business models in `Dto`; versioned
  controllers in `Controllers/V1` on `api/v{version}`; error codes `Area.Action.Reason` as constants in
  `Common/Constants/Messages/*MS.cs` (for example `Auth.Login.InvalidCredential`); permissions as constants in
  `Common/Constants` mapped one to one to policies; the FE alias `@` points to `FE/src`.
- **Response envelope:** `ExecutionRes {Success, ErrorCode, Error, Validates}`, `ResultRes<T>`, `PaginationResultRes<T>`
  (`Api/Models/Responses/Base`).
- **Branches and commits:** feature branches `feat/NNNN-slug` per Spectra; protected `main`; short imperative commit
  messages.

## 9. Decisions
| ADR | Title | Status |
|-----|-------|--------|
| [0001](decisions/0001-layered-monolith-api-and-react-spa.md) | One layered ASP.NET Core API and a separate React SPA | proposed |
| [0002](decisions/0002-mysql-ef-core-repository-unit-of-work.md) | MySQL with EF Core behind a generic Repository and Unit of Work | proposed |
| [0003](decisions/0003-jwt-in-memory-rotating-refresh-cookie.md) | JWT access token in memory and a rotating refresh token in an HttpOnly cookie | proposed |

These record choices already in the code so that later features can confirm or supersede them.

## 10. Quality scenarios
| Quality goal | Stimulus | Environment | Response | Measure |
|--------------|----------|-------------|----------|---------|
| Correctness (NFR-02) | Two players and a phone booking request the same court and slot at the same moment | Normal load, any channel | One request succeeds, the others get a clear "slot taken" error; the schedule shows one booking | 0 double bookings in a concurrency test of 50 parallel requests (not built yet) |
| Correctness (NFR-06) | The payment gateway sends the same "paid" notification three times | Production | The order is confirmed once; repeats are acknowledged and ignored | 1 confirmation, 1 audit row per payment (not built yet) |
| Performance (NFR-09) | A player opens the court picker for a venue and date | 4G phone, peak evening | Schedule is visible | <= 2 s p95 (not measured) |
| Performance (NFR-03) | A booking is made on the venue website | Owner has Today open on a tablet | The booking appears on Today and Schedule | < 5 s p95 end to end (SignalR exists; no booking event yet) |
| Security (NFR-05) | A staff member of venue A asks for a customer list of venue B | Production | Request is refused | 403, no data of venue B returned (no venue scoping yet) |
| Security | An attacker tries many passwords for one account | Internet | Account locks after 5 failures for 15 min | Lockout works today; add per-IP rate limiting |
| Security | An admin deactivates a user who is signed in | Production | Refresh fails at once; open tabs get `forceLogout` | Refresh refused at once today; REST access ends within 15 min plus 30 s clock skew |
| Maintainability | The first domain feature replaces the Example area | Development | Changes stay inside new feature folders in each layer plus registration in the composition root | No change to the layering or base classes |

## 11. Operations
Status: local observability works in the dev compose stack; nothing is deployed, so there are no production signals, SLOs,
alerts or runbooks yet. Practical steps are in `docs/operations/README.md`. Items marked **Proposal** need people's
confirmation.

**What exists today**
- Logs: Serilog to console, a rolling file (`Logs/Log-.txt`, 14 days) and Grafana Loki (`http://localhost:3100` by default;
  set per environment). `access_token` is redacted. No trace id in log lines yet.
- Traces: OpenTelemetry (ASP.NET Core, HttpClient, EF Core) exported by OTLP only when `OTEL_*` variables are set. The
  compose stack has no OTLP collector or trace store, so traces go nowhere locally.
- Metrics: OpenTelemetry meters (ASP.NET Core, HttpClient, runtime, process) at `/metrics`; Prometheus scrapes it every 15 s
  (`BE/SmashArena.Docker/observability/prometheus.yml`). `/metrics` is anonymous (R8).
- Dashboards and alerts: Grafana has Loki and Prometheus datasources provisioned and no dashboards; there are no alert rules
  and no Alertmanager.
- Health: `/healthz` runs `AddHealthChecks()` with no checks, so it only says the process answers. There is no readiness
  endpoint (R9).
- Retention: no retention is configured for Loki or Prometheus (defaults, in local volumes).

**SLIs and SLOs (Proposal).** Measured at the API until a load balancer exists, then at the edge. Targets are starting
points to review after four weeks of real traffic; the error budget is the allowed failure share per 30 days.

| SLI | Ties to | Proposed SLO | Source |
|-----|---------|--------------|--------|
| Availability: share of non-5xx responses on `/api/v1` (excluding 4xx) | Core use | 99.5 % per 30 days (about 3.6 h of budget) at MVP; raise later | `http_server_request_duration` count by status |
| Read latency: p95 of schedule and search endpoints | NFR-09 (schedule in 2 s on 4G) | p95 < 800 ms at the API, leaving room for network and rendering | Prometheus histogram per route |
| Booking write latency: p95 of create-booking | NFR-02, NFR-09 | p95 < 1 s; 0 double bookings (checked by test and by a daily query, not an SLO) | histogram, DB query |
| Realtime freshness: time from booking commit to the owner's screen | NFR-03 (< 5 s) | p95 < 5 s, measured with a synthetic booking and a SignalR probe | probe job (to build) |
| Payment confirmation: share of paid notifications confirmed once within 60 s | NFR-06 | 99.9 %; duplicates never confirm twice | counters in the payment feature (to build) |
| Audit completeness: money and status actions with an audit row | NFR-10 | 100 % (checked by a periodic reconciliation query) | DB query (to build) |
| Personal data exposure: cross-venue reads that succeed | NFR-05 | 0, tested in CI and alerted on any 403 spike or audit anomaly | tests, logs |

Error-budget policy (Proposal): above 50 % budget burned in a window, only reliability and security work is released; at
100 %, feature releases stop until the budget recovers. Burn-rate alerts: page on 14x burn over 1 h and 6x over 6 h,
ticket on 1x over 3 days.

**Alerting (Proposal).** Pages are limited to user impact: availability burn, booking write errors, payment notifications
failing, database unreachable, certificate expiring in 14 days, backup job failed or older than 26 h. Everything else is a
ticket. Every paging alert links a runbook in `docs/operations/runbooks/` (none exist yet because no alert exists).
Alert delivery (on-call tool, channel) is not chosen (O4).

**Backup and restore (Proposal).** Nothing is backed up today; compose volumes (`mysql-data`, `redis-data`, `minio-data`,
`grafana-data`) are local only.

| Store | Data | Proposed RPO | Proposed RTO | Method |
|-------|------|--------------|--------------|--------|
| MySQL (`mydb`, `quartz`) | Bookings, orders, audit, users: the source of truth | 5 minutes | 1 hour | Managed MySQL with point-in-time recovery (binlog), daily snapshot kept 35 days, restore into a new instance |
| MinIO or S3 | Avatars, attachments, later receipts | 24 hours | 4 hours | Versioning on, replication or daily copy to a second bucket or region, 30-day lifecycle on old versions |
| Redis | Cache only | None | Minutes | Rebuild from MySQL; do not back up |
| Loki, Prometheus, Grafana | Telemetry and dashboards | Best effort | Best effort | Dashboards as code in the repo |

A restore drill into a scratch environment every quarter, with the time recorded, is part of the proposal; an untested
backup does not count. Personal data deletion requests under Decree 13/2023 must also reach backups by expiry (35 days), which
is why snapshot retention is capped.

**Incidents (Proposal).** Severity 1 to 3 by user impact (S1: bookings or payments down or data exposed). One incident
lead, one channel, a status note every 30 minutes for S1. A suspected personal data leak is S1 and starts the legal
notification clock (Decree 13/2023 requires notice to the authority within 72 hours): the product owner is told at once.
Blameless postmortem within five working days in `docs/operations/postmortems/YYYY-MM-DD-title.md`, with actions tracked as
specs or tasks.

**DORA measures to track (Proposal, for improving the pipeline, not for judging people).** Deployment frequency and lead
time for changes (from `deploy.yml` runs and PR merge times), change failure rate (rollbacks and hotfixes per deploy),
time to restore (incident open to close). Collect from GitHub; add Spectra's merge records later. None are measurable until
the first real deploy.

**Open questions for people:** O1 (branch ruleset, five required checks, review from Code Owners on `main`) is done.
TBD until the `/ship` setup: O2 which hosting (cloud, region; data residency for Vietnamese personal data)? O3 which
registry? O4 who is on call and through which tool? O5 are the SLO numbers and RPO/RTO acceptable to the business?

## 12. Risks and technical debt
| # | Risk or debt | Impact | Suggested action |
|---|--------------|--------|------------------|
| R1 | No court booking domain exists; double booking prevention (NFR-02) has no design yet | Highest product risk (vision: feasibility) | Decided in ADR-0002 (proposed): a unique index on (court, date, slot) in MySQL. The first booking feature designs the slot table (freeing slots on cancel, expiry and soft delete) and adds the concurrency test first |
| R2 | Payments, SMS, bank payouts, venue subdomains, Zalo/Google sign-in (BRS §15) are absent | Large integration work in the MVP | One ADR per integration; idempotent webhook endpoint and an outbox for SMS |
| R3 | SignalR without a backplane; works for one API instance only (`Api/Configurations/RealtimeConfiguration.cs`) | NFR-03 breaks when scaling out | Add the Redis backplane (Redis is already there) before running two instances |
| R4 | Sign-in is username + password only; BRS wants phone + SMS code for players, PIN for staff | Auth model will change | Decide in the accounts feature; keep JWT/refresh design, add new sign-in methods |
| R5 | No tenant/venue scoping or audit log (NFR-05, NFR-10) | Privacy and complaint handling | Add venue id to domain tables and a policy per venue; an append-only audit table written in the same transaction. Soft delete is not erasure: Decree 13 deletion needs hard delete or anonymisation of personal fields; purpose limitation for phone numbers, consent and data-subject requests; a cross-border transfer dossier if hosting is outside Vietnam (O2). Audit rows need an actor type (user, system, gateway) because the Unit of Work writes 0 for unauthenticated work, and a DB user with no UPDATE/DELETE on the audit table. The app must not connect as root: use a DML-only user, separate from the migration user |
| R6 | No tests in BE or FE; verify runs `dotnet test` on a solution with no test project | Regressions go unnoticed | qa-engineer: add test projects and a concurrency test before the booking feature |
| R7 | No deploy target, image registry, TLS terminator, secret store or backups | Nothing can go live | devops-engineer: choose hosting, fill `[deploy]`, add forwarded headers and HSTS |
| R8 | Refresh tokens stored in plaintext; no rate limiting; no security headers; `/metrics` anonymous | Security hardening | Hash refresh tokens; absolute session lifetime, reuse detection (revoke all tokens of the device on reuse), and a refresh that works without the old access token; ASP.NET rate limiter on `/auth/*` (per-IP limits and HTTPS redirection need `UseForwardedHeaders` with `KnownProxies` first); security headers; serve `/metrics` on a separate management port (`RequireHost`) that is not exposed |
| R9 | `/healthz` has no checks (liveness only) | Orchestrator cannot see a dead DB | Add readiness checks for MySQL, Redis, MinIO |
| R10 | `AutoMigration` runs migrations at startup in Development; no explicit migration step for other environments | Risky first deploy | Run migrations as a separate pipeline step |
| R11 | EF Core 9.0.21 packages on net10.0; unused `MySql.Data` in Api; Quartz migration timestamps older than the main init migration (template carry-over); prerelease OpenTelemetry packages (Prometheus exporter 1.19.1-beta.1, Process 1.17.0-rc.1, EF Core instrumentation 1.20.0-beta.1) | Upgrade friction | Move to EF Core 10 when Pomelo supports it; remove `MySql.Data`; move to stable OTel packages when released |
| R12 | Loki URL defaults to `http://localhost:3100`; Grafana has no dashboards; no alerts | Blind in production | devops-engineer: per-environment config, dashboards and alerts |
| R13 | Template leftovers (`Example*`, `ViewExamples`/`ManageExamples`, `Example.html`, ExampleJob cron) | Confusion, dead code | Remove when the first real feature lands |
| R14 | Auto-merge and write-capable AI workflows; one person is the only code owner | Every owner review waits on one person; with `human_review = "none"` low and medium risk PRs merge on green checks | CODEOWNERS filled and review from Code Owners required on `main` (done); add a second owner when the team grows |
| R15 | SPA has no i18n and only two pages; FE does not open the SignalR connection yet | NFR-11 and the forceLogout flow are incomplete | frontend-lead: i18n (vi) and start the hub connection in the session provider |
| R16 | Dev config (`appsettings.Development.json`) published into the image | Forged admin tokens if an image runs as Development | Exclude it from publish; startup guard refusing `Development` on a non-loopback host; never name a deployed environment `Development` |
| R17 | `no-spectra` label skips the required gate; no updater, so vulnerable existing packages go unreported; Semgrep image unpinned | Gate bypass, known CVEs unnoticed | Make the gate pass on `no-spectra` only when the diff touches dependency manifests or `.github/`, or require a human approval for such PRs; add Dependabot; pin `semgrep/semgrep` by sha256 digest |
