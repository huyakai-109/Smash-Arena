---
paths:
  - ".github/**"
  - "BE/SmashArena.Docker/**"
  - "BE/SmashArena.Api/Dockerfile"
  - "BE/.dockerignore"
  - ".claude/spectra.toml"
---
# Infra rules (CI, containers, compose)

## Always
- Pin every GitHub Action to a full commit SHA with the version in a comment; pin new base images by digest.
- Keep one pipeline: lint, type check, tests, build once, scan, publish; promote the same image digest to each environment.
- Keep `spectra-check / spectra-gate`, `spectra-check / verify`, `security / secrets`, `security / sast` and
  `security / dependency-review` working; renaming a job renames the required check, so tell the user first.
- Set `permissions:` per workflow with the least access (default `contents: read`); use OIDC for cloud access.
- Run containers as a non-root user; keep the Dockerfile multi-stage with the build context at `BE/`.
- Keep the compose stack development only: credentials in it are local values and must never appear elsewhere.
- Put config in environment variables (`Section__Key`) and secrets in a secret manager, referenced by name only.
- Order a migration step before the new API version starts; `AutoMigration` stays false outside Development.
- Put a plan summary or a pipeline run in report.md for every infra change; write the rollback steps in report.md > Release.
- After editing `docker-compose.yml`, run `docker compose -f BE/SmashArena.Docker/docker-compose.yml config` to validate it.

## Never
- Never run `apply`, `destroy`, `publish`, `helm upgrade` or a deploy on a shared environment; people run them.
- Never edit `.github/workflows/` or `.claude/spectra.toml` without saying why in the PR; the guard asks the user.
- Never read, print or commit secret values (`.env*`, keys, tfstate); never put a real secret in compose or a workflow.
- Never fill `[deploy].production` with a command that skips the production environment protection.
- Never use `pull_request_target` with a checkout of PR code, or interpolate PR text (`${{ github.event.* }}`) into a `run:` line.

## Example
```yaml
# BAD: tag can move, PR title goes into the shell
- uses: actions/checkout@v4
- run: echo "${{ github.event.pull_request.title }}"
# GOOD: pinned SHA, untrusted text through env
- uses: actions/checkout@11d5960a326750d5838078e36cf38b85af677262 # v4.4.0
- env:
    TITLE: ${{ github.event.pull_request.title }}
  run: echo "$TITLE"
```

## Commands
- Validate compose: `docker compose -f BE/SmashArena.Docker/docker-compose.yml config -q`
- Build the image: `docker build -f BE/SmashArena.Api/Dockerfile BE`
- Verify like CI: `python .claude/scripts/spectra.py verify --ci`
- Details: `docs/architecture/overview.md` > Delivery pipeline, Operations; `docs/operations/README.md`.
