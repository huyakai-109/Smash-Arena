---
doc: brs
source: human
status: approved
---

# BRS: Smash Arena, a badminton court booking platform

| | |
|---|---|
| Document | Business Requirements Specification, input for building the web app |
| Version | 1.0 |
| Status | **Approved** by the project owner, 30/12/2026 |
| Date | 30/12/2026 |
| Sources | UI prototype `cau-bay-web/` (17 screens), `QUY-TAC.md` (rules agreed with the project owner) |

**How to use this document**

- The prototype only tells us **which features to build**. This BRS describes the business; it does not bind the technology, file names or code of the prototype.
- Each feature has a code `F-<module>-<number>` with a user story, rules and acceptance criteria. Technical specs and build tasks refer back to these codes.
- Priority: **P1** = required for the first release (MVP); **P2** = right after the MVP; **P3** = later. These are proposals; the project owner confirms them in section 4.
- **[Added]** marks a feature the prototype has no screen for, but the real app needs in order to work.
- Numbers marked **(not final)** are placeholder values; the decisions still to be made are listed in section 12.
- The product UI is in Vietnamese (NFR-11). Quoted UI text is given in English here, with the Vietnamese wording in brackets where the exact copy matters.

---

## 1. Product overview

### 1.1 What Smash Arena is

Smash Arena is a badminton court booking platform with four parts that share one court schedule:

1. **Smash Arena for players**: find, compare and book courts across many venues; book a weekly recurring slot; join games.
2. **A website for each venue**: every venue gets its own branded booking page.
3. **Operations tools for court owners**: one schedule for every booking source, today's court status, counter sales, shifts, customers, pricing, reports.
4. **Tools for the Smash Arena team**: approve new venues, pay court owners, handle complaints.

### 1.2 Problems to solve

| Who | Problem |
|---|---|
| Players | Have to call each venue to ask for free hours; cannot compare price and facilities; a player on their own struggles to find a group at the same level. |
| Fixed groups | Rebook every week; when their usual court is taken, they have to find another venue themselves. |
| Court owners | Take bookings from many sources (phone, web, apps), so they double-book; do not know which court is free, who is late or who still owes money; lose money to late cancellations, no-shows, empty daytime courts and new customers who never come back. |

### 1.3 Goals and proposed metrics

| Code | Goal | Proposed metric (to be agreed) |
|---|---|---|
| G1 | Players book a free court, know exactly which court number, and pay online | Time from opening the app to paying; share of court-picker visits that end in a booking |
| G2 | Fixed groups book many weeks at once | Number of recurring bookings; average sessions per booking |
| G3 | Solo players find a game | Number of full games per evening |
| G4 | Every venue has its own website on the shared schedule | Venues with their website on; share of bookings through venue websites |
| G5 | Owners run the venue on one tool and lose less money | Double-bookings (target 0); money lost to late cancellations and no-shows falling month on month |
| G6 | The Smash Arena team runs the platform | Time to approve a venue; payouts on time; time to resolve a complaint |

## 2. Users and roles

| Role | Description | Sign-in |
|---|---|---|
| Guest | Not signed in. Searches courts, views free hours, views games, asks the assistant | None |
| Player | Books, pays, manages bookings, joins and opens games on Smash Arena | Phone number + 6-digit SMS code; or Zalo, Google |
| Venue customer | Books through one venue's own website. Same account as a player (linked by phone number) | Phone number + SMS code |
| Court owner | Manages one venue (possibly several later) | Phone number or email + password |
| Counter staff | Works shifts at the venue | Picks their name + 4-digit PIN, on the venue's signed-in device |
| Smash Arena team | Runs the platform | [Added] Internal account with roles |

### 2.1 Permission matrix (proposed, to be agreed)

| Action | Guest | Player | Staff | Owner | Smash Arena team |
|---|---|---|---|---|---|
| Search courts, view free hours and prices | ✓ | ✓ | | | |
| Book, pay, reschedule, cancel own bookings | | ✓ | | | |
| Join a game, open a game | | ✓ | | | |
| View the venue schedule with customer names | | | ✓ | ✓ | ✓ (when handling a complaint) |
| Check customers in, release a court, walk-in, open a drop-in game | | | ✓ | ✓ | |
| Sell items, take payment, close a shift | | | ✓ | ✓ | |
| Block slots, add phone bookings | | | ✓ | ✓ | |
| View customers, send messages, set the "must pay in full" flag | | | | ✓ | |
| Change prices, dynamic pricing | | | | ✓ | |
| View revenue reports | | | | ✓ | |
| Edit the website, turn on "Show on Smash Arena" | | | | ✓ | |
| Manage staff, items, venue details | | | | ✓ | |
| Approve venues, pay owners, resolve complaints | | | | | ✓ |

## 3. Business concepts

| Concept | Meaning |
|---|---|
| Venue | One business, e.g. "Lá Phong". Has several **courts** (prototype: 8). |
| Court | One playing surface, numbered 1, 2, 3... May be a **tournament court** (with a surcharge). |
| Slot | The smallest bookable unit: **30 minutes**. |
| Reservation | One court, one day, one continuous time range. Has a **source**: Smash Arena, venue website, phone booking, blocked by venue. |
| Order | One person's booking: one or more courts at the same time, plus add-ons. A recurring order has several **sessions**. |
| Session | One play date inside a recurring order (one week). |
| Recurring booking | Repeats every week: same weekday, same time, for N weeks. |
| Peak hours | From 17:00. Before 17:00 is off-peak. |
| Hold | A temporary lock on the selection while the customer pays. |
| Waitlist | Players waiting for a fully booked time range; notified when someone cancels. |
| Game | A session open to strangers, priced per person. A drop-in game is opened by the owner on a free court. |
| Occupancy | Share of slots booked in a time band, over the last 4 weeks. |
| Shift | One counter session of a staff member, from clock-in to closing the shift. |

## 4. Feature map and proposed priorities

| Module | Code | Feature | Priority |
|---|---|---|---|
| **A. Accounts** | F-ACC-01 | Sign in and sign up with phone number + SMS code | P1 |
| | F-ACC-02 | Sign in with Zalo, Google | P2 |
| | F-ACC-03 | Player profile: name, level | P1 |
| | F-ACC-04 | Owner sign-in (password), staff sign-in (PIN) | P1 |
| | F-ACC-05 | [Added] Owner forgot / change password | P1 |
| | F-ACC-06 | [Added] Smash Arena team accounts and roles | P1 |
| **B. Find and book** | F-BKG-01 | Search courts by district, date, time, duration; filter, sort | P1 |
| | F-BKG-02 | Visual availability and court/time picker | P1 |
| | F-BKG-03 | Book several courts at the same time | P1 |
| | F-BKG-04 | Buy or rent add-ons when booking | P2 |
| | F-BKG-05 | Weekly recurring booking | P1 |
| | F-BKG-06 | Hold and payment | P1 |
| | F-BKG-07 | E-ticket and check-in code | P1 |
| | F-BKG-08 | My bookings: view, copy, reschedule, cancel, skip a session | P1 |
| | F-BKG-09 | Waitlist when a time is full | P2 |
| | F-BKG-10 | Rebook from a past session | P2 |
| **C. Games** | F-GAM-01 | Browse and filter games, join, leave | P2 |
| | F-GAM-02 | Open a game from a booked court | P2 |
| **D. Assistant** | F-AI-01 | Q&A assistant for players and venue websites | P3 |
| | F-AI-02 | Assistant for owners and the Smash Arena team | P3 |
| **E. Venue website** | F-SITE-01 | Venue page: intro, booking, price list, directions | P1 |
| | F-SITE-02 | Book and pay on the venue website | P1 |
| | F-SITE-03 | Owner edits the look, previews, saves | P2 |
| | F-SITE-04 | Own subdomain `<venue>.smasharena.vn` | P1 |
| **F. Venue operations** | F-OPS-01 | Today: status of every court and tasks to handle | P1 |
| | F-OPS-02 | Full-day schedule merging every source, filter by source | P1 |
| | F-OPS-03 | Add, edit, cancel phone bookings on the schedule [Added] | P1 |
| | F-OPS-04 | Block slots (maintenance) | P1 |
| | F-OPS-05 | Counter: sell items, take payment per court or walk-in customer | P2 |
| | F-OPS-06 | Shifts: clock in, close shift, cash reconciliation | P2 |
| | F-OPS-07 | Customers: segments, details, "must pay in full" flag, messages | P2 |
| | F-OPS-08 | Occupancy-based (dynamic) pricing | P3 |
| | F-OPS-09 | Weekly report and "where the money leaks" | P2 |
| | F-OPS-10 | [Added] Venue setup: details, opening hours, number of courts, base price, surcharges, photos | P1 |
| | F-OPS-11 | [Added] Staff management: add, lock, set PIN, assign shift | P1 |
| | F-OPS-12 | [Added] Item management: add item, price, restock | P2 |
| | F-OPS-13 | [Added] Apply to join Smash Arena: submit application, add missing items on request | P1 |
| **G. Smash Arena team** | F-PLT-01 | Approve new venues against a checklist | P1 |
| | F-PLT-02 | Daily payouts to owners | P1 |
| | F-PLT-03 | Handle complaints and refunds | P1 |
| **H. Notifications** | F-NTF-01 | System messages: SMS code, ticket, reminders, waitlist, reschedule, cancel | P1 |

**Proposed MVP (P1):** players can book and pay (one-off and recurring); venue websites take bookings; owners see one schedule and run the day; the Smash Arena team approves venues, pays owners and handles complaints.

---

## 5. Detailed requirements: A. Accounts

### F-ACC-01 Sign in and sign up with phone number (P1)

**User story.** As a player, I want to sign in with my phone number, without a password, so I can book quickly.

**Flow**
1. Enter a Vietnamese phone number (+84, 9 digits after the country code). The system drops a leading 0 or 84 and displays the number with spaces.
2. Tap "Get code by SMS" ("Nhận mã qua SMS"). The system sends a **6-digit code**. A number without an account gets a new one.
3. Enter the code; it is checked automatically once 6 digits are in.
4. First time: go to F-ACC-03. Otherwise: return to the previous page, or to payment if a booking is in progress.

**Rules**
- Resend the code after **42 seconds** (proposal: 60 seconds, to be agreed), with a countdown. The number can be changed at the code step.
- [Added] The code expires after 5 minutes; 5 wrong attempts lock code sending for 15 minutes (to be agreed).
- With a booking in progress, the sign-in screen shows the order summary again (venue, court, time, amount) and the final button is "Continue to payment" ("Tiếp tục thanh toán").
- Terms line: the phone number is used only to hold the court and to notify about changes; continuing means accepting the terms of use.
- On a venue's own website the title is "Customer of <venue name>". If the customer **has booked this venue by phone with that number before**, their past bookings are already in the account.

**Acceptance criteria**
- A number missing digits shows "The phone number needs 9 digits after +84." ("Số điện thoại cần đủ 9 số sau +84.") and no code is sent.
- A correct code signs in; a wrong code shows an error and allows another try.
- With an unpaid order in progress, signing in goes straight to that order's payment.

### F-ACC-02 Sign in with Zalo, Google (P2)
- Only on Smash Arena, not on venue websites.
- The first time still requires a phone number to hold courts and receive messages (to be agreed: whether the number must be verified).

### F-ACC-03 Player profile (P1)
- **Name**: used by the counter to call the customer on arrival. Required.
- **Level**: Beginner, Intermediate, Advanced. Used to suggest games.
- The header shows the signed-in name; tapping it opens My bookings.

### F-ACC-04 Owner and staff sign-in (P1)
- The screen has two choices: **Court owner** and **Counter staff**.
- Owner: phone number or email + password.
- Staff: pick their name from the venue's staff list (with shift, e.g. "Hương, evening shift") + **4-digit PIN**, button "Start shift" ("Vào ca"). Starting a shift opens a new shift (F-OPS-06).
- The player sign-in page links to "Are you a court owner? Go to management".

### F-ACC-05 Owner forgot / change password [Added] (P1)
- Reset the password with a code sent to the registered phone number or email.

### F-ACC-06 Smash Arena team accounts [Added] (P1)
- Internal sign-in with roles: venue approval, accounting (payouts), customer care (complaints). Every action is logged (who, when, what).

---

## 6. Detailed requirements: B. Find and book

### F-BKG-01 Search courts (P1)

**User story.** As a player, I want to see right away which venues have a court at the time I want, with price and facilities, so I can choose quickly.

**Search criteria**
- District, date, start time, duration (30 minutes to 4 hours).
- Default: today (tomorrow if today's booking hours are over), 19:00, 1 hour.
- The time list hides today's past times. Dates more than 7 days ahead are picked from a month calendar.

**Filter and sort**
- Quick filters, each toggled independently: Air-conditioned, Mat floor, Free parking, Under 110k (price threshold to be agreed).
- Sort: Nearest first (default), Cheapest first, Most courts free first. Venues with **no free court always go last**.

**Results**
- Each venue: photo, name, distance, district, floor type, air-conditioning or fans, parking, **price for the selected time range**, number of free courts ("3 courts left", "1 court left", "Full").
- List header: "7 venues with courts, Today 24/12, 19:00 to 20:00".
- Selecting a venue shows a quick view: the venue's **court layout** (free courts tappable, booked ones dimmed), "At 19:00 courts 3, 5, 6, 8 are free", a strip of about 10 nearby times with the number of free courts at each, and a button "View schedule, book".
- Tapping a free court or "View schedule, book" opens F-BKG-02 with the date, time, duration and selected court.
- No results: "No court matches", suggesting fewer filters or another time.

**Acceptance criteria**
- A venue counts as "has courts" only if at least one court is free for the **whole** selected time range.
- The displayed price is the server-calculated price for exactly that time range (including off-peak and peak parts).
- Only venues that are approved and have "Show on Smash Arena" turned on are shown.

### F-BKG-02 Pick court and time (P1)

This is the most important screen of the product. It is shared by Smash Arena and the venue websites.

**User story.** As a player, I want to drag to pick a time and see right away which court numbers are free, so I can choose the court I like on one screen.

**Required layout (the core idea of the product, must be kept)**
- **A top-down view of the courts in the centre**, with a **time ring around it** from opening to closing time.
- The time ring, the selected time, the day row and the court row must **fit on one screen**, on both desktop and phone.

**Picking a time**
- Drag the middle of the range to move it; drag the round handles to change the duration. Works with mouse, touch and keyboard (arrows move 30 minutes, Shift changes the duration).
- −/+ buttons change the duration in 30-minute steps, from 30 minutes to **6 hours** (not final), never past closing time.
- Each 30-minute cell on the ring is coloured by the number of free courts: **green** 3 or more, **yellow** 1–2, **red** none. Past cells are dimmed. There is a colour legend and a "Now" mark when viewing today.
- The centre of the ring shows the selected range and a status line: "All 8 courts free", "Courts 4, 7 free", "No court is free for this whole 1 h 30", or "Before 20:30 has passed, cannot book".
- A row of the next **7 days** for quick picking (days whose booking hours are over are locked); "Other date" opens a month calendar.

**Picking a court**
- Must state exactly **which court numbers** are free, not just "many courts left".
- The layout shows only court numbers. Booked courts are dimmed and not tappable; the selected court is highlighted.
- Below the layout is the **court row**: a free court says "Free until 22:30"; a booked court says "Free at 20:00"; with no free time left, "Full all day".
- Tapping a **booked** court in the court row **jumps the range to when that court is free** (searching later first, earlier only if none) and selects that court.
- Opening the screen without a selected court preselects a free court.
- "Look from court N": a photo from the end of the selected court (P2).

**Day and night look**
- Follows **the time the customer is selecting**, not the current time. If the midpoint of the range is from **18:00** on (or before about 6:00), it is night.
- Day: cream background, daytime photos. Night: no sunlight, indoor lights spilling out, warm charcoal tones, no navy.

**Summary panel**
- No court selectable: state the reason ("No court selected", "Court 3 is booked at this time", "Fully booked at this time") and a suggestion; hide the book button. When full, show "Notify me when a court frees up" (F-BKG-09).
- Selected: court, time range, weekday and date, duration, price breakdown (F-BKG-03, 04, 05), **Total**, cancellation deadline, button "Book court" or "Book N sessions".
- On phones, the total and the book button sit in a sticky bar at the bottom.
- Header: venue name, district, distance, opening hours, facilities, off-peak and peak prices ("75k per hour, from 17:00 105k").

**Acceptance criteria**
- No past cell can be selected (BR-01).
- The list of free courts always matches the server schedule at viewing time; if a court has been taken by the time the user taps book, say so and let them choose again.
- Book: not signed in → F-ACC-01; signed in → F-BKG-06.

### F-BKG-03 Book several courts at the same time (P1)
- The summary panel has "Add a court at the same time": pick more free courts. At least one court always remains.
- Amount = sum of each court's price (each court may have a different surcharge).

### F-BKG-04 Buy or rent add-ons when booking (P2)
- The catalogue is set by the venue (F-OPS-12). Example: racket rental 30,000đ each, tube of 12 shuttlecocks 260,000đ, bottled water 10,000đ.
- Quantity with −/+. Recurring orders: the quantity applies to **each session**.
- Add-ons bought are visible to the counter on that court's bill when the customer arrives.

### F-BKG-05 Weekly recurring booking (P1)

**User story.** As the organiser of a fixed group, I want to book the same time every week for many weeks at once, so I don't have to rebook and don't risk losing the court.

**Flow**
1. Turn on "Repeat every week". When off, it still shows the benefit "10% off from 4 sessions".
2. Pick the number of weeks with −/+: default **4**, from **2** to **12** (not final).
3. The system lists every session (weekday, date, court, time):
   - A week where the selected court is booked: **switch automatically to another free court at the same time**, with the reason ("Court 4 is booked").
   - A week where **the whole venue is full** at that time: suggest up to 3 nearest times with a free court (±30, ±60, ±90 minutes); **by default skip that week**.
   - Booking several courts and that week has too few free: show "Not enough free courts", skipped by default.
4. The customer can change each session: another court, the nearest time, or "Skip this week" (not charged).
5. If another court is free in more weeks than the selected one, suggest: "Use court 7, free 4 of 4 weeks" (only when booking one court).

**Rules**
- **10%** off the total court price with **4 or more** sessions actually played (not final), rounded to 500đ. Below that, show "10% off needs 4 sessions, you have 3".
- Summary note: number of weeks with a changed court, number of skipped weeks.
- Summary: "Every Thursday, from 7/1 to 28/1".
- The last session may go beyond the furthest advance-booking limit (not final, section 12).
- One recurring order uses **one ticket code** for all sessions.

**Acceptance criteria**
- Example: 4 weeks, court 4, 19:00–20:30, 105k/hour from 17:00 → 157,500đ per session; 4 sessions = 630,000đ; after discount = 567,000đ. Skipping 1 week leaves 3 sessions, no discount.
- No session may be booked into a taken slot.

### F-BKG-06 Hold and payment (P1)

**User story.** As a player, I want to pay online in a way I'm used to, and have the court held while I pay.

**Flow**
1. Tap book → the server **holds the slots for 10 minutes** (not final). The payment screen counts down "Court held for another 9:59".
2. Booker: name, phone number (prefilled, editable).
3. Choose **how much to pay**:
   - **Pay in full**: "Just show up and play".
   - **Deposit one third** (not final), rounded to 1,000đ; the rest paid at the counter.
   - **Pay per session** (recurring orders only): pay the first session to hold the schedule; each later session is paid one day before.
4. Choose **how to pay**: VietQR, e-wallet, bank card.
5. VietQR: show the QR code, amount, and transfer note with the order code ("SMASH 4827"). When the money arrives, **switch to the ticket automatically**. Offers "I have transferred" and "Change payment method".
6. Paid → F-BKG-07.

**Rules**
- **One booker pays the whole amount. No splitting the cost across the group.** (agreed)
- The order panel always shows: court photo, venue + court, time, date, duration, list of sessions (if recurring), order total, **pay now**, remaining amount, cancellation deadline.
- "Pick another court" returns to the picker with the previous selection.
- After 10 minutes without payment: release the slots and ask the customer to choose again. Money arriving after release: [Added] if the slots are still free, hold them again and confirm the order; if taken, refund automatically (to be agreed).
- A customer flagged by the owner as "must pay in full when booking" (F-OPS-07) gets no deposit option.

**Acceptance criteria**
- The server recalculates the price and rechecks availability both when holding and when confirming payment.
- Two people holding the same slot: only the first succeeds; the second sees "This court was just booked".
- An order becomes "paid" only when the payment gateway confirms the money has arrived.

### F-BKG-07 E-ticket (P1)
- The "Booked" screen and My bookings show: time, date, venue, court, distance, **QR code and number code** for check-in, amount paid and amount still owed.
- Recurring order: lists the sessions, one shared code.
- The ticket is **sent by message** (F-NTF-01).
- Shortcuts after booking: "View my bookings", "Short of players, open a game".
- The counter scans the code or types the number to check in (F-OPS-01).

### F-BKG-08 My bookings (P1)

**Upcoming**
- Tickets for upcoming sessions.
- **Copy time and address** to send to the group.
- **Reschedule**: same court, same duration, pick from free times nearby (±2 hours) on the same day. **One free reschedule** (scope not final, section 12).
- **Cancel**: show the refund amount per BR-05 first, button "Cancel this session", suggestion "Open a game for others to join". After cancelling, say the money returns to the account in 1–2 days.

**Recurring**
- List the remaining sessions. Each has "Skip this session" / "Play again".
- Skipping 6 hours or more before: pay-per-session → that session is not charged; prepaid → that session is refunded.
- [Added] Cancel the whole recurring schedule (rules to be agreed, section 12).

**Played**
- Past sessions, each with "Book again" (F-BKG-10).

**Acceptance criteria**
- Reschedule, cancel and skip all update the shared schedule immediately; when slots are released, people on the waitlist are notified.

### F-BKG-09 Waitlist (P2)
- When a time is full: "Notify me when a court frees up" [Added: the prototype has no sign-up button yet].
- In My bookings: venue, weekday, time range, position ("You are number 2"), "Leave waitlist".
- When someone cancels: the first person is **held the court for 10 minutes**, gets a message, taps "Take the court" and pays within 10 minutes. After that it passes to the next person.

### F-BKG-10 Book again (P2)
- From a past session, "Book again" opens that venue's court picker.

---

## 7. Detailed requirements: C. Games, D. Assistant

### F-GAM-01 Join a game (P2)
- List of **tonight's games** (to be agreed: tonight only or the coming days too): time, duration, venue, distance, level, note ("Mixed doubles, need one woman"), spots taken, spots left, **price per person**.
- Filter by level: All, Beginner, Intermediate, Advanced. Suggestions based on the profile level.
- **Join game**, **Leave game**. A full game cannot be joined.
- Also shows drop-in games opened by owners (F-OPS-01).

### F-GAM-02 Open a game (P2)
- Can only be opened from one's own booked and paid order.
- Choose how many extra players are needed (2, 3, 5). Price per person = court price / (players needed + organiser), rounded up to 1,000đ.
- The organiser has "Close game".
- Players who join **pay the organiser at the venue**, as in the prototype. This is the exception to the "no splitting" rule: to be agreed whether Smash Arena collects it (section 12).

### F-AI-01, F-AI-02 Assistant (P3)
- The assistant button is on every screen for players, venue websites, owners and the Smash Arena team.
- **Questions and answers only, answers as lists, no map.** (agreed)
- Each screen has its own greeting and 3 suggested questions. An answer may contain: text, a list of venues (name, distance, courts left, price, "Cheapest"/"Nearest" tag), a list of label–value rows, and one action button ("Book Bình Minh").
- Scope by where it is used:
  - Search: knows every venue's schedule; compares two venues (including parking fees), how many courts a group of N needs (about 6 people per court), search by price, distance.
  - Court picker, Payment, My bookings, Games: answers about the venue, order, schedule or game being viewed.
  - Venue website: **answers only about that venue**.
  - Owners, Smash Arena team: may see internal data (free hours, customer sources, draft messages, pending applications, payouts, urgent complaints).
- The assistant only reads data from the system (prices, schedules, rules) and never makes up numbers. When it does not know, it says so and offers to pass the customer to venue staff.

---

## 8. Detailed requirements: E. Venue website

### F-SITE-01 Venue page (P1)
- Address `<venue>.smasharena.vn` (F-SITE-04). **Different from Smash Arena in colour, font and page frame.**
- Sections: header (venue name, Book, Prices, Directions, Sign in), cover photo, greeting, phone number for phone bookings, **Book**, **Price list**, footer (address, opening hours).
- **The price list is generated from the venue's price data**, not typed by hand: standard court 1 hour and 30 minutes, tournament court, before and from 17:00, recurring discount.

### F-SITE-02 Book and pay on the venue website (P1)
- Reuses F-BKG-02 (court and time picker) and F-BKG-05 (recurring booking), for that venue only.
- Selection bar: court, time, date or number of sessions, amount, button "Book this court" / "Book N sessions".
- [Added] Payment in the venue's branding, same rules as F-BKG-06 (the prototype stops at "Held for 10 minutes").
- Orders have the source "Venue website".

### F-SITE-03 Owner edits the website (P2)
- Edit: **venue name** (max 26 characters), **greeting** (max 28), **main colour** (from a preset palette), **cover photo** (from the venue's photos).
- Toggles: **Price list**, **Assistant answers customers**, **Show the venue on Smash Arena** (new customers find it next to other venues; the schedule is shared either way).
- **Live preview** while editing; shows the address generated from the name (accents removed, the word "Cầu lông" dropped).
- "Save design" updates the live website.

### F-SITE-04 Own subdomain (P1)
- Each venue has a unique subdomain `<venue>.smasharena.vn`. [Added] Renaming the venue does not change a subdomain already in use (to be agreed).

---

## 9. Detailed requirements: F. Venue operations

### F-OPS-01 Today (P1)

**User story.** As an owner or the staff on duty, I want one screen that shows which courts are playing, who is late, who still owes money and what needs doing now.

- Header: current time, "3 courts playing, 4 courts free, 1 customer late".
- Court layout, each court with a status label: **Playing** (N minutes left), **Not arrived** (N minutes late), **Free**, **Game open**.
- Selecting a court: customer name and booking source, status, next booking ("20:00 Anh Phúc" or "Free after that"), a time progress bar, and actions:

| Status | Actions |
|---|---|
| Not arrived | Customer arrived (check in by scanning the ticket or tapping), Release court |
| Playing, money owed | Collected <amount>, End early |
| Playing | End early |
| Free | Open a drop-in game, Walk-in now (customer at the counter, default 1 hour, creates an order with source "at the counter") |
| Game open | Close game |

- **To handle (N)**:
  - Late court: "Minh Khoa paid a deposit. After **15 minutes** the court is released per policy" (time to be agreed).
  - Court with money owed.
  - Court free all evening: suggest opening a per-person game.
  - Item running low: "Bottled water: 8 left, usually about 30 sold per evening" → "Restocked".
  - Nothing left: "All done".
- **Arriving soon** in the next 30-minute slot: name and court.

**Acceptance criteria**
- Releasing a court opens the remaining slots for booking and notifies the waitlist.
- Walk-in is only allowed when the court is free for that whole duration.
- [Added] Log who checked in, who released a court, and when (used for complaints).

### F-OPS-02 Full-day schedule (P1)
- Grid of **courts × 30-minute slots** from opening to closing; tournament court columns are labelled.
- Each booking: customer name, time range, **colour by source** (Smash Arena, Venue website, Phone booking, Blocked by venue); recurring customers have a ↻ mark.
- Filter by source, each with its booking count. **Booked court revenue** for the day (per filter).
- Change date: previous, next, month calendar. Today has a current-time line and scrolls to it.
- **Customer names appear only in the owner area.** The server never sends customer names or booking sources to players.

### F-OPS-03 Phone bookings [Added] (P1)
- Tap a free cell → create an order: name, phone number, court, time, weekly repeat, amount collected. Source "Phone booking".
- Tap a booking → view details, change time or court, cancel, mark as arrived.
- If the phone number matches a player account, the order appears in that player's My bookings.
- Cannot be created in a taken slot (one schedule for every source).

### F-OPS-04 Block slots (P1)
- Lock a free cell **30 minutes** at a time (e.g. net repair); tap again to unlock. Past cells cannot be blocked.
- A blocked cell cannot be booked through any channel.

### F-OPS-05 Counter (P2)
- Choose **who to charge**: a court in play (customer name, amount owed) or **Walk-in customer**.
- Item catalogue with price and **stock**; out-of-stock items cannot be sold.
- Bill: court money still owed, items the customer bought when booking online, each extra item with −/+, **To collect**.
- Collect with **VietQR received** or **Cash**. After collecting: reduce stock, clear the debt, show "Collected 84,000đ via VietQR".

### F-OPS-06 Shifts (P2)
- Clock in with PIN (F-ACC-04), with an **opening cash float**.
- **Close shift**: VietQR total for the shift, **expected cash** (including the opening float), enter **counted cash**, the system shows **Match / Over / Short** by how much, then closes.
- [Added] Shift history for the owner.

### F-OPS-07 Customers (P2)
- Segments: All, **Recurring**, **Absent over 21 days**, **Frequent no-shows** (2 or more), each with a count.
- Table: name, type (Recurring, Member, Casual), last visit, number of no-shows.
- Details: type, number of visits, venue notes, spent in 3 months, recurring schedule.
- Flag **"Must pay in full when booking"**: this customer cannot pay a deposit on any channel.
- **Prewritten messages per segment**, edit then send: invite back (absent customers, suggest their usual free time), must pay in full (frequent no-shows), confirm schedule. Channel to be agreed.
- To be agreed: definition of "Member"; customers merged by phone number.

### F-OPS-08 Occupancy-based pricing (P3)
- **Heat map**: rows are 2-hour bands, columns Monday to Sunday; colour is occupancy over the last 4 weeks (5 levels); each cell shows the adjusted hourly price.
- **Quiet hours** (occupancy under 35%) discount 0–40%, **prime hours** (85% or more) increase 0–30%, in 5% steps. Rounded to 5,000đ.
- **Recurring customers keep the base price** (toggle).
- **Applies from tomorrow**; existing bookings keep the old price.
- To be agreed: how this relates to off-peak/peak prices, and how the website price list shows it (section 12).

### F-OPS-09 Reports (P2)
- **Court revenue over 7 days**, stacked columns by source (Smash Arena, Venue website, Phone booking); weekly total and per source; tap a day to see it alone; table view.
- **Where the money leaks**, each item with figures, an explanation and a shortcut:

| Item | Figures | Shortcut |
|---|---|---|
| Late cancellations | Money lost, cancellations within 24 hours, how many were never refilled | Schedule, free slots |
| No-shows | Money lost, count, which customers | Customers, frequent no-shows segment |
| Empty daytime courts | Free hours on weekdays | Pricing, quiet-hour discount |
| New customers not returning | New customers with no second booking | Customers, absent segment, invite message |

- To be agreed: how "money lost" is calculated for each item.

### F-OPS-10 Venue setup [Added] (P1)
- Details: name, address, coordinates, district, phone number, photos (outside, inside), facilities (air-conditioning, parking, floor type).
- **Opening and closing hours**; **number of courts**; which courts are tournament courts.
- **Base hourly price from 17:00**, surcharge per court.
- [Added] Days off, temporary closures (holidays, repairs).
- Note: the prototype assumes every venue has 8 courts and opens 5:00–23:00; the real app must let each venue set its own (to be agreed).

### F-OPS-11 Staff [Added] (P1)
- Add and lock staff; set and change the 4-digit PIN; shift (morning, evening). Permissions per matrix 2.1.

### F-OPS-12 Items [Added] (P2)
- Add an item: name, price, unit, whether it is sold online with bookings; restock; low-stock threshold.

### F-OPS-13 Apply to join Smash Arena [Added] (P1)
- The owner submits an application with the checklist in F-PLT-01, sees its status, adds missing items when asked.

---

## 10. Detailed requirements: G. Smash Arena team, H. Notifications

### F-PLT-01 Approve new venues (P1)
- List of applications: name, district, number of courts, submitted at, status ("N items missing" / "Complete, awaiting approval" / "Live on Smash Arena").
- Details: photos submitted and the **5 checklist items**, each with a note:
  1. Business licence (name matches)
  2. Owner's phone number (confirmed by a call)
  3. Real photos of the venue (enough, clear, recent)
  4. Payout account (1,000đ test transfer succeeded)
  5. Price list and opening hours (all time bands covered)
- **Can only be approved when all 5 items pass.** Once approved, the venue goes live on Smash Arena. Otherwise **message the owner to add the missing items**.

### F-PLT-02 Payouts to owners (P1)
- Every day: a table per venue with the money customers paid through Smash Arena **yesterday**, the fee (**5%, not final**), the payout amount, status (Pending, Paid).
- **Pay all** button. [Added] Deduct amounts refunded to customers; export a reconciliation statement for the owner.
- To be agreed: whether money booked through venue websites goes through Smash Arena and whether it is charged a fee.

### F-PLT-03 Complaints (P1)
- Each complaint: title, venue and time, **what the customer says**, **recorded data** (payment time, cancellation time, counter actions...), a suggested resolution button (e.g. "Refund 130,000đ to the customer") and "Ask the owner".
- Closed once resolved; refunds go through the payment gateway.
- [Added] A channel for customers to file a complaint (from the ticket in My bookings).
- Example cases: arriving to find the court taken (counter double-booked); cancelling before the deadline but getting only half refunded.

### F-NTF-01 Notifications (P1)

| Event | Recipient | Content |
|---|---|---|
| Sign in | Player | 6-digit code |
| Booked | Booker | Ticket: venue, court, time, code |
| One day before each session | Booker | Reminder; for pay-per-session, the amount due |
| Reschedule, cancel, skip a session | Booker | Confirmation, refund amount |
| A court frees up on the waitlist | Waiting player | Held 10 minutes, link to take the court |
| Venue application needs more items, approved | Owner | Missing items; venue is live on Smash Arena |
| Payout sent | Owner | Amount, date |
| Owner message to customers | Venue customer | Text written by the owner |

Default channel: SMS (to be agreed whether to use Zalo).

---

## 11. Business rules

| Code | Rule | Value | Status |
|---|---|---|---|
| BR-01 | Past times today cannot be booked. A slot must start **after** the current time (at 20:30 the earliest is 21:00). Locked in every time picker. | | Agreed |
| BR-02 | Opening and closing hours; booking step | 5:00–23:00; 30 minutes (30 minutes or 1 h 30 are both fine) | 30-minute step agreed; opening hours per venue |
| BR-03 | Once closing time minus 30 minutes has passed, today's booking hours are over and the default moves to tomorrow | From 22:30 | Agreed |
| BR-04 | 7 days shown up front; further dates via a month calendar; month calendar cells **do not show free court counts** | | Agreed |
| BR-05 | Cancelling N hours or more before play refunds in full; later refunds part | 6 hours; 50% refund | Not final |
| BR-06 | Recurring order: skipping a session N hours before refunds that session in full | 6 hours | Not final |
| BR-07 | The cancellation time is the time recorded by the server | | Proposed |
| BR-08 | Price is calculated per 30-minute slot and summed (an order spanning 17:00 is priced correctly in two parts) | | Agreed |
| BR-09 | Off-peak price (before 17:00) is cheaper than peak | 30,000đ/hour less, every venue | Not final |
| BR-10 | Tournament court surcharge | e.g. 40,000đ/hour | Not final (per venue) |
| BR-11 | One booker pays the whole amount, no splitting across the group | | Agreed |
| BR-12 | Deposit | 1/3 of the order, rounded to 1,000đ | Not final |
| BR-13 | Hold while paying; hold for the waitlisted player | 10 minutes | Not final |
| BR-14 | Longest single booking | 6 hours | Not final |
| BR-15 | Furthest advance booking | 97 days | Not final |
| BR-16 | Recurring booking: number of weeks | 2–12, default 4 | Not final |
| BR-17 | Recurring booking discount | 10% from 4 sessions, rounded to 500đ | Not final |
| BR-18 | Recurring booking: a clashing week switches to another court at the same time; if the venue is full, suggest the nearest times, skip by default | | Agreed |
| BR-19 | Must state exactly which court numbers are free | | Agreed |
| BR-20 | Time ring colours: green ≥ 3 courts, yellow 1–2, red none | | Agreed |
| BR-21 | Day/night look follows the selected time; midpoint from 18:00 is night | | Agreed |
| BR-22 | One free reschedule | | Scope not final |
| BR-23 | A customer more than N minutes late may have the court released | 15 minutes | Not final |
| BR-24 | Smash Arena fee on money customers pay through Smash Arena | 5% | Not final |
| BR-25 | Customer names and booking sources are visible only to the owner area of that venue | | Agreed |
| BR-26 | Dynamic pricing: quiet < 35% discount 0–40%; prime ≥ 85% increase 0–30%; applies from tomorrow; recurring customers keep the base price | | Not final |
| BR-27 | Style: muted colours, real photos, short sentences; no cartoons, slogans, emoji or flashy gradients; address the user informally ("bạn"); venue websites must look different from Smash Arena | | Agreed |

### 11.1 State lifecycles

**Order**

```
Held (10 min) ──paid──> Confirmed ──start time──> In progress ──> Completed
     │                  │  │
     │                  │  └──customer did not come, counter released──> No-show
     │                  └──customer cancelled──> Cancelled (refund per BR-05)
     └──hold expired──> Released
```

Recurring order: each session has its own status (Playing, Skipped, Cancelled, Completed, No-show).

**Reservation at the venue (owner area)**: Expected → Not arrived (past start time) → Playing → Ended (or Ended early); Not arrived → Released.

**Game**: Open → Full → Played; Open → Closed.

**Venue application**: Submitted → Needs more items ⇄ Submitted → Approved (live on Smash Arena) → Hidden (owner turned off "Show on Smash Arena").

**Payout**: Pending → Paid (→ Failed, retry).

**Complaint**: New → Asking the owner → Resolved (with or without refund).

## 12. Open decisions

The document's scope and requirements are approved. The items below still use placeholder values; settle each one when the related feature is built, then update the table in section 11.

| # | Question | Prototype today | Proposal |
|---|---|---|---|
| Q1 | The numbers in BR-05, 09, 10, 12–17, 22–24 | As in the section 11 table | Keep the prototype values for the MVP; allow per-venue settings later |
| Q2 | Does each venue set its own opening hours and number of courts? | Every venue 8 courts, 5:00–23:00 | Yes; the court picker must draw a number of courts other than 8 |
| Q3 | Does dynamic pricing (F-OPS-08) replace or add to off-peak/peak prices? How does the website price list show it? | The two calculations are not connected | Leave for P3; the MVP uses off-peak/peak prices only |
| Q4 | Does money booked through venue websites go through Smash Arena, and is a fee charged? | Not stated | Goes through the Smash Arena gateway, with a separate lower fee |
| Q5 | How does Smash Arena charge owners (percentage, subscription or both)? | Undecided; the payout screen deducts 5% | |
| Q6 | Does Smash Arena collect game money? Who bears disputes? | Paid to the organiser at the venue | MVP keeps payment at the venue, stated clearly on the game screen |
| Q7 | Games tonight only, or the coming days too? | Tonight only | Today and the next 7 days |
| Q8 | What happens when a pay-per-session customer forgets to pay? | Not built | Remind 1 day before; release the court 6 hours before if unpaid |
| Q9 | May a recurring schedule go beyond the furthest advance-booking limit? | Allowed | Allow |
| Q10 | Reschedule: is the second one charged? Can it move to another day or court? Does it apply to one session or the whole recurring schedule? | Same day, same court, once only | |
| Q11 | Cancelling a whole recurring schedule: how is it refunded? | Not built | Each session per BR-06 |
| Q12 | Money arriving after the hold expired | Not built | Confirm if still free, otherwise refund automatically |
| Q13 | Where do staff permissions differ from the owner's? | Not distinguished | Per matrix 2.1 |
| Q14 | Channel for customer messages: SMS, Zalo? Who pays for owner messages? | Not stated | |
| Q15 | What is a "Member" (prepaid package, membership card)? | Just a label | After the MVP |
| Q16 | Where is distance measured from (device location, typed address)? | Fixed number | Device location if allowed, otherwise by district |
| Q17 | Does Zalo/Google sign-in require phone verification? | Not stated | Required |
| Q18 | Invoices (e.g. a club needs a monthly invoice) | Only a customer note | After the MVP |
| Q19 | Shuttlecock tube price: the Lá Phong assistant says 130k, the catalogue says 260k | Mismatch | Use the catalogue; the assistant reads prices from data |

## 13. Business data

| Entity | Main attributes |
|---|---|
| User | phone number, name, level, Zalo/Google link, role |
| Venue | name, address, coordinates, district, phone, photos, facilities, opening and closing hours, days off, base price, approval status, shown on Smash Arena, subdomain, website design |
| Court | number, tournament court, surcharge |
| Reservation | venue, date, court, start time, duration, source, order, status at venue, checked in by |
| Order | booker, venue, reservations or sessions, add-ons, price per part, discount, total, payment option, amount paid, ticket code, status |
| Session (recurring order) | date, court, time, price, status, paid |
| Payment | order, amount, method, transaction id, time, status; refunds |
| Waitlist entry | player, venue, date, time range, position, hold expiry |
| Game | venue, source order, time, duration, level, note, spots, participants, price per person, organiser, status |
| Venue customer | venue, phone number, name, type, visits, no-shows, spent, recurring schedule, notes, must pay in full |
| Staff | venue, name, PIN, shift, status |
| Shift | staff, clock-in, close time, opening float, VietQR, cash, counted cash, difference |
| Item | venue, name, price, unit, stock, low-stock threshold, sold online |
| Counter bill | shift, court or walk-in customer, items, amount, payment method |
| Dynamic pricing config | venue, thresholds, percentages, recurring customers keep base price, effective date |
| Venue application | venue, 5 checklist items with notes, status, history of requests for more items |
| Payout | venue, date, money paid by customers, fee, refunds deducted, payout amount, status |
| Complaint | order, customer statement, recorded data, suggestion, outcome, handled by |
| Audit log | who, when, what action, on which object |

## 14. Non-functional requirements

| Code | Requirement |
|---|---|
| NFR-01 | **The server is the source of truth** for prices, availability, past times and refunds. The browser only displays. |
| NFR-02 | **Never double-book**: every channel (Smash Arena, venue website, phone booking, walk-in, blocked slots) writes to one schedule; of two requests for the same slot, only one succeeds. |
| NFR-03 | **The schedule updates almost instantly** on every channel: a new booking appears on the owner's Today and Schedule screens right away (proposed under 5 seconds). |
| NFR-04 | **Times are in Vietnam time** (Asia/Ho_Chi_Minh), taken from the server; dates are stored as `YYYY-MM-DD`. |
| NFR-05 | **Personal data protection**: customer names and phone numbers go only to the right venue and the right role; phone numbers are used only to hold courts and notify about changes; comply with Decree 13/2023/NĐ-CP on personal data protection. |
| NFR-06 | **Secure payments**: never store card numbers; confirm an order only when the payment gateway reports the money has arrived; handle duplicate notifications. |
| NFR-07 | **Responsive UI**, works well on phones (most players) and on tablets at the counter. The court picker fits one screen on both desktop and phone. |
| NFR-08 | **Accessibility**: usable by keyboard, labels for screen readers, touch targets at least 44px, enough contrast in both day and night looks. |
| NFR-09 | **Performance**: the search and court picker screens show the schedule within 2 seconds on 4G (proposed). |
| NFR-10 | **Audit log** for every money and status action (check-in, release, cancel, refund, payout, price change) to resolve complaints. |
| NFR-11 | **Language**: Vietnamese; money as `157.500đ`, time as `19:00`, date as `24/12`. |

## 15. External integrations

| Code | Integration | Used for |
|---|---|---|
| INT-01 | SMS provider | Sign-in codes, tickets, reminders, waitlist, owner messages |
| INT-02 | Zalo, Google | Sign-in (P2) |
| INT-03 | Payment gateway: VietQR (auto-reconciled by transfer note), e-wallets, cards | Payments, refunds |
| INT-04 | Bank (disbursement) | Payouts to owners, 1,000đ test transfer during approval |
| INT-05 | AI service | Assistant (P3), reads data from the system only |
| INT-06 | Domains, certificates | `<venue>.smasharena.vn` |
| INT-07 | Maps, geolocation | Distance calculation (no map in the assistant) |

## 16. Assumptions and out of scope

**Assumptions**
- One owner manages one venue in the MVP.
- Players mostly use phones; the counter uses a tablet or computer.
- The prototype photos are mock-ups; the real app uses real photos of each venue. The top-down court view needs to be made for each venue (approach to be agreed).

**Out of scope**
- Splitting the court fee across a group (except games, Q6).
- Maps in the assistant.
- Native apps (iOS, Android) in the MVP.
- Other sports.
- Memberships, e-invoices (after the MVP, Q15, Q18).

## 17. Appendix: reference screens in the prototype

| Feature | Reference screen |
|---|---|
| F-BKG-01 | `index.html` |
| F-BKG-02, 03, 04, 05 | `san.html` |
| F-ACC-01, 03 | `dang-nhap.html`, `la-phong/dang-nhap.html` |
| F-BKG-06, 07 | `thanh-toan.html` |
| F-BKG-08, 09, 10 | `lich-cua-toi.html` |
| F-GAM-01, 02 | `vao-keo.html` |
| F-AI-01, 02 | Assistant button on every screen |
| F-SITE-01, 02 | `la-phong/index.html` |
| F-ACC-04 | `chu-san/dang-nhap.html` |
| F-OPS-01 | `chu-san/index.html` |
| F-OPS-02, 04 | `chu-san/lich.html` |
| F-OPS-05, 06 | `chu-san/quay.html` |
| F-OPS-07 | `chu-san/khach.html` |
| F-OPS-08 | `chu-san/gia.html` |
| F-OPS-09 | `chu-san/bao-cao.html` |
| F-SITE-03 | `chu-san/website.html` |
| F-PLT-01, 02, 03 | `doi-cau-bay/index.html` |
| [Added] items | No screen yet, to be designed |
