---
doc: vision
source: human
status: draft
---

# Product vision: Smash Arena

## Vision
Players in Vietnam find, book and pay for a badminton court in a minute, without calling around. Court owners run their whole
venue on one shared schedule that never double-books. Smash Arena is the platform that connects the two.

## Problem and opportunity
Detail and evidence: `docs/requirements/brs-smash-arena.md` §1.2.
- **Players** call venue after venue to ask which hours are free. They cannot compare price or facilities, and a player
  on their own struggles to find a group at the same level.
- **Fixed groups** rebook every week. When their usual court is taken, they have to find another venue themselves.
- **Court owners** take bookings from phone calls, websites and apps, so they double-book. They cannot see which court is
  free, who is late or who still owes money. They lose money to late cancellations, no-shows, empty daytime courts and
  first-time customers who never come back.
- Today all of this runs on phone calls, chat messages and paper or spreadsheet schedules (assumption).

## Users
| Persona | Goals and tasks | Context (device, situation, constraints) | Pain today |
|---------|-----------------|------------------------------------------|------------|
| Player | Find a free court near them, see exactly which court and hour, pay online, manage their bookings | Phone, often the same day | Calls each venue; cannot compare |
| Fixed group (organiser) | Book the same court every week for many weeks at once | Phone | Rebooks every week; clashes |
| Venue customer | Book directly on the venue's own website | Phone, from the venue's link | Must call the venue |
| Court owner | One schedule for every source; see today's status; set prices, opening hours, staff | Tablet or computer at the counter, phone | Double-bookings, lost money, no overview |
| Counter staff | Check players in, handle walk-ins and phone bookings during a shift | Shared tablet at the venue, PIN login | Paper schedule, no single source of truth |
| Smash Arena team | Approve new venues, pay owners daily, resolve complaints and refunds | Computer | (new role) |

## Goals and success metrics
Targets are proposals until agreed (BRS §1.3).

| Goal (outcome) | Key result / metric | Target | How measured |
|----------------|---------------------|--------|--------------|
| G1 Players book a free court and pay online | Time from opening the app to paid; share of court-picker visits that end in a booking | TBD | Product analytics |
| G2 Fixed groups book many weeks at once | Number of recurring bookings; average sessions per booking | TBD | Booking data |
| G4 Every venue has its own booking website on the shared schedule | Venues with their website on; share of bookings via venue websites | TBD | Booking source |
| G5 Owners run the venue on one tool and lose less money | Double-bookings | 0 | Booking data + audit log |
| G5 | Money lost to late cancellations and no-shows, per month | Falling month on month | Venue reports |
| G6 The Smash Arena team runs the platform | Time to approve a venue; payouts on time; time to resolve a complaint | TBD | Internal tools |
| G3 Solo players find a game (after MVP) | Full games per evening | TBD | Game data |

## Product risks
| Risk | Type (value / usability / feasibility / viability) | How we will test it |
|------|----------------------------------------------------|---------------------|
| Owners keep their phone and paper habits and do not move to the tool | value | Pilot with a few venues; track the share of bookings entered in the tool |
| Two channels book the same slot at the same moment | feasibility | Server-side slot locking, concurrency tests (BRS NFR-02) |
| Payment confirmation and daily payouts go wrong | feasibility | Payment gateway sandbox; idempotent webhooks; reconciliation report |
| The fee model does not cover cost or puts owners off (Q4, Q5 open) | viability | Agree the fee before payments are built; test with pilot venues |
| The court picker is hard to use on a small phone | usability | Test the prototype on phones with real players |

## Scope
- **MVP (P1):** players book and pay (one-off and weekly recurring), with an e-ticket and "My bookings". Each venue gets
  its own booking website on `<venue>.smasharena.vn`. Owners see one schedule for every source, run the day, and set up
  the venue and staff. The Smash Arena team approves venues, pays owners and handles complaints. System SMS messages.
  Full list: BRS §4.
- **Later:** P2 (Zalo/Google login, add-ons, waitlist, games, counter sales, shifts, customers, reports, website editor),
  then P3 (dynamic pricing, AI assistant). See `docs/product/roadmap.md`.
- **Not doing:** splitting the court fee within a group (except games), maps in the assistant, native iOS/Android apps in
  the MVP, other sports, memberships and e-invoices (after MVP). BRS §16.

## Business constraints
- Payments go through a Vietnamese gateway (VietQR, e-wallets, cards); Smash Arena pays owners daily. Fee model still open
  (BRS Q4, Q5).
- Personal data follows Decree 13/2023/NĐ-CP. Card numbers are never stored.
- Vietnamese UI, Vietnam time zone (Asia/Ho_Chi_Minh).
- One owner manages one venue in the MVP.
- Budget and deadline: TBD.
