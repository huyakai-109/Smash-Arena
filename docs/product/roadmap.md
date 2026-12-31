---
doc: roadmap
source: human
---

# Roadmap: Smash Arena

<!-- Written by people (manager, product owner). Outcome themes, not feature lists; dates only for real commitments.
     Each item becomes a feature: python3 .claude/scripts/spectra.py new <slug>. -->

Feature codes refer to `docs/requirements/brs-smash-arena.md` §4. Now = MVP (P1), Next = P2, Later = P3.

| Now | Next | Later |
|-----|------|-------|
| **Accounts and roles:** phone + SMS code for players; password for owners; PIN for staff; Smash Arena team accounts (F-ACC-01, 03–06) | **Easier sign-in:** Zalo and Google (F-ACC-02) | **Dynamic pricing** by occupancy (F-OPS-08) |
| **Venues join the platform:** owner applies, team approves with a checklist, owner sets up hours, courts, prices, photos and staff (F-OPS-13, F-PLT-01, F-OPS-10, F-OPS-11) | **More from each booking:** add-ons, waitlist when full, rebook a past session (F-BKG-04, 09, 10) | **AI assistant** for players, venue websites, owners and the team (F-AI-01, 02) |
| **Find and book a court:** search, court picker, several courts at once, weekly recurring, hold and pay, e-ticket, My bookings (F-BKG-01–03, 05–08) | **Games:** browse, join and open games (F-GAM-01, 02) | |
| **One schedule for the venue:** Today view, full-day schedule from every source, phone bookings, blocked slots (F-OPS-01–04) | **Run the counter:** sales, shifts and cash reconciliation, customers, stock (F-OPS-05–07, 12) | |
| **Venue website:** venue page, book and pay on it, `<venue>.smasharena.vn` (F-SITE-01, 02, 04) | **Owner insight:** weekly report and "where the money leaks" (F-OPS-09); website editor (F-SITE-03) | |
| **Money and trust:** daily payouts to owners, complaints and refunds (F-PLT-02, 03); system SMS (F-NTF-01) | | |

Order inside Now: accounts and venue setup → booking and schedule → payments → venue website → payouts and complaints.
Open decisions Q1–Q19 (BRS §12) are settled when the feature that needs them is specified.
