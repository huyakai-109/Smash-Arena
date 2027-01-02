---
doc: report
source: ai
id: "0001"
verify: pass          # pending | pass | fail   (engine-owned: python3 .claude/scripts/spectra.py verify --record <id>)
verify_run: 2027-01-02T21:39+07:00 local 9ea68c4+dirty exit=0 84s 0001-verify-20270102-213821-998462           # engine-owned: when, where, commit, exit code
qa: pending              # pending | pass | fail   (QA engineer: every criterion verified, exploratory done)
ui_check: n/a            # n/a | pass | fail | skipped  (ux-designer: built UI vs mockups in a browser)
ui_check_reason: ""      # why the UI check was skipped (no browser tool, the app does not start)
review: done          # pending | done
open_issues: 0           # open Important review findings
security_review: done     # n/a | pending | done    (required when risk is high)
accepted: pending        # pending | yes | no      (human only, when [autonomy].merge = "human")
rework: ""               # pending | done  (set by autopilot after the user rejects; the team sets done)
status: open             # open | shipped
pr: ""
merge: ""                # engine-owned: auto when ship enabled auto-merge
---

# Report: Keep dev config out of the API image and add test projects

## Verification
<!-- One row per acceptance criterion (AC-n), plus the verify command, end-to-end, accessibility, performance and
     security checks. Evidence: test file::name, CI run link, screenshot path or a short output excerpt.
     Result: pass | fail. -->
| Check | Evidence | Result |
|-------|----------|--------|
| AC-1 | `PublishOutputTests.cs :: Publish_ExcludesDevelopmentSettings`, red before T2 and green after; the verifier's Release, Release without app host (as in the Dockerfile) and Debug publishes contain only `appsettings.json` | pass |
| AC-1, image content | Not run: no `docker` command on this machine. The user runs it in WSL before the push | not run |
| AC-2 | Not run: needs Docker, same as above. By reading only: the mount source exists, the target matches `WORKDIR /app`, the environment is `Development` | not run |
| AC-3 | `PersonNameHelperTests.cs :: Label_ReturnsUserName_WhenDisplayNameIsBlank`, 3 cases, Debug and Release | pass |
| AC-4 | `cn.test.ts :: AC-4: cn joins only the truthy class names`; exits by itself; `[commands].verify` has the step between typecheck and build | pass |
| Publish test timeout | Limit shortened to 1.5 s for one run: the process is stopped, `TimeoutException` is thrown, no temp folder is left; limit restored to 3 minutes | pass |

## QA
<!-- QA engineer: test design used, regression scope, exploratory testing charter and findings,
     defects found (severity, status). -->

## UI check
<!-- ux-designer, after verify, for features with mockups or frontend tasks: the built UI next to the mockup in a
     browser (Playwright MCP); screenshots in screens/. Important = differs from the approved mockup or fails WCAG.
| Screen and state | Mockup | App | Difference | Severity | Status |
|---|---|---|---|---|---|
| List, empty | screens/mockup-list-empty.png | screens/app-list-empty.png | none | - | - |
-->

## Review
<!-- code-reviewer (code), system-architect (architecture), security-reviewer (security), ux-designer (built UI),
     verifier (each acceptance criterion tried in the running app).
     Severity: Important (must fix before merge) | Nit (optional, at most 5). Status: open | fixed | accepted (reason). -->
| # | Reviewer | Severity | Where | Finding | Status |
|---|----------|----------|-------|---------|--------|
| 1 | code-reviewer | Nit | `docs/architecture/overview.md` Frontend conventions | Script list and CI steps do not name the test step | fixed |
| 2 | code-reviewer | Nit | `.claude/rules/frontend/project.md` Commands | The check command skips the tests | fixed |
| 3 | code-reviewer | Nit | `BE/SmashArena.Tests/Api/PublishOutputTests.cs` | A publish timeout hides the publish output | fixed |
| 4 | code-reviewer | Nit | `BE/SmashArena.Docker/docker-compose.yml` | A missing settings file makes Docker create a directory with its name | fixed |
| 5 | security-reviewer | Nit | `BE/.dockerignore` | `SmashArena.Api.http` holds a dev password and reached the build stage, not the final image | fixed |
| 6 | security-reviewer | Nit | `docs/operations/README.md` | Old Docker build cache also holds the dev settings | fixed |
| 7 | security-reviewer | Nit | `FE/package-lock.json` | tinybench 6.2.7 (dev only, through Vitest) was published on 2027-01-02; nothing suspicious found | accepted (integrity and provenance checked; the user may wait a few days or lock 6.2.6) |
| 8 | security-reviewer | Nit | existing code | Existed before, for separate changes: no guard against `Development`, compose ports on 0.0.0.0, advisories for AutoMapper, Microsoft.Bcl.Cryptography and MySqlConnector | accepted (out of scope) |

## Acceptance
Checked by the orchestrator against the request in tasks.md (quick lane: there is no spec.md).
- AC-1, AC-3 and AC-4 are met, with the evidence above. The image content itself is not checked yet.
- AC-2 is not proven: the user runs the Docker checks in WSL before the push.
- ADR status edits: not included, there were none in the working tree.
- Not ready to merge until the Docker checks pass and the AC-2 row is updated.

## Release
- Version: none; the product has no release yet. Changelog: the API image no longer contains the development settings;
  backend and frontend have test projects, and `verify` runs both.
- PR title: `fix(0001): keep dev config out of the API image and add test projects` (body: `Spectra-Change: 0001`).
- Deploy: nothing to deploy and no migration. No environment exists and every `[deploy]` command is empty.
- Before the push: the user runs the Docker checks from tasks.md > Verify in WSL (image content, compose start).
- After the merge, on each developer machine: rebuild the API container with `up -d --build` and delete older API images.
- Watch: the API container log on the first start. An error about a missing JWT secret means the settings mount failed.
- Rollback: revert the PR and rebuild the container. No data or schema to restore. The project owner decides.

## Decisions and assumptions
| When | Question | Decided by | Decision | Why |
|---|---|---|---|---|
| 2027-01-02 | How does local compose get its dev settings once the image lacks the file? | orchestrator (plan, T2) | Read-only mount of `appsettings.Development.json` from the checkout | Without it startup validation stops the API; a mount avoids a second copy of the values |
| 2027-01-02 | Where does the backend test project live? | user request | `BE/SmashArena.Tests`, not `BE/tests/` as overview.md said | The request names the path; overview.md and the rules are updated |
| 2027-01-02 | Is one backend smoke test enough? | orchestrator (plan, T1) | Also add the publish output test | The project rules start every bug fix with a failing test |
| 2027-01-02 | Files changed outside tasks.md: `.claude/rules/backend/project.md`, `.claude/rules/frontend/project.md` | orchestrator | Command lines updated | They gave the old test path and a check command without the tests |
| 2027-01-02 | Are the ADR status edits included? | orchestrator | No | ADRs 0001-0003 had no edits in the working tree when T5 was built |
| 2027-01-02 | Who runs the Docker checks and the push? | user | The user, in WSL | No `docker` command on this machine; the run stops before the push |

## Autopilot log
- 2027-01-02T21:04+07:00 Autopilot started (risk low).
- 2027-01-02T21:16+07:00 BLOCKED: The user declined the T4 edit to [commands].verify in .claude/spectra.toml. Options: (a) retry the edit, (b) the user adds 'npm --prefix FE run test' themselves, (c) drop T4 and AC-4 from the plan and approve it again.
- 2027-01-02T21:17+07:00 Autopilot started (risk low).
- 2027-01-02T21:39+07:00 BLOCKED: The user runs the Docker checks (image content and compose start, AC-2) in WSL and pushes. Do the checks pass?
