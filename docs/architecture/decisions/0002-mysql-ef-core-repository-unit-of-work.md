# ADR-0002: MySQL with EF Core behind a generic Repository and Unit of Work

- Status: proposed
- Date: 2026-12-30
- Deciders: project owner (to accept)
- Related: overview.md sections 4 and 8; quality goals 1 (correctness), 2 (security, audit); BRS NFR-01, NFR-02, NFR-10

## Context
The template stores everything in MySQL 8.4 through EF Core with the Pomelo provider
(`BE/SmashArena.Repositories/UoW/UnitOfWorkInjection.cs`), two databases (`mydb` for the app, `quartz` for the
clustered job store). Data access goes through `IUnitOfWork.GetRepository<T>()` and `BaseRepository`
(`BE/SmashArena.Repositories`); the Unit of Work sets `CreatedBy/CreatedAt/UpdatedBy/UpdatedAt` and soft deletes
(`BE/SmashArena.Repositories/UoW/UnitOfWork.cs`). The booking domain needs a hard guarantee against double booking
(NFR-02), money records and an audit log (NFR-10).

## Options considered
| Option | Pros | Cons | Fit with quality goals |
|--------|------|------|------------------------|
| A. MySQL + EF Core + generic Repository/UoW, as built | Working today, audit fields and soft delete in one place, transactions, unique constraints and row locks available | Generic repository hides EF features (raw SQL, `FOR UPDATE`); packages are EF Core 9 on .NET 10 | Good, if the booking feature may use EF directly or a specific repository for locking queries |
| B. MySQL + EF Core used directly (DbContext in services, no generic repository) | Full EF power, less code | Audit and soft-delete logic must move into SaveChanges interceptors; rewrite of the template's services | Good, more refactoring now |
| C. PostgreSQL instead of MySQL | Exclusion constraints on time ranges (a natural double-booking guard), strong JSON | Change of provider, migrations and dev compose; team familiarity unknown | Very good for NFR-02, cost of switching before any domain code |

## Decision
We will keep MySQL 8.4 with EF Core and the generic Repository + Unit of Work (option C, PostgreSQL, is not taken:
decided by the project owner, 2026-12-31).

Double booking (NFR-02) is prevented by a unique index on (court, date, slot) in the booking slot table. Of two
concurrent inserts for the same court, date and slot, the database accepts one and rejects the other with a
duplicate-key error, which the service maps to a "slot taken" error code. The guarantee lives in the database, so it
holds for every channel (Smash Arena, venue website, phone booking, walk-in, blocked slots) and for every API instance.
A booking feature may add a specific repository with explicit SQL where the generic one is not enough. Migrations stay
in `BE/SmashArena.DataAccess/Migrations` and are applied by a separate step outside Development.

## Consequences
- Easier: one consistent place for audit fields and soft delete; no provider change.
- Easier: the double-booking guard is one unique index, enforced by MySQL; no application locks.
- Harder: a slot must be a fixed unit (court, date, slot), so a booking of several hours writes one row per slot in one
  transaction. A cancelled, expired-hold or soft-deleted booking must free its slots: delete or move those slot rows, or
  keep the slot in the index only while the booking is active (for example a nullable generated column that is NULL
  for inactive rows, since MySQL unique indexes allow many NULLs). The booking feature's design.md settles which.
- Follow-up: the first booking feature adds the NFR-02 concurrency test (many parallel bookings of one slot, exactly
  one succeeds) before the service; move to EF Core 10 when Pomelo supports it; remove the unused `MySql.Data`
  package; decide on an append-only audit table for NFR-10.
