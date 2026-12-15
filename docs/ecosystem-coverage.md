# Campus ecosystem: requirements coverage

Every capability the audience-expansion proposal (`docs/Campus_Ecosystem_Constituent_Audience_Expansion_Proposal.md`) asks of Campus Family, Crew, Leasing and Connect, against the phase of `docs/campus-ecosystem-plan.md` that builds it and what exists today. Updated at the close of each phase. Status words: **Placeholder** (a page shows where it will sit, nothing works), **Not started**, **Decision** (recorded, not built).

Today (after CE3) every row is a placeholder or not started: the four apps have no accounts and no data. Nothing here describes a real company's operations; every integration named is simulated or proposed.

## Campus Family (proposal section 5)

| Capability | Proposal | Phase | Today |
| --- | --- | --- | --- |
| Invitation, verification and own account; relationship shown in plain words | 5.6 | FAM1 (needs CE4) | Placeholder (Home, Me) |
| Guaranty status, assigned documents, deadlines | 5.4 B | FAM2 | Placeholder (Documents) |
| Proof of insurance reference and review status | 5.4 B | FAM2 | Placeholder (Documents) |
| Signing only for a named signer, through a simulated e-signature hand-off | 5.4 B | FAM2 | Placeholder (Documents) |
| Charges the relationship may see, plain-language statement | 5.4 A | FAM3 | Placeholder (Money) |
| Simulated hosted payment hand-off; no card or bank fields | 5.4 A | FAM3 | Placeholder (Money) |
| Arrival, parking, loading, appointment if shared | 5.4 C | FAM4 | Placeholder (Move-in) |
| Guarantor checklist and building notices | 5.4 C | FAM4 | Placeholder (Move-in) |
| Separate notification preferences (financial, document, move-in, emergency) | 5.4 E | FAM4 | Placeholder (Me) |
| Resident-controlled sharing of selected updates | 5.4 D, 5.11 | After resident research and privacy review | Decision |
| Staff support view and audit | 5.8 | FAM1 | Not started |

## Campus Crew (section 6)

| Capability | Proposal | Phase | Today |
| --- | --- | --- | --- |
| Vendor organization, worker roster, roles, suspended and expired states | 6.4 A, 6.5 | CRW1 | Built (Me), awaiting your database step and `dotnet` run |
| Assigned queue, accept or decline, clarification | 6.4 B | CRW2 | Built (Jobs), awaiting your database step and `dotnet` run |
| Job detail, checklist, arrival and completion, exceptions | 6.4 C | CRW3 | Placeholder (Jobs) |
| Evidence capture (sample picker in the demonstration) | 6.4 C | CRW3 | Placeholder (Jobs) |
| Completion review and rework by the property | 6.4 E | CRW4 | Built (Facilities, Crew review), awaiting your database step and `dotnet` run |
| Turn crews: batches, day schedule, readiness, rework | 6.4 G | CRW5 Built (Crew Turns, and Turn crews in Facilities, Crew review), awaiting your database step and `dotnet` run |
| Vendor scorecards, first-time fix, SLA and compliance monitors | 6.8 | CRW6 | Not started |
| Invoice submission and accounting status | 6.4 F | CRW7 | Placeholder (Invoices, Planned) |
| Time-bound door credentials | 6.4 D | CRW7 | Decision (later wave) |

## Campus Leasing (section 8)

| Capability | Proposal | Phase | Today |
| --- | --- | --- | --- |
| Property content and lead capture | 8.3 A | LSG1 | Built (public listings, floor plans, amenities, lead form with consent); the Me page's contact choices and verification are deferred to LSG5 |
| Availability and pricing with as-of time and confidence | 8.3 A, B | LSG2 | Built (Browse: open beds with an as-of date and confidence label, rent from the rate card alone; unknown is never 0) |
| Approved answers with a human hand-off | 8.3 C | LSG3 | Built (Ask: 14 approved answers and a hand-off to a person; the property team answers from the Performance funnel's waiting list, LSG7) |
| Staffed tour booking | 8.3 D | LSG4, LSG6 | Built (Tour; a person with `LEASING.MANAGE` records attended or no-show from the Performance funnel) |
| Self-guided tour | 8.3 D | After access-control and safety review | Placeholder (Planned) |
| Saved choices, application hand-off, onboarding bridge to Campus Living | 8.3 F, 8.4 | LSG5 | Built (Apply: simulated verification, saved choices, a simulated application hand-off and a Campus Living invitation code) |
| Funnel measures and rules in Insights | 8.6 | LSG6 | Partly built: eight measures (LPF-001..008, question response added in LSG7) and the waiting list on Performance (leads, questions, tours); availability accuracy, monitors and exception rules are not built (open follow-ups are listed at the end of `docs/campus-ecosystem-plan.md`); roommate exploration stays Planned |
| Roommate exploration | 8.3 E | After legal and privacy review | Decision |

## Campus Connect (section 7)

| Capability | Proposal | Phase | Today |
| --- | --- | --- | --- |
| Partner, agreement and entitlement model; access review | 7.6 | CON1 | Built (Me; admin API only), awaiting your run |
| Read-only summary at the agreed aggregation level; small-number suppression | 7.4 A | CON2 | Placeholder (Overview) |
| Scorecards with definitions, sources and refresh dates; reporting packages approved by a second person | 7.4 B | CON3 | Placeholder (Overview) |
| Scorecards and approved reporting packages | 7.4 A, F | CON3 | Placeholder (Overview, Reports) |
| Obligations, calendar, evidence, minutes, decisions | 7.4 B | CON4 | Placeholder (Obligations) |
| Project milestones and decision log | 7.4 C | CON4 | Placeholder (Projects) |
| Resource links and relayed emergency notices | 7.4 D, E | CON5 | Built (Living Home, Family Building notices, Partners), awaiting your run |
| Evidence room, comments, access audit | 7.4 F | CON6 | Placeholder (Reports) |
| Resident-level, conduct, wellness or academic records | 7.5 | Never by default | Decision |

## Appendix C acceptance list (15 items), per app

Each app must tick every item before it leaves Preview (CE5). Today none is ticked for any app, because none has accounts.

1. Audience and business purpose defined. 2. Source of every field documented. 3. Identity and relationship verified from an authoritative source. 4. Role, scope and actions enforced on the server. 5. Public contracts use GUIDs, never BIGINT. 6. Own authentication client and session audience. 7. Invitation, recovery, expiry and revocation tested. 8. Sensitive fields have access and retention rules. 9. Writes are idempotent and audited. 10. Failure, stale data and offline behaviour specified. 11. Human escalation and an owner defined. 12. Winston and Mycroft limited to the audience's permissions. 13. Whole journey tested including unauthorized cases. 14. Support and incident playbooks exist. 15. Success measures and a way to switch the app off approved.

| App | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 | 15 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Family | no | no | no | no | no | no | no | no | no | no | no | no | no | no | no |
| Crew | no | no | no | no | no | no | no | no | no | no | no | no | no | no | no |
| Leasing | no | no | no | no | no | no | no | no | no | no | no | no | no | no | no |
| Connect | no | no | no | no | no | no | no | no | no | no | no | no | no | no | no |
