---
paths:
  - "FE/src/**/*.{ts,tsx,css}"
---
# Frontend project rules (Smash Arena)

These add to `react.md`, `data.md` and `testing.md`. Where they differ, the stack here wins until the design says
otherwise: this repo uses React Router (not TanStack Router), Tailwind (not Ant Design) and oxlint (not ESLint).

## Always
- Call the API only through `src/api/client.ts` (`request`, `requestMultipart`, `requestBlob`); catch `ApiError`.
- Keep the access token in memory (`setAccessToken`); never in storage, a URL or a log.
- Put routes in `src/app/router.tsx`; wrap protected ones in `RequireAuth` and `RequirePermission`. The API still checks.
- Put new code in `src/features/<feature>/` (api, components, page). Shared code goes in `src/shared`; import with `@/`.
- Style with Tailwind utilities that use token names (`bg-surface`, `text-fg`, `border-border`). Add colours, radii or
  shadows only in `src/styles/tokens.css`, with a dark value. Join classes with `cn()`.
- Make touch targets at least 44 px and keep a visible focus ring (NFR-08).
- Show UI text in Vietnamese. Format money `157.500đ`, time `19:00`, date `24/12` with shared `Intl` helpers; take
  time and the zone (Asia/Ho_Chi_Minh) from the server, not the device clock.
- Open the SignalR connection (`createNotificationConnection`) in a hook with cleanup, only on pages that need it.
- Lazy-load each route (`lazy` in the router) to hold the bundle budget.
- Read settings from `import.meta.env.VITE_*` in one place; a `VITE_` value is public.

## Never
- Never call `fetch` outside `src/api/client.ts`; never add axios.
- Never import `src/app` or a feature from `src/shared` or `src/api`; never import one feature from another (oxlint
  enforces this; for a sibling, move the code to `shared`).
- Never hard-code a hex colour or a pixel radius in a component.
- Never render API text with raw HTML.

## Example
```tsx
// BAD
<button className="h-7 bg-[#2563eb]" onClick={() => fetch('/api/v1/bookings')}>Book</button>
// GOOD
<button className="min-h-11 bg-primary text-primary-fg" onClick={() => create.mutate(values)}>Dat san</button>
```

## Commands
- Check: `npm --prefix FE run lint && npm --prefix FE run typecheck && npm --prefix FE run test && npm --prefix FE run build`
- Run: `npm --prefix FE run dev` (port 5173, must match the API CORS list).
- Details: `docs/architecture/overview.md` > Frontend conventions.
