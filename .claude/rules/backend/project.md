---
paths:
  - "BE/**/*.cs"
  - "BE/**/*.csproj"
  - "BE/**/appsettings*.json"
---
# Backend rules: Smash Arena (differences from the team standard)

The team standard (architecture.md, coding-standards.md, testing.md) applies. Where this repo differs, follow this file.
Long form: `docs/architecture/overview.md` > Backend conventions and Data model.

## Names in this repo
- The presentation project is `SmashArena.Api` (the standard says `Server`): `Api/Configurations`, `Api/Controllers/V1`.
- Error codes: `Common/Constants/Messages/<Feature>ControllerMS.cs`, one `struct` per action, values `Feature.Action.Reason`.
- Permissions: `Common/Constants/Permissions.cs` (`Permissions.<Feature>.<Name>`), policy name = permission name, role
  claims seeded in `DataAccess/Configurations/RoleClaimConfiguration.cs`. Not `PermissionConstants`.
- Cache: `ICacheManager` (Redis) with keys in `Common/Constants/CacheConstants.cs`. Not `ICacheService`.
- DTOs are `<Feature>Dto`, `<Feature>SearchDto`, `<Feature>SaveReqDto`; Req/Res stay in `Api/Models`. Entities never
  leave BusinessLogic.
- Reference feature to copy: `ExampleController`, `ExampleService`, `ExampleMapper`, `ExampleConfiguration`.

## Always
- Read through `IUnitOfWork.GetRepository<T>().QueryCondition(...)` and project to a DTO; page with
  `Pagination<T>.CreateAsync(query, page, size, cancellationToken)`. Pass `CancellationToken` on read actions, as
  `ExampleController` does.
- Add an entity as: `BaseEntity` (audit) + `IIsDeletedEntity` + query filter in its configuration + one
  `ApplyConfiguration` line in `MyDbContext`. Optimistic concurrency is a `Guid Version` with `[ConcurrencyCheck]`,
  renewed on every write; a mismatch returns `<Feature>.Update.Conflict`.
- Use constants for config keys (`Common/Constants/ConfigKeys.cs`) and column limits (`FieldLimits.cs`, shared by
  request validation and the EF configuration). Validate new settings in `StartupValidationConfiguration.cs`.
- Keep secrets out of `appsettings.json` (keys with empty values); dev values live only in `appsettings.Development.json`.
- Create migrations per context: `dotnet ef migrations add <Name> --project BE/SmashArena.DataAccess --startup-project
  BE/SmashArena.Api --context MyDbContext` (Quartz: `--context QuartzContext --output-dir Quartz-Migrations`).
- Anything that runs twice must be safe (jobs, webhooks, retries): there is no idempotency key support yet, so
  add a unique index or a processed-id table with the feature.

## Never
- Never run `dotnet ef database update` or start the API with `AutoMigration=true` against a shared database without
  approval; `AutoMigration` is for Development only.
- Never store tokens or secrets in plaintext in new tables (`UserTokens.RefreshToken` is a known debt, not a pattern).
- Never write `DateTime.Now`; use `DateTimeHelper.GetDtOffset()` (UTC `DateTimeOffset`).
- Never add a package or upgrade EF Core / .NET in a feature (EF Core 9 on net10.0 is known debt).

## Example
```csharp
// BAD: entity returned, error as exception
return await unitOfWork.GetRepository<Example>().FindById(id) ?? throw new Exception("not found");
// GOOD: code from the feature's MS class, DTO out
return (ExampleControllerMS.Get.NotFound, null);
```

## Commands
- Build: `dotnet build BE/SmashArena.sln`; test: `dotnet test BE/SmashArena.sln --no-build` (no test project yet).
- New tests: `BE/tests/SmashArena.Tests` (xUnit, Testcontainers MySQL 8.4), created by the first feature that needs it.
