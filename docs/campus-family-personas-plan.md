# Campus Family personas: every persona with real accounts and real pages

Plan for the four Campus Family personas of `docs/CampusOne_Complete_Persona_12_Must_Have_Feature_Wins.md`: real sign-ins, pages and API-backed data for FA01 (family supporter) and FA04 (move-in delegate and emergency contact), which are previews today, and the gaps in FA02 (guarantor) and FA03 (authorized payer), built by FAM1 to FAM4 (`docs/campus-ecosystem-plan.md`). Like everything here it is a standalone demonstration over fictional synthetic data: nothing connects to a real property-management, payment, signature, access-control or messaging system.

## Status

| Phase | Scope | Status |
| --- | --- | --- |
| FAM5 | Identity foundation: family supporter and move-in delegate relationships, two accounts, menus and one page per feature (24), preview rows removed | Built (front end checked with test, lint, tsc, build, api and db checks), awaiting your database step and `dotnet` run |
| FAM6 | Resident-controlled sharing: invite, choose what is shared, expiry, revoke, access log (Campus Living), and the scope view for supporter and delegate | Built (front end checked with test, lint, tsc, build, api and db checks), awaiting your schema re-run, seed 55 and `dotnet` run |
| FAM7 | Family supporter pages | Not started |
| FAM8 | Move-in delegate and emergency contact pages | Not started |
| FAM9 | Guarantor gaps | Not started |
| FAM10 | Authorized payer gaps | Not started |
| FAM11 | Staff side and close-out: proof review, family cases, Insights exceptions, coverage, accessibility, About labels | Not started |

## 1. Summary

1. **Four personas, five relationships.** FA01 is a new `SUPPORTER`; FA04 is a new `DELEGATE` plus the existing `EMERGENCY` contact (one persona in the catalogue, two levels of access here). FA02 is `GUARANTOR` and FA03 is `PAYER`.
2. **Sharing is the resident's.** A supporter or delegate sees nothing private until the resident grants it, from Campus Living, with a purpose and an end date. A relationship is not permission.
3. **All 48 features are accounted for** in section 4, each with its treatment. An external system is stood in for and the page says so. A page reads **Preview** until its phase makes it work.
4. Nothing is emailed or sent, no file is uploaded, and no card or bank field exists.

## 2. What the code does today

| Area | Today | Where (before FAM5) |
| --- | --- | --- |
| FA01, FA04 | Client-only previews with no account: a menu and placeholder pages | `src/domain/constituentApps/preview/personas.ts:29`, `:43` |
| Family relationships | `GUARANTOR`, `PAYER`, `EMERGENCY` | `server/CampusInsights.Api/Domain/ConstituentCatalog.cs:35-37` |
| Family app definition | Three profiles; Home, Money, Documents, Move-in, Me | `src/features/constituent/domain/apps.ts:17` |
| Invitation | Offered by the platform administrator only (`ADMIN.ACCESS`), accepted into the invitee's own account | FAM1, `db/01-schema.sql:2086` |
| Consent | `app.ConsentGrant` is created, with two move-in topics, and no endpoint | `db/01-schema.sql:2099-2107` |
| Resident side | No screen in Campus Living to invite, share or revoke | none |
| Guarantor and payer | Tasks, simulated signing, proof reference, charges, simulated payment, notices, checklist, notification choices | FAM2 to FAM4 |

## 3. Proposals

- **Accounts** (seed 54, the shared demonstration password): `demo.family.supporter` and `demo.family.delegate`, both tied to the pre-arrival resident (Maya), as the other family accounts are.
- **Grants:** reuse `app.ConsentGrant` (FAM6 widens its topic list and links it to the relationship). What an unaccepted invitation will share is kept with the invitation and becomes grants on acceptance.
- **Resident routes** are under `/living/family/*` (residents reach only `LIVING.*` endpoints); family routes stay under `/family/*` (`FAMILY.USE`). Every family read filters by live grant on the server.
- **Who may invite:** the administrator keeps offering guarantor, payer and emergency contact (they stand for source records). Supporter and delegate are offered only by the resident (FAM6); the administrator's offer refuses them.
- **Family questions** (FA01-11, FA03-11) are fixed approved answers that cite the fact they rest on, as Campus Leasing does. No open-ended assistant.

## 4. Features and phases

Treatment: **Build** = our own records and rules; **Sim** = an external system stood in for; **Limited** = a narrower form, for the reason given; **Built** = already working.

### FA01 Parent / family supporter

| Id | Feature | Phase | Treatment |
| --- | --- | --- | --- |
| FA01-01 | Verified Family Invitation and Account | FAM6 | Build + Sim: the resident's invitation over the FAM1 activation; verification code shown, not sent |
| FA01-02 | Shared Move-In Progress | FAM7 | Build: only shared milestones, marked "shared by resident" |
| FA01-03 | Property and Arrival Information | FAM7 | Build: the FAM4 property notices; the appointment only if shared |
| FA01-04 | Shared Document and Task Reminder | FAM7 | Build: tasks the resident assigns or shares; no document or upload control |
| FA01-05 | Emergency and Property Notice Subscription | FAM7 | Build: public building notices, opt-in; never resident-specific ones |
| FA01-06 | Resident-Shared Resource Guide | FAM7 | Build: fixed public guides and shared links |
| FA01-07 | Family Communication Preferences | FAM7 | Build: own categories and channel, consent record; delivery log, nothing sent |
| FA01-08 | Support Request and Human Contact | FAM7 | Build: a case with a topic; the answer holds no resident detail |
| FA01-09 | Share Scope and Expiry Dashboard | FAM6 | Build |
| FA01-10 | Family Move-In Coordination Checklist | FAM7 | Build: optional tasks the resident assigns; changes no lease, key or inspection state |
| FA01-11 | Family Assistant for Shared Information | FAM7 | Limited: approved answers over public and shared facts, naming the missing permission otherwise |
| FA01-12 | Share Revocation and Account Closure | FAM6 | Build: revoke ends sessions and cached data; audit kept |

### FA02 Guarantor or contractual co-signer

| Id | Feature | Today | Phase | To add |
| --- | --- | --- | --- | --- |
| FA02-01 | Authoritative Guarantor Match | Partial: invitation from the record | FAM9 | State the matched obligation; an ambiguous match goes to staff review |
| FA02-02 | Guaranty Obligation Summary | Partial: documents and tasks | FAM9 | Approved plain summary, effective date, status, source reference |
| FA02-03 | Signer-Verified E-sign Workflow | Built (Sim) | — | |
| FA02-04 | Task and Deadline Center | Built | — | |
| FA02-05 | Document Upload and Receipt | Limited: reference code, no review | FAM9, FAM11 | Receipt (FAM9); staff review to accept or reject (FAM11). No file, by design |
| FA02-06 | Insurance Requirement and Expiry Tracking | Partial | FAM9 | The requirement, review state and an expiry reminder |
| FA02-07 | Payment Responsibility View | Built | — | |
| FA02-08 | Payment Handoff and Confirmation | Built (Sim) | — | Payment states come with FA03-04 |
| FA02-09 | Obligation Change and Renewal Notices | Missing | FAM9 | Dated change records from the simulated source, prior version kept |
| FA02-10 | Contact and Secure Case Routing | Missing | FAM9 | A case tied to the guarantor's own guaranty |
| FA02-11 | Access History and Download Receipts | Missing | FAM9 | Own actions and receipts only |
| FA02-12 | End-State and Permission Revocation | Partial: administrator revoke | FAM9 | End the relationship when the obligation ends, and say so |

### FA03 Authorized payer or billing delegate

| Id | Feature | Today | Phase | To add |
| --- | --- | --- | --- | --- |
| FA03-01 | Payer Mandate Verification | Partial: relationship source | FAM10 | Show the basis, charge scope and expiry |
| FA03-02 | Assigned Balance and Charge Summary | Built | FAM10 | Source statement reference and as-of time |
| FA03-03 | Hosted Payment Launch | Built (Sim), repeat refused | — | |
| FA03-04 | Receipt and Reconciliation Status | Partial: paid and reference | FAM10 | Pending, succeeded, declined, reversed, applied |
| FA03-05 | Autopay and Recurring Delegation | Missing | FAM10 | Sim: a mandate the payer sets and ends; no payment detail; nothing runs by itself |
| FA03-06 | Due-Date and Reminder Preferences | Partial: one category | FAM10 | Due, failure and confirmation reminders and channel; no amount in a reminder |
| FA03-07 | Failed Payment Recovery | Missing | FAM10 | Sim: a declined outcome, safe next step, no automatic retry |
| FA03-08 | Payment History and Export | Missing | FAM10 | Own payments; export through the server |
| FA03-09 | Refund, Reversal and Dispute Status | Missing | FAM10 | Source states shown; a dispute opens a case; no approval here |
| FA03-10 | Authority Change and Revocation | Partial: administrator revoke | FAM10 | Expiry date; future access ends, receipts follow policy |
| FA03-11 | Billing Explanation Assistant | Partial: line explanations | FAM10 | Limited: approved term answers, no assistant |
| FA03-12 | Payment Support Case and Evidence | Missing | FAM10 | A case with the transaction reference; card-like numbers refused |

### FA04 Move-in delegate and emergency contact

| Id | Feature | Phase | Treatment |
| --- | --- | --- | --- |
| FA04-01 | Purpose-Specific Delegate Invitation | FAM6 | Build: role, scope and expiry chosen by the resident |
| FA04-02 | Move-In Appointment and Arrival Pass | FAM8 | Build: the resident's booked slot when shared; a pass with a text alternative, no room credential |
| FA04-03 | Assigned Logistics Task Checklist | FAM8 | Build |
| FA04-04 | Authorized Item or Key Pickup Verification | FAM8 | Sim: one-time task code, released by a named staff step; no access control |
| FA04-05 | Travel and Property Logistics Guide | FAM8 | Build: property notices and guides |
| FA04-06 | Selected Resident-Shared Status | FAM8 | Build: field-level list with last update |
| FA04-07 | Emergency Contact Verification | FAM8 | Sim: confirm and update own contact details with a shown code; no incident detail |
| FA04-08 | Emergency Notice and Contact Preference Center | FAM8 | Build: emergencies cannot be turned off |
| FA04-09 | Arrival Delay and Exception Coordination | FAM8 | Build: report with reason and time; changes no booking |
| FA04-10 | Property Help and Handoff Directory | FAM8 | Build: fixed contacts and escalation |
| FA04-11 | Temporary Share Expiry and Revocation | FAM6 | Build: ends at the move-in event or a chosen date |
| FA04-12 | Delegate Activity Receipt | FAM8 | Build: own completed tasks only |

## 5. Phases

- **FAM5** (this one). Catalogue version 5 with `SUPPORTER` (tabs: Move-in, Shared, Contact, Access) and `DELEGATE` (Arrival, Contacts, Changes, Access); seed `54-family-personas.sql`; client menus and one Preview page per feature; the two preview rows removed. No schema change.
- **FAM6.** Schema: topics on invitations and grants, access log. Campus Living "Family access" page (invite, scope, expiry, revoke, who opened what). Supporter and delegate Access pages. Ships before any shared data is shown.
- **FAM7, FAM8.** The pages in section 4, each reading only through a live grant. FAM8 also gives the emergency contact the Contacts pages (FA04-07, 08).
- **FAM9, FAM10.** The guarantor and payer gaps.
- **FAM11.** Staff: proof review and family cases with an Insights role, the Insights exceptions left open since FAM4, a coverage check with a counting test, accessibility, About labels, `docs/ecosystem-coverage.md`.

Each backend phase ends with a run list; each is one commit when you ask.

## 6. Risks

| Risk | Control |
| --- | --- |
| Over-sharing to a supporter or delegate | Default is nothing; server filters by live grant; tests per relationship for every family route |
| A revoked person keeps data | Sessions invalidated, client cache cleared, grants checked on every read |
| Demonstration resident's "next phase" reset moves dates under a share | FAM6 defines expiry against the move-in date as read today, and tests both sides of the shift |
| A pickup code treated as a key | Named a task code, expires, staff releases; the page says it opens nothing |
| Six menu sections on a phone | The same limit the previews used; checked in FAM11 |

## 7. Open decisions

| Id | Decision | Recommendation |
| --- | --- | --- |
| D1 | Does the resident invite from Campus Living? | Yes (the catalogue requires resident control); taken for FAM6 unless you say otherwise |
| D2 | Emergency contact and delegate: one relationship or two? | Two: the contact stays the narrowest role |
| D3 | May a guarantor see resident-shared items too, if also granted? | No in this plan: one relationship, one view |
| D4 | Which Insights permission reviews proof and answers family cases (FAM11)? | `LEASING.MANAGE`, decided at FAM11 |
| D5 | Simulated autopay (FA03-05) at all? | Yes, as a mandate record only; drop it if you would rather keep "not built" |

## What shipped

### FAM5

- As planned. Catalogue version 5; accounts `demo.family.supporter` (Jordan) and `demo.family.delegate` (Sasha), seeded as given by the resident; 24 Preview pages built from the persona catalogue's words; the FA01 and FA04 preview rows removed.
- Added: the administrator's invitation refuses `SUPPORTER` and `DELEGATE` (`FamilyInvitationRules.CanInvite`), the notification card on Me shows only for guarantor, payer and emergency contact, and each new relationship has plain "will see" words ready for FAM6.
- Both accounts reach only Home, their own sections and Me; Money, Documents and the guarantor's Move-in answer 403 for them because their relationship has no such tab.

### FAM6

- Resident page `/living/me/family` ("Family access"): invite a supporter or delegate, choose topics (move-in progress, arrival appointment, tasks, and for a delegate pickup), purpose and end, change, stop or withdraw, and see who has looked. Supporter Access pages (FA01-01, 09, 12) and delegate pages (FA04-01, 11) draw real data; FA04-12 stays Preview until FAM8.
- Schema: `PurposeText` and `EndsAtMoveIn` on Relationship and Invitation, `TopicCodes` and `AccessEndUtc` on Invitation, `RelationshipKey` and two more topics on ConsentGrant, new `app.FamilyAccessLog`. Seed `55-family-sharing.sql` gives the two demo accounts their grants and restores them when re-run.
- Changed from the plan: the access log records the scope view only; FAM7 and FAM8 add an entry for each shared topic a page opens. Starting values, untuned: supporter up to 180 days, delegate up to 90, one log entry per five minutes.
- Limit: an email that already has an account cannot accept a second invitation (the FAM1 rule), so a person whose access was stopped cannot be re-invited to the same address. The demo accounts come back by re-running seed 55.
- To check when FAM7 reads shared data: every read filters by live grant and, for a delegate, the move-in end (`FamilySharingStore.OwnShare` and `ScopeAsync`).
