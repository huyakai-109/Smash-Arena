---
doc: tasks
source: ai
id: "0001"
title: Keep dev config out of the API image and add test projects
lane: quick
risk: low
status: approved
created: 2027-01-02
approved_by: HuyTruong
approved_at: 2027-01-02T21:02+07:00
approved_hash: beb2cedcc3b3
approved_commit: 42c7d04
---

# Tasks: Keep dev config out of the API image and add test projects

## Context
Request (user's words): "Fix R16: keep appsettings.Development.json out of the API Docker image (dockerignore or publish
exclusion) and verify the published output no longer contains it. Add test projects: BE/SmashArena.Tests (xUnit, added to
BE/SmashArena.sln, one smoke test) and Vitest in FE (npm test script, one smoke test). Add the FE test step to
[commands].verify. Also include my ADR status edits (0001-0003 accepted) in the same PR if they are in the working tree."

- AC-1: Given the API project, when it is published, then the output contains `appsettings.json` and does not contain `appsettings.Development.json`.
- AC-2: Given the local compose stack, when the API container starts in Development, then it still reads the dev settings, from a read-only mount of the source file.
- AC-3: Given `BE/SmashArena.sln`, when `dotnet test` runs, then `SmashArena.Tests` runs at least one passing smoke test.
- AC-4: Given `FE/`, when `npm run test` runs, then Vitest runs once (no watch), passes one smoke test, and `[commands].verify` includes this step.

Findings from the code:
- Reproduced on 2027-01-02: `dotnet publish -c Release` of the current API writes `appsettings.Development.json` to the output.
- Excluding the file alone breaks compose. The API container runs as `Development` and gets the JWT secrets, CORS origin,
  `AutoMigration`, admin seed and MinIO keys only from that file; without it `ValidateStartupSettings` stops the API.
  T2 therefore mounts the file in compose, so the values are not copied to a second place.
- The user asked for `BE/SmashArena.Tests`; overview.md says `BE/tests/SmashArena.Tests`. The request wins; T5 updates overview.md.

Why it is small and safe: no application code, API, schema or run-time dependency changes, and nothing is deployed today.
T2 touches the local container setup, which is close to the quick lane's infrastructure limit; the user asked for this
lane, and the change affects only the publish output and the development compose file.

Out of scope: the startup guard against `Development` on a non-loopback host (the other half of R16), Testcontainers,
`WebApplicationFactory`, Testing Library, jsdom, MSW and Playwright. They come with the first feature that needs them.

## Tasks
- [ ] T1: Create the backend test project with the smoke test and the R16 regression test
  - Area: backend
  - Files: `BE/SmashArena.Tests/SmashArena.Tests.csproj` (new), `BE/SmashArena.Tests/Common/PersonNameHelperTests.cs` (new), `BE/SmashArena.Tests/Api/PublishOutputTests.cs` (new), `BE/SmashArena.sln`
  - Details: net10.0, nullable on, `IsPackable` false; packages `Microsoft.NET.Test.Sdk`, `xunit` 2.9.3 and a compatible `xunit.runner.visualstudio`, exact versions, xUnit `Assert` only. Reference `SmashArena.Api`, so building the solution builds the API first. Add it with `dotnet sln add`. The smoke test needs no database, Docker or network. The publish test runs `dotnet publish` on the API with `--no-build` and the configuration of the test build, into a unique temp folder that it deletes, with a timeout, and shows the publish output on failure.
  - Test first: `PublishOutputTests.cs::Publish_ExcludesDevelopmentSettings` fails because the file is in the output; the smoke test passes
  - Done when: `dotnet test BE/SmashArena.sln` finds both tests and only the publish test fails, for that reason
- [ ] T2: Exclude the dev settings from publish and from the image, and mount them in compose
  - Area: infra
  - Files: `BE/SmashArena.Api/SmashArena.Api.csproj`, `BE/.dockerignore`, `BE/SmashArena.Docker/docker-compose.yml`
  - Depends on: T1
  - Details: in the csproj add `<Content Update="appsettings.Development.json" CopyToPublishDirectory="Never" />`; in `BE/.dockerignore` (the build context is `BE/`) add `**/appsettings.Development.json`, which also keeps it out of build-stage layers; on `smasharena.api` add the volume `../SmashArena.Api/appsettings.Development.json:/app/appsettings.Development.json:ro`. `dotnet run` is unaffected: it reads the file from the project folder.
  - Test first: `PublishOutputTests.cs::Publish_ExcludesDevelopmentSettings` from T1, red before this task
  - Done when: that test passes, the Release publish check under Verify shows only `appsettings.json`, and the compose checks pass or are reported as not run
- [x] T3: Add Vitest to the frontend with one smoke test
  - Area: frontend
  - Files: `FE/package.json`, `FE/package-lock.json`, `FE/vite.config.ts`, `FE/src/shared/utils/cn.test.ts` (new)
  - Details: dev dependency `vitest` 5.x (5.1.2 accepts the repo's Vite 8); script `"test": "vitest run"`; import `defineConfig` from `vitest/config` and set `test.environment` to `node` and `test.include` to `src/**/*.test.{ts,tsx}`. Import `test` and `expect` explicitly (no globals). The test imports `cn` through the `@/` alias, so it also checks the alias.
  - Test first: `cn.test.ts` "AC-4: cn joins only the truthy class names"; `npm run test` fails before the change because the script does not exist
  - Done when: test, lint, typecheck and build all pass in `FE/`
- [ ] T4: Add the frontend test step to verify
  - Area: infra
  - Files: `.claude/spectra.toml`
  - Depends on: T1, T2, T3
  - Details: in `[commands].verify` insert `npm --prefix FE run test` after the typecheck step and before the build. CI reads the same command, so no workflow changes. The file is protected: the guard asks the user, and the PR says why it changed.
  - Test first: N/A, configuration; the check is that the verify output shows the Vitest run
  - Done when: `python .claude/scripts/spectra.py verify --record 0001` passes and its output shows both test runs
- [ ] T5: Update the documents and include the ADR status edits if present
  - Area: infra
  - Files: `docs/architecture/overview.md`, `docs/operations/README.md`, `.claude/rules/backend/testing.md`, `docs/architecture/decisions/0001-layered-monolith-api-and-react-spa.md`, `docs/architecture/decisions/0002-mysql-ef-core-repository-unit-of-work.md`, `docs/architecture/decisions/0003-jwt-in-memory-rotating-refresh-cookie.md`
  - Depends on: T4
  - Details: overview.md: R16 image part fixed with the startup guard still open, test project path, current state of tests and verify; operations: the compose mount; backend testing rule: the real project path. ADRs: only commit the user's own edits. On 2027-01-02 the working tree was clean and all three said `proposed`; if there are still no edits at build time, leave the ADRs alone and say so in the PR.
  - Test first: N/A, documents
  - Done when: no document says that test projects are missing or that the image contains the dev settings, and the PR states whether the ADR edits are included

## Test plan
| Acceptance criterion | Test (file :: name) | Level | Technique / notes |
|----------------------|---------------------|-------|-------------------|
| AC-1 | `BE/SmashArena.Tests/Api/PublishOutputTests.cs :: Publish_ExcludesDevelopmentSettings` | integration | Regression, red before T2. Also asserts that `appsettings.json` is present, so an empty output cannot pass |
| AC-2 | Manual: compose checks under Verify | manual | Needs Docker, which was not found on this machine; no automated test |
| AC-3 | `BE/SmashArena.Tests/Common/PersonNameHelperTests.cs :: Label_ReturnsUserName_WhenDisplayNameIsBlank` | unit | Smoke; null, empty and whitespace names |
| AC-4 | `FE/src/shared/utils/cn.test.ts :: AC-4: cn joins only the truthy class names` | unit | Smoke; truthy and falsy values |

Backend tests carry `[Trait("AC", "AC-n")]`.

## Verify
```bash
python .claude/scripts/spectra.py verify --record 0001

# AC-1, Release build as in the Dockerfile (Git Bash): must list appsettings.json only
TMPDIR_CHECK=$(mktemp -d)
dotnet publish BE/SmashArena.Api/SmashArena.Api.csproj -c Release -o "$TMPDIR_CHECK"
ls "$TMPDIR_CHECK"/appsettings*

# AC-1 and AC-2, on a machine with Docker. "up" applies pending migrations to the local database: ask the user first
docker compose -f BE/SmashArena.Docker/docker-compose.yml config -q
docker build -f BE/SmashArena.Api/Dockerfile -t smasharena-api-check BE
docker run --rm --entrypoint ls smasharena-api-check /app
docker compose -f BE/SmashArena.Docker/docker-compose.yml up -d --build
curl -f http://localhost:5198/healthz
```

## Release and operations
No environment is deployed, so there is no release step, migration or new secret. Locally, the API container now needs the
repository checkout for its dev settings (the compose mount); rebuild it once with `up -d --build`. Images built before
this change still contain the dev settings: delete them and do not push them to a registry.

## Risks and rollback
- The compose API does not start because the mount is wrong: startup validation reports the missing JWT secret in the
  container log. AC-2 stays unproven until someone runs the compose checks; report.md must say so if they were not run.
- The publish test adds time to `dotnet test` or is flaky: `--no-build`, its own output folder and a timeout limit this.
- New packages (xUnit, test SDK, Vitest) are for tests only, and `security / dependency-review` checks them in the PR.
- Rollback: revert the PR. There is no data or schema to restore. Signal: verify is red on `main` or the local stack does
  not start; the project owner decides.

## Plan review
Not run: the quick lane has no separate architect review. A person checks this file before approving it.
