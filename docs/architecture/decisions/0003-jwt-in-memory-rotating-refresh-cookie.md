# ADR-0003: JWT access token in memory and a rotating refresh token in an HttpOnly cookie

- Status: proposed
- Date: 2026-12-30
- Deciders: project owner (to accept)
- Related: overview.md sections 6 and 8 (Security); quality goal 2 (security); BRS F-ACC-01, F-ACC-04, NFR-05

## Context
The template signs users in with ASP.NET Core Identity and issues a 15-minute HS512 JWT access token, returned in the
response body and kept by the SPA in memory only (`FE/src/shared/lib/authSession.ts`). A 30-day refresh token is
stored per user and device GUID in `UserToken`, rotated on every refresh and sent as an HttpOnly, SameSite=Strict
cookie scoped to `/api/v1/auth` (`BE/SmashArena.Api/Controllers/V1/AuthController.cs`,
`BE/SmashArena.BusinessLogic/Services/AuthService.cs`). Permissions travel as `RolePolicy` claims, one policy per
permission. SignalR takes the token as `?access_token=` on `/hubs` only. The BRS adds phone + SMS sign-in for players,
PIN for staff and venue websites on their own subdomains.

## Options considered
| Option | Pros | Cons | Fit with quality goals |
|--------|------|------|------------------------|
| A. JWT in memory + rotating refresh cookie, as built | No token in localStorage (XSS cannot read the refresh token), stateless API, works for SignalR, already working | Access token valid until expiry after deactivation or role change (max 15 min); refresh cookie is per site, so venue subdomains need a cookie domain decision; as built, refresh needs the old access token and so fails after a reload | Good once the refresh gaps in Consequences are fixed |
| B. Server-side session cookie (Identity cookie auth) | Instant revocation, simpler client | Sticky or shared session store, CSRF protection needed on every write, SignalR and future mobile clients less natural | Fair |
| C. External identity provider (OIDC, e.g. a hosted service) | MFA, social sign-in (Zalo, Google: F-ACC-02) out of the box | Cost, vendor lock-in, Vietnamese SMS sign-in support uncertain | Fair now, worth a look for P2 social sign-in |

## Decision
We will keep the JWT access token in memory with a rotating refresh token in an HttpOnly cookie, and add new sign-in
methods (SMS code, staff PIN) as new endpoints that issue the same token pair.

## Consequences
- Easier: one token model for REST and SignalR; new sign-in methods reuse it.
- Harder: revocation is only as fast as the access token lifetime; venue subdomains must share the API origin or a
  parent cookie domain, which needs a CORS and cookie decision in F-SITE-04.
- Harder, as built today: refresh requires the expired access token in the body (`RefreshTokenReq.Token` is required),
  but the SPA keeps that token in memory only. After a page reload it sends `token: null`, refresh fails with
  400 `Common.ValidationFailed`, and the user must sign in again, so the reload flow described in
  `FE/src/api/client.ts` does not work. This must not be "fixed" by putting the access token in storage.
- Weak as built today: the 30-day refresh lifetime slides on every refresh with no absolute session limit, and there is
  no reuse detection (a replayed old refresh token is refused, but the token family of that device is not revoked).
- Follow-up: a refresh that works from the cookie and device GUID alone; an absolute session lifetime; reuse detection
  that revokes all tokens of the device; hash refresh tokens at rest; add rate limiting on `/api/v1/auth/*`; consider
  checking the security stamp on sensitive actions. Tracked as R8 in `docs/architecture/overview.md`.
