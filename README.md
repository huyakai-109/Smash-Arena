# Smash Arena

Smash Arena is a badminton court booking platform. Players find a free court, see exactly which court number is free
at the time they want, and pay online. Court owners run their whole day from one shared schedule.

## What it does

- **For players**: search courts by area, date and time; pick a court on a top-down court map with a time ring; book
  one session or the same slot every week; pay by VietQR, e-wallet or card; manage, move or cancel bookings; join or
  open a game when the group is short of players.
- **A website for each venue**: every venue gets its own branded booking site (`<venue>.smasharena.vn`) that shares
  the same schedule with Smash Arena.
- **For court owners and staff**: today's view of every court, one schedule for all booking sources, a counter for
  sales and shifts, customers, pricing and weekly reports.
- **For the Smash Arena team**: approve new venues, pay out to owners, resolve complaints.

Business requirements: [`docs/requirements/`](docs/requirements/).

## Tech

- `BE/`: ASP.NET Core 10 API, MySQL, Redis, MinIO
- `FE/`: React 19 + Vite + TypeScript

## Run locally

Requires .NET SDK 10, Node.js 22.22+, Docker.

```bash
docker compose -f BE/SmashArena.Docker/docker-compose.yml up -d smasharena.mysql smasharena.redis smasharena.minio smasharena.minio-init smasharena.mailpit
dotnet run --project BE/SmashArena.Api     # http://localhost:5198/swagger
npm --prefix FE install
npm --prefix FE run dev                    # http://localhost:5173
```

## How we build

Features are built spec-first with the Spectra kit in `.claude/`: a spec is written and approved in
`docs/features/`, then the AI team designs, plans and builds it to a pull request.
