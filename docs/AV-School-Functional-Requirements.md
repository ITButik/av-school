# AV school Management System — Requirements Document

**Document purpose:** This document describes the functional requirements and high-level technical
specification of the AV school Management System. It describes *what the system must do*, not *how the current
codebase does it*. A separate section at the end notes gaps and decisions the rebuild team should be
aware of based on review of the existing app.

**Product summary:** AV school is an administrative application for a school that also operates a
residential hostel for some of its students. It is used by school office staff to manage student
admissions, collect and track fees, allocate hostel rooms, and produce basic management reports for a
single institution.

---

## 1. High-Level Technical Specification

This section describes the technology approach at a high level only. Detailed architecture,
libraries, folder structure, and code-level design are left to the rebuild vendor's discretion unless
stated otherwise.

| Aspect | Specification |
|---|---|
| Application type | Native mobile application, single-tenant (one school per installation) |
| Target platform | Android phones/tablets (primary and only required platform) |
| Current reference implementation | .NET MAUI (C#), Android target only |
| Language/framework for rebuild | Open to the vendor's recommendation; must produce a native or near-native Android app with acceptable performance on low-to-mid range devices |
| Data storage | Local, on-device relational database (current implementation uses SQLite). The app must work fully **offline** — no internet connection is required for day-to-day operation |
| Backend/server | None. This is a standalone, client-only application. There is no cloud server, API, or multi-device sync in the current system |
| Data exchange between devices | Manual export/import of a single database backup file, shared via the device's standard share mechanism (email, cloud drive, messaging apps, etc.) |
| Multi-user / multi-device model | Single device, single active installation per school. The system is not designed for multiple devices to share or sync live data |
| Currency/locale | Indian Rupee (₹) and Indian academic-year convention (April–March) are assumed throughout; no multi-currency or multi-locale requirement |
| Printing/export formats | Text-based sharing only is required at minimum (share receipt/report content via the OS share sheet). PDF export/printing is a "nice to have" — see Section 9 |

**High-level technical approach:**
- Offline-first, local-storage architecture — all data the app needs must be available without network access.
- A single local database file represents the entire school's data (students, fees, hostel, users, configuration). Backup is a full-file export/import, not incremental sync.
- The app is a single executable installed on one device at a time; there is no admin web portal or server component in scope.

---

## 2. User Roles

The system should support the following user roles. Role definitions describe intended job function;
exact permission boundaries per role are to be finalized with the client but should follow the
principle below:

| Role | Typical user | Intended scope |
|---|---|---|
| Admin | Principal / School owner / IT-in-charge | Full access to all modules, including school configuration, user management, and backup/restore |
| Accountant | Fee office staff | Student records (view), fee structure, fee collection, fee reports |
| Warden | Hostel warden | Student records (view), hostel room/allotment management, hostel reports |
| Clerk | General office staff | Student admission and records management; limited or no access to fee/financial data |

> **Note for rebuild:** the existing app defines these four roles in its data model but does not
> implement any login screen or role-based access control — every function is available to anyone
> holding the device. The rebuild should treat **authentication and role-based permissions as a
> required, net-new feature**, not something to port from existing behavior. See Section 10.

---

## 3. Core Business Objects

These are the primary business entities the system manages. They are described here in business
terms (what they represent and how they relate), not as a database schema.

- **School Profile** — a single record describing the institution: name, address, contact details,
  board affiliation, registration number, logo.
- **Academic Year** — a school session (e.g. "2025-26"), with a start/end date. Exactly one academic
  year is "current" at a time. Classes, fee structures, and hostel allotments are all scoped to a
  specific academic year.
- **Class/Grade** and **Section** — the academic structure a student belongs to (e.g. "Class VI",
  Section "B"), defined per academic year.
- **Student** — the central record: personal details, parent/guardian details, contact/address,
  academic placement (year, class, section, roll number), admission details, active/inactive status,
  hostel-resident flag, and per-student fee amounts.
- **Fee Category** — a type of fee the school charges (e.g. Tuition Fee, Hostel Fee, Miscellaneous),
  marked as recurring-monthly or one-time, and whether it's hostel-specific.
- **Fee Structure** — the rate card: the amount charged for a given fee category, for a given class
  (or all classes), in a given academic year, and the day of the month it's due.
- **Fee Transaction / Payment** — a record of a fee charged and/or paid for a student: category,
  amount due, amount paid, due date, paid date, payment mode, status, and the receipt it belongs to.
- **Receipt** — the payment record given to a parent, which may cover one or several fee line items
  and months in a single payment.
- **Hostel Block** — a hostel building/wing (the school may in principle have more than one).
- **Room** — a physical room within a block: room number, floor, type (single/double/triple/sharing),
  and bed capacity.
- **Hostel Allotment** — the assignment of a student to a specific room (and optionally a specific
  bed) for a period of time; a student has at most one active allotment at any time.
- **User** — a staff member who can log into the app, with a role (see Section 2).
- **Audit Log** — a record of significant actions taken in the system (see Section 8).

---

## 4. Functional Requirements — Onboarding & School Setup

**FR-1. First-time setup.** On first launch (no school configured yet), the app must present a setup
flow with two options:
- **Set up fresh** — enter the school's profile from scratch.
- **Import existing data** — restore from a previously exported backup file, for schools migrating
  from a prior installation or device.

**FR-2. School profile.** The system must allow entry and later editing of: school name (required),
registration number, board affiliation (e.g. CBSE/ICSE/State Board/IB/Other), principal's name,
phone, email, website, full address (street, city, state, PIN code), and a logo image.

**FR-3. Academic year setup.** The system must support creating academic years (name, start date, end
date) and designating one as "current." On first setup, the system should auto-create the current
academic year based on today's date, using the Indian academic-year convention (April to March).

**FR-4. Class/Section setup.** The system must support defining the school's classes (e.g. Class I
through Class XII, or whatever grade structure the school uses) and sections within each class (e.g.
A, B, C), scoped to an academic year. On first setup, the system should pre-populate a sensible
default set of classes and sections that the school can then adjust.

**FR-5. Notification preferences.** The system should allow the school to enable/disable: (a) a fee
due reminder (alerting staff ahead of a fee due date) and (b) SMS alerts for receipts and admissions.
*(If SMS is to be functional rather than a placeholder, the rebuild vendor must clarify with the
client whether an SMS gateway integration is in scope and, if so, which provider.)*

---

## 5. Functional Requirements — Student Management

**FR-6. Student admission.** The system must allow adding a new student via a guided entry flow
capturing:
- *Personal details:* first name, last name (required), date of birth, gender, blood group,
  religion, category (General/OBC/SC/ST/EWS or equivalent), government ID number (e.g. Aadhar),
  phone, email, previous school attended.
- *Parent/guardian & address:* father's name/phone/occupation, mother's name/phone, emergency
  contact number, full address.
- *Academic placement:* academic year and class (required), section, roll number, admission date.
- *Hostel status:* whether the student is a hostel resident; if yes, the ability to assign a room
  (and optionally bed) as part of admission.
- *Fee assignment:* the monthly tuition fee amount for the student (pre-filled from the applicable
  fee structure for their class, editable per student), and — if a hostel resident — the monthly
  hostel fee amount.

**FR-7. Admission number.** Each student must receive a unique, auto-generated admission number that
encodes the admission year (e.g. `STU-2025-001`), without staff having to enter it manually.

**FR-8. Editing a student.** All fields captured at admission must be editable afterward.

**FR-9. Student list & search.** The system must provide a searchable, filterable list of all
students. Search must match on name and admission number at minimum. Filters must allow narrowing
the list to: all, active only, inactive only, hostel residents only, and day scholars only.

**FR-10. Student profile / detail view.** Selecting a student must show a full read-only profile:
personal information, academic information, parent/guardian information, current hostel allocation
(if any), and any notes on file.

**FR-11. Deactivating a student.** The system must allow marking a student inactive (e.g. the
student has left the school), and reactivating them if needed, without deleting their historical
records.

**FR-12. Transfer Certificate (TC) issuance.** The system must provide a distinct action for issuing
a Transfer Certificate to a leaving student, which deactivates the student and records the date the
TC was issued against their record.

**FR-13. Class promotion.** The system must support moving a student to a new class/section
(typically at the start of a new academic year). *(For the rebuild, this should be a proper guided
"promote" action — e.g. bulk-promote a class to the next grade for a new academic year — rather than
manually editing each student's class field one at a time, which is how the current app behaves.)*

**FR-14. Admission summary.** After completing a new admission, the system must display a summary of
the student's admission details (personal, academic, parent, and hostel information) suitable for
handing to the parent as a confirmation of admission. This summary should be shareable/printable
(see Section 9 regarding print/export).

---

## 6. Functional Requirements — Fee Management

**FR-15. Fee categories.** The system must support defining the types of fees the school charges
(e.g. Tuition Fee, Hostel Fee, Miscellaneous, or any custom category), each marked as recurring
monthly or one-time/annual, and whether it applies only to hostel residents.

**FR-16. Fee structure (rate card).** The system must allow defining, per academic year, the amount
charged for each fee category — either a single amount applicable to all classes, or a different
amount per class. Each fee structure entry must have a due day of the month and an active/inactive
flag. **This must be reachable and usable from the main navigation** (i.e. staff must be able to
actually set up and adjust fee rates through the UI).

**FR-17. Locking paid fee structures.** Once any payment has been recorded against a fee category for
a given academic year, that fee structure's rate should no longer be freely editable (to preserve the
integrity of amounts already charged to students), and this should be clearly indicated to the user.

**FR-18. Finding a student to collect fees from.** Staff must be able to locate a student for fee
collection by searching name/admission number, or by filtering by class, or by hostel floor/room (for
hostel residents).

**FR-19. Outstanding balance view.** Before collecting a payment, the system must show the student's
outstanding balance broken down by fee category (e.g. tuition due, hostel due, miscellaneous due),
computed from the applicable fee structure/monthly rate minus amounts already paid.

**FR-20. Fee collection entry.** The system must allow recording a payment consisting of one or more
fee line items in a single transaction, where each line specifies: the fee category (or a custom/
other fee description), which month(s) it covers (for monthly fees; supporting multiple months in a
single line, e.g. paying 3 months of tuition at once), and the amount. The system must show a running
total of the payment being recorded.

**FR-21. Partial payments.** The system must support recording a partial payment against a fee
(i.e. an amount less than the full amount due), correctly reflecting the fee's status as partially
paid and tracking the remaining balance — including on a single fee line, not only by leaving a
separate item unpaid. *(The current app's data model supports a "Partial" status but the collection
screen only ever records full payment of whatever amount is entered; the rebuild should provide a
genuine partial-payment capability.)*

**FR-22. Payment details.** Each payment must record: payment mode (Cash, UPI, Bank Transfer, Cheque,
or equivalent), a transaction/reference number (required for UPI and Bank Transfer), cheque number
and bank name (when applicable), payment date, and optional notes.

**FR-23. Receipt generation.** On completing a fee collection, the system must generate a unique
receipt number and produce a receipt showing: school details, receipt number, student and academic
details, each fee line item (category, month, amount), total amount paid, any remaining balance,
payment mode/reference, payment date, and the staff member who collected it.

**FR-24. Receipt numbering.** Receipt numbers must be unique, sequential per academic year, and must
never be duplicated or reused — including if the app is used across multiple devices via backup/
restore. *(The current app generates receipt numbers from a device-local counter that is not part of
the backed-up data, so restoring a backup on a new device can produce duplicate receipt numbers. The
rebuild must store the receipt sequence as part of the core data so it survives backup/restore and
device changes.)*

**FR-25. Viewing/re-printing receipts.** Staff must be able to look up and re-view any past receipt,
including all fee line items originally recorded under it, and re-share it.

**FR-26. Fee status.** Every fee charge must have a clear status at all times: Pending, Partially
Paid, Paid, Overdue, or Waived. Status must be visually distinguishable in lists (e.g. by color).

**FR-27. Recent transactions / payment history.** The system must show a list of recent payments
received, grouped by receipt, with student name, categories covered, amount, status, and date.

**FR-28. Fee dashboard figures.** The system must show, at a glance: total fees collected today,
total fees collected in the current month, total fees currently outstanding across all students, and
a count of students in default (i.e. owing money).

---

## 7. Functional Requirements — Hostel Management

**FR-29. Hostel blocks.** The system must support one or more hostel blocks/buildings, each with a
name and type (Boys/Girls/Mixed). *(The current app's data model supports multiple blocks, but there
is no UI to actually create or choose between more than one — every room is silently attached to a
single default block. If the client's school has, or may in future have, more than one hostel
building, the rebuild should provide real multi-block management.)*

**FR-30. Room management.** The system must support adding, editing, and deactivating hostel rooms,
each with: room number, floor, room type (Single/Double/Triple/Sharing), bed capacity, active status,
and notes. A room must not be deletable while it has any student currently occupying a bed in it.

**FR-31. Room list & occupancy.** The system must show all rooms with their current occupancy (beds
occupied out of capacity) and status.

**FR-32. Allotting a student to a room.** The system must allow assigning an active student to a
room (and optionally a specific bed). The system must prevent:
  - allotting a room that is at full capacity,
  - allotting an occupied bed number to a second student,
  - allotting to an inactive room.

**FR-33. Handling students with an existing allocation.** If a student already has an active room
allocation and staff attempt to allot them to a different room, the system must warn staff and
require explicit confirmation before treating it as a transfer.

**FR-34. Transferring a student.** The system must support transferring a student from their current
room to a new room (or bed), which ends the old allocation (recording a vacate date) and creates the
new one, preserving the history of where the student stayed previously.

**FR-35. Vacating a student.** The system must support recording that a student has vacated the
hostel entirely (without a new allocation), ending their active allocation.

**FR-36. Hostel dashboard figures.** The system must show: total rooms, overall occupancy percentage,
occupied beds, vacant beds, and total hostel fees currently pending.

**FR-37. Filtering students/rooms by floor/room.** Both the fee collection and allocation flows must
allow narrowing a student search to a specific floor and/or room, to make it easy to work
room-by-room (e.g. during hostel fee collection rounds).

---

## 8. Functional Requirements — Reports

**FR-38. Student List Report.** Produce a list of students filterable by academic year, class, and
section, showing per student: admission number, name, gender, class-section, hostel status
(hosteller/day scholar), phone, father's name/phone, and admission date, with a summary count of
total/hostellers/day scholars.

**FR-39. Fee Collection Report.** Produce a list of fee payments received within a selected date
range (with quick options for Today, Yesterday, This Week, This Month, and a Custom range), showing
receipt number, date, student, class, fee category, amount, and payment mode, with a summary total
collected and count of payments.

**FR-40. Pending Fees / Defaulters Report.** Produce a list of students with outstanding dues,
filterable by academic year, class, section, and "as of" month, broken down per student by tuition
due, hostel due, and miscellaneous due, and a total due, with a summary of defaulter count and grand
total pending.

**FR-41. Room Occupancy Report.** Produce a per-room breakdown (filterable by floor) showing
capacity, beds occupied, beds vacant, and the names of current occupants, with a summary of overall
occupancy.

**FR-42. Hostel Allotments Report.** Produce a list of current, active hostel allocations (filterable
by academic year and floor), showing room, bed, student name, admission number, class-section, and
allotment date, with a total count.

**FR-43. Report sharing.** Every report must be shareable/exportable from the device (see Section 9).

> **Note for rebuild:** in the current app, the Reports feature exists fully as designed logic but is
> disconnected from the visible screen (the Reports page currently shows a placeholder). Treat the
> five report types above as the required, must-ship functionality for the rebuild — they are not
> optional extras.

---

## 9. Functional Requirements — Data Sharing, Backup & Restore

**FR-44. Receipt/report sharing.** The system must let staff share a generated receipt or report
through the device's standard share options (e.g. WhatsApp, email, cloud storage), at minimum as
readable text. **PDF generation for receipts and reports should be evaluated as an enhancement** —
confirm with the client whether formatted, printable PDF output (rather than plain text) is required
for the rebuild, since parents and auditors typically expect a formatted receipt.

**FR-45. Full data backup (export).** The system must allow an administrator to export the entire
school's data as a single backup file at any time, and share that file via the device's standard
share mechanism (so it can be emailed, uploaded to cloud storage, etc.).

**FR-46. Full data restore (import).** The system must allow restoring the school's data from a
previously exported backup file — used both during first-time setup (migrating from an old device)
and later (recovering from data loss or moving to a new device). Because this replaces all current
data, the system must clearly warn the user that this action cannot be undone and require explicit
confirmation before proceeding. The system must validate that a chosen file is a genuine, compatible
backup before importing it, and reject incompatible or corrupt files with a clear error message
rather than corrupting the active database.

**FR-47. Backup status visibility.** The system must show the current database size and when the
last backup export was taken, so staff can tell if they are overdue for a backup.

**FR-48. Reminder to back up.** *(Recommended enhancement)* Since this is a single-device,
offline-first app with no automatic cloud sync, consider prompting the user periodically (e.g. weekly,
or after a large number of new transactions) to take a backup, to reduce the risk of data loss from a
lost or damaged device.

---

## 10. Functional Requirements — Users, Authentication & Permissions

**FR-49. Login.** The system must require a staff member to log in (e.g. email/username + password)
before any school data can be viewed or edited. *(The current app has no login screen at all — this
must be built as new functionality for the rebuild, not ported.)*

**FR-50. User management.** An Admin must be able to add, edit, deactivate, and remove staff user
accounts, each assigned one of the roles in Section 2, with a name, contact email, phone, and
password.

**FR-51. Role-based access.** Each role should see and be able to act on only the areas of the app
relevant to their job (see Section 2's suggested scope per role); this should be finalized with the
client but must be a real access-control mechanism, not merely a label on the user record.

**FR-52. Attribution.** Every fee payment collected and every significant record change should be
attributable to the staff member who was logged in at the time, rather than assumed to be a single
fixed user.

**FR-53. Password security.** Passwords must never be stored in plain text; they must be hashed using
an industry-standard algorithm.

---

## 11. Functional Requirements — Audit Trail

**FR-54. Activity logging.** The system should maintain a log of significant actions for
accountability purposes, at minimum: data backup/restore events, fee collection, student admission/
deactivation/TC issuance, and hostel allotment/transfer/vacate actions — recording what happened, when,
and which staff user performed it. *(The current app only logs backup/restore events; the rebuild
should extend logging to cover the other administrative actions listed here, since a school office is
an environment where "who did what" accountability matters.)*

**FR-55. Viewing recent activity.** Staff (Admin role at minimum) must be able to view a chronological
list of recent logged activity.

---

## 12. Dashboard (Home Screen)

**FR-56. At-a-glance summary.** On opening the app, the system must show a home dashboard
summarizing: current school and academic session, total students and new admissions this month, total
hostel rooms and beds occupied, and fee figures (today's collection, this month's collection, total
pending, defaulter count).

**FR-57. Quick actions.** The dashboard must provide one-tap shortcuts to the most frequent daily
tasks: adding a new student, collecting a fee, and allotting a hostel room.

**FR-58. Privacy toggle.** The system should allow staff to hide the fee figures on the dashboard
behind a masked display (e.g. when the screen might be visible to others), toggled on demand.

---

## 13. Non-Functional Expectations (brief)

These are stated briefly for context; detailed non-functional/performance specs are out of scope for
this document.

- The app must work fully offline, with no dependency on an internet connection for daily use.
- The app should perform acceptably on common low-to-mid-range Android devices used in Indian school
  offices.
- Data entered must not be lost on app crash/restart (data is committed as it is entered, not held
  only in memory).
- All monetary figures are in Indian Rupees; dates follow the Indian academic year (April–March).

---

## 14. Notes & Known Gaps in the Current Application (for the rebuild team's awareness)

The functional requirements above describe the **intended, complete system**. The existing
application (being replaced) does not fully deliver on all of them. These notes are provided so the
rebuild vendor understands which areas are genuinely new build work versus which have a working
reference to draw workflow/UX inspiration from:

- **Authentication and roles (Section 10)** are not implemented at all in the current app — treat as
  net-new.
- **Reports (Section 8)** are fully specified in the current app's underlying logic but the screen
  that displays them is currently a non-functional placeholder — the five report types must be
  properly built and connected in the rebuild.
- **User management (Section 10, FR-50)** exists only as a mock, non-interactive screen in the
  current app, and isn't reachable from the app's main menu.
- **Fee structure setup (FR-16)** exists in the current app's logic but has no way to reach it from
  the app's navigation — fee rates can currently only be set indirectly, per student, during
  admission. The rebuild should make rate-card management directly accessible.
- **Partial payments (FR-21)** and **receipt numbering durability (FR-24)** are two specific
  correctness gaps in the current app worth ensuring the rebuild handles properly, as called out
  inline above.
- **Multi hostel-block support (FR-29)** exists in the data model but not in the UI of the current
  app; confirm with the client whether the school actually needs more than one hostel building
  managed, to decide whether to simplify or build this out fully.
- **Printing (FR-14, FR-23, FR-43, FR-44)** — the current app only offers plain-text sharing, not
  actual PDF generation or printing, despite "admission slip," "receipt," and "report" implying a
  printable document. Confirm with the client whether formatted PDF output is required.
- **Audit logging (Section 11)** currently covers only backup/restore events; broaden as described.

These gaps should be discussed with the client to confirm they are indeed desired for the rebuild
(most appear to be intended functionality that was simply not completed), rather than assumed.
