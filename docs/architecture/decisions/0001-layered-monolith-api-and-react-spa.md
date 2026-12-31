# ADR-0001: One layered ASP.NET Core API and a separate React SPA

- Status: proposed
- Date: 2026-12-30
- Deciders: project owner (to accept)
- Related: overview.md sections 4 and 5; quality goals 1 (correctness), 5 (maintainability); BRS NFR-01, NFR-02, NFR-03

## Context
The template already runs as one ASP.NET Core process (`BE/SmashArena.Api/Program.cs`) that hosts the REST API, the
SignalR hub, the Quartz scheduler and hosted services, layered `Api -> BusinessLogic -> Repositories -> DataAccess`
with `Common` shared (`BE/SmashArena.sln`). The UI is a separate React SPA built by Vite (`FE/`). The BRS needs four
products on one shared court schedule (players, venue websites, owner operations, platform team), with no double
booking (NFR-02) and near real-time updates (NFR-03). The team is small and nothing is deployed yet.

## Options considered
| Option | Pros | Cons | Fit with quality goals |
|--------|------|------|------------------------|
| A. One layered API (modular monolith) + one SPA, as built | One deployable, one database transaction for a booking, simple local setup, already working | Module boundaries rely on discipline; the whole API scales as one unit | Good: double-booking checks in one transaction; easy to change while small |
| B. Microservices per area (booking, payments, venues, notifications) | Independent scaling and deployment | Distributed transactions for booking + payment, more infrastructure, no team to run it | Poor today: makes NFR-02 harder, adds failure modes |
| C. Server-rendered app (Razor/Next.js) instead of an SPA | Better first paint and SEO for venue pages | Rewrite of the FE skeleton; two rendering models | Mixed: may help venue websites (F-SITE) and NFR-09; revisit for those pages only |

## Decision
We will keep one layered ASP.NET Core API and one React SPA. New domain areas (venues, bookings, payments) are added as
feature folders inside each layer, not as new deployables. Venue websites on `{venue}.smasharena.vn` and their
rendering choice get their own ADR when F-SITE-01/04 are designed.

## Consequences
- Easier: one transaction for booking rules, one pipeline, one place for auth.
- Harder: scaling out needs a SignalR Redis backplane and stateless instances; Quartz is already clustered.
- Follow-up: keep cross-area calls through BusinessLogic services; consider an architecture test that checks layer
  references once a test project exists.
