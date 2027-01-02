---
doc: operations
source: ai
status: draft
---
# Operations

<!-- DevOps engineer. Runbooks (one per paging alert), SLO definitions and error-budget policy, incident process,
     blameless postmortems (postmortems/YYYY-MM-DD-title.md). The system-level view lives in
     docs/architecture/overview.md > Operations; release runbooks of a feature live in its report.md > Release. -->

Smash Arena runs only on a developer machine today. Nothing is deployed, so there are no production runbooks, alerts or
SLOs yet. The system view and the proposals (SLOs, backups, release strategy) are in
`docs/architecture/overview.md`, sections "Delivery pipeline" and "11. Operations".

## Run the stack locally
Needs Docker and Node 22.22 or newer. Commands from the repository root:

```
docker compose -f BE/SmashArena.Docker/docker-compose.yml up -d --build   # API, MySQL, Redis, MinIO, Mailpit, Loki, Prometheus, Grafana
docker compose -f BE/SmashArena.Docker/docker-compose.yml ps
docker compose -f BE/SmashArena.Docker/docker-compose.yml logs -f smasharena.api
docker compose -f BE/SmashArena.Docker/docker-compose.yml down        # stop, keep data
docker compose -f BE/SmashArena.Docker/docker-compose.yml down -v     # stop and delete all local data
npm --prefix FE ci && npm --prefix FE run dev                          # the SPA, Vite on 5173
```

Compose also reads `docker-compose.override.yml` in the same folder (sets `ASPNETCORE_ENVIRONMENT=Development`, which turns
`AutoMigration` on, so the API creates the databases and tables at startup).

| Service | Host port | Use |
|---------|-----------|-----|
| API (`smasharena.api`) | 5198 (container 8080) | `/api/v1`, `/hubs/notifications`, `/healthz`, `/metrics`, Swagger |
| MySQL 8.4 | 3306 | databases `mydb` and `quartz` |
| Redis 7.4 | 6379 | cache |
| MinIO | 9000 (S3 API), 9001 (console) | buckets `public` and `private`, created by `minio-init` |
| Mailpit | 1025 (SMTP), 8025 (web UI) | catches all outgoing email |
| Loki | 3100 | log store |
| Prometheus | 9090 | scrapes `/metrics` every 15 s |
| Grafana | 3000 | datasources Loki and Prometheus, no dashboards yet |
| Vite dev server | 5173 | the SPA; the API allows only this origin |

Dev credentials (database, admin account, MinIO, Grafana) are in `BE/SmashArena.Api/appsettings.Development.json` and
`BE/SmashArena.Docker/docker-compose.yml`. They are for local use only; do not copy them anywhere else.
The API image does not contain `appsettings.Development.json`: compose mounts it read-only from the checkout, so start the
stack from a full checkout. Delete API images built before this change (0001), clear the
build cache (`docker builder prune`), and never push either: they contain the file.
Applying a new migration to any database needs the owner's approval (see `BE/SmashArena.DataAccess/README.md`).

## Where logs, metrics and traces go
- Logs: console (`docker compose logs`), file `Logs/Log-.txt` inside the container (14 days), and Loki. In Grafana
  (Explore, datasource Loki) query by the application label.
- Metrics: Prometheus at http://localhost:9090, target `smasharena-api`; raw output at http://localhost:5198/metrics.
- Traces: sent by OTLP only when `OTEL_EXPORTER_OTLP_ENDPOINT` and related `OTEL_*` variables are set. No collector or trace
  store is in the compose stack, so locally traces are dropped.
- Health: `GET /healthz` answers 200 when the process is up. It checks no dependency, so a dead database still shows healthy.
- Email: open Mailpit at http://localhost:8025.

## Not set up yet
- Any dev, staging or production environment, hosting, TLS and domain (`deploy.yml` jobs run empty `[deploy]` commands).
- Container image build, registry, signing, provenance, container scan; SPA build artifact and hosting.
- Secret store and OIDC credentials for pipelines.
- Backups and restore tests for MySQL and MinIO; RPO and RTO are proposals only.
- Readiness checks on `/healthz`; protecting `/metrics`.
- Grafana dashboards, alert rules, on-call routing, runbooks for paging alerts, SLO tracking.
- Dependabot or Renovate.
- Migration step for non-development environments (`AutoMigration` is off outside Development).
- Redis backplane for SignalR (needed before a second API instance).

Runbooks go in `runbooks/` (one per paging alert) and postmortems in `postmortems/YYYY-MM-DD-title.md`, once there is
something to run or review.

## Troubleshooting the local stack
- API exits at start: read `docker compose logs smasharena.api`. Startup validation stops it on a missing or short JWT
  secret, no CORS origin or an invalid time zone. A missing secret usually means the dev settings mount failed: check that
  `BE/SmashArena.Api/appsettings.Development.json` exists, then recreate the container.
- API cannot reach MySQL right after `up`: wait for the MySQL health check, then `docker compose ... restart smasharena.api`.
- Port already in use: stop the local service using it or change the host side of the mapping in your own override.
- Reset all data: `down -v`, then `up -d --build`.
