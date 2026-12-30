# SmashArena.DataAccess

Two databases, two contexts, two migration histories: always pass `--context`.

| Context | Database | Migrations folder |
|---|---|---|
| `MyDbContext` | application data (`ConnectionStrings:MyDatabase`) | `Migrations/` |
| `QuartzContext` | Quartz job store (`ConnectionStrings:QuartzDatabase`) | `Quartz-Migrations/` (already included) |

## Included

- `Migrations/…_InitDatabase`: Identity tables, the seeded `Admin` and `User` roles with their permissions, and `Examples`.
  A new project may delete it and the snapshot and run `migrations add InitDatabase` again after removing `Example`.
- `Quartz-Migrations/`: the Quartz.NET 3.22 MySQL job store.

`dotnet tool install --global dotnet-ef` once per machine.

## Add a migration

```bash
dotnet ef migrations add <Name> --project BE/SmashArena.DataAccess --startup-project BE/SmashArena.Api --context MyDbContext
dotnet ef migrations add <Name> --project BE/SmashArena.DataAccess --startup-project BE/SmashArena.Api --context QuartzContext --output-dir Quartz-Migrations
```

Package Manager Console (default project `SmashArena.DataAccess`, startup project `SmashArena.Api`):
`Add-Migration <Name> -Context MyDbContext` · `Add-Migration <Name> -Context QuartzContext -OutputDir Quartz-Migrations`

## Apply

- `AutoMigration=true` (appsettings): the API applies pending migrations of both contexts at startup.
- Or by hand: `dotnet ef database update --project BE/SmashArena.DataAccess --startup-project BE/SmashArena.Api --context MyDbContext`
- SQL script for a shared environment: `dotnet ef migrations script --idempotent ... --context MyDbContext`
