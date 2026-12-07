# Requirements coverage, Phases 0 to 16

Date: 2026-12-07. Source: the Master Functional Requirements (193 distinct requirement ids). **Method and limits:** most Built entries are requirements whose ID is named in code, tests or docs; the 88 that nothing names were classified by hand against the code. I did not re-run each requirement's acceptance tests, and a reference by ID is evidence of intent, not proof it passes. Treat Built as 'present', and the Partly and Not built lists as the work remaining.

| Status | Count |
|---|---|
| Built | 166 |
| Partly built | 2 |
| Not built | 0 |
| Out of scope for the synthetic demonstration (decision) | 25 |

## Partly built

| ID | Priority | Requirement | Evidence or reason |
|---|---|---|---|
| P3-005 | Should | Compare P3 project delivery, operating outcomes and approved financial commitments. | Delivery, issues and commitments per agreement are built (packs, issue log, commitment delivery). The link to project and asset financial outcomes is not: commitments are held per agreement only. |
| P3-007 | Should | Link partnership performance to project and asset financial outcomes. | Commitment delivery and issues are shown per agreement. Partnership performance is not yet linked to the project or asset NOI and cost results. |

## Not built

None. Every requirement is built, partly built or a recorded decision (the close-out of Phase 16 moved the last four, DAT-005, DAT-007, INT-005 and P3-006, to the decision table below).

| ID | Priority | Requirement | Evidence or reason |
|---|---|---|---|

## Out of scope for the synthetic demonstration (decision)

| ID | Priority | Requirement | Evidence or reason |
|---|---|---|---|
| ACT-008 | Bonus | Suggest likely action owner or playbook based on previously resolved cases. | Bonus; needs resolved-case history at volume. |
| AI-008 | Should | Retrieve approved policy/metric/agreement documents with citations and ACL enforcement. | Document retrieval needs a governed document store; the assistant is tools-only by design (ADR and `Domain/AiPolicy.cs`). |
| AST-007 | Should | Support hold/sell/refinance scenario data preparation where permitted. | Bonus or portal item, not in the demonstration scope; listed so the omission is a decision. |
| AST-008 | Bonus | Portfolio optimization and asset-priority ranking under user-configured constraints. | Bonus or portal item, not in the demonstration scope; listed so the omission is a decision. |
| DAT-010 | Bonus | Provide impact analysis of dashboards, KPIs and reports affected by schema or metric changes. | Bonus or portal item, not in the demonstration scope; listed so the omission is a decision. |
| DEV-008 | Bonus | Forecast schedule/cost risk from approved historical project data. | Bonus or portal item, not in the demonstration scope; listed so the omission is a decision. |
| ENT-010 | Bonus | Offer personalized daily/weekly briefing based on role, scope, open actions and material change. | Bonus or portal item, not in the demonstration scope; listed so the omission is a decision. |
| EXP-002 | Must | Distinguish actual spend, open commitments, approved purchase orders and forecast. | Needs purchase orders and commitments, not in the data. |
| GOV-006 | Bonus | Support cross-company benchmark definitions with cohort and source disclosure. | Bonus or portal item, not in the demonstration scope; listed so the omission is a decision. |
| IAM-001 | Must | Support enterprise single sign-on with approved MFA and session policy. | ADR 003: in-API sign-in by decision; SSO and MFA are a production item. |
| IAM-008 | Bonus | Require step-up authentication for sensitive exports and restricted investment/partner views. | Bonus or portal item, not in the demonstration scope; listed so the omission is a decision. |
| INT-002 | Must | Support idempotent batch ingestion and deterministic reprocessing. | No ingestion layer; the demonstration is seeded by script. |
| INT-003 | Must | Support controlled file imports for approved spreadsheet-origin datasets during transition. | No ingestion layer; the demonstration is seeded by script. |
| INT-004 | Should | Support API, CDC or event ingestion where approved source capability permits. | No ingestion layer; the demonstration is seeded by script. |
| INT-006 | Bonus | Provide reusable connector patterns for additional PMS/ERP/CRM providers. | Bonus or portal item, not in the demonstration scope; listed so the omission is a decision. |
| INV-004 | Bonus | Provide secure, expiring data-room links with approved watermark/download controls. | Bonus or portal item, not in the demonstration scope; listed so the omission is a decision. |
| MKT-007 | Should | Track reputation/review themes only from approved sources with privacy controls. | Needs approved review sources. |
| MKT-008 | Bonus | Build market demand scenarios from external indicators and company leasing history. | Bonus or portal item, not in the demonstration scope; listed so the omission is a decision. |
| P3-008 | Bonus | Provide secure partner workspace after legal, commercial and security review. | Bonus or portal item, not in the demonstration scope; listed so the omission is a decision. |
| POR-010 | Bonus | Provide geographic portfolio map with market, campus, competition and performance overlays. | Bonus or portal item, not in the demonstration scope; listed so the omission is a decision. |
| REP-009 | Bonus | Enable secure partner/owner report portal under strict authorization. | Bonus or portal item, not in the demonstration scope; listed so the omission is a decision. |
| DAT-005 | Must | Quarantine unknown, duplicate, malformed or unmapped source records rather than silently discard them. | No ingestion: the synthetic seed is loaded by script, so there is nothing to quarantine. |
| DAT-007 | Should | Reconcile warehouse aggregates to source-system control totals. | No source control totals exist in synthetic data; finance bridge reconciles within the warehouse. |
| INT-005 | Should | Detect schema drift and quarantine incompatible feeds. | No ingestion: the synthetic seed is loaded by script, so there is nothing to quarantine. |
| P3-006 | Bonus | Provide a secure partner-facing report portal with tenant isolation. | Bonus or portal item, not in the demonstration scope. Packs are archived and approved inside the app for internal users; an external portal needs legal, commercial and security review. |

## Built, by id reference or by hand

LEG-002 is built by design: the legal register holds dates, owners and statuses only and the assistant has no document tool, so neither can present a legal interpretation.

ACT-001, ACT-002, ACT-003, ACT-004, ACT-005, ACT-006, ACT-007, AI-001, AI-002, AI-003, AI-004, AI-005, AI-006, AI-007, AI-009, AST-001, AST-002, AST-003, AST-004, AST-005, AST-006, DAT-001, DAT-002, DAT-003, DAT-004, DAT-006, DAT-008, DAT-009, DEV-001, DEV-002, DEV-003, DEV-004, DEV-005, DEV-006, DEV-007, ENT-001, ENT-002, ENT-003, ENT-004, ENT-005, ENT-006, ENT-007, ENT-008, ENT-009, EXP-001, EXP-003, EXP-004, EXP-005, EXP-006, EXP-007, EXP-008, EXP-009, EXP-010, FIN-001, FIN-002, FIN-003, FIN-004, FIN-005, FIN-006, FIN-007, FIN-008, FIN-009, FIN-010, FIN-011, FIN-012, FIN-013, FIN-014, GOV-001, GOV-002, GOV-003, GOV-004, GOV-005, IAM-002, IAM-003, IAM-004, IAM-005, IAM-006, IAM-007, INT-001, INV-001, INV-002, INV-003, LEA-001, LEA-002, LEA-003, LEA-004, LEA-005, LEA-006, LEA-007, LEA-008, LEA-009, LEA-010, LEA-011, LEA-012, LEA-013, LEA-014, LEA-015, LEG-001, LEG-003, MKT-001, MKT-002, MKT-003, MKT-004, MKT-005, MKT-006, MNT-001, MNT-002, MNT-003, MNT-004, MNT-005, MNT-006, MNT-007, MNT-008, MNT-009, MNT-010, OCC-001, OCC-002, OCC-003, OCC-004, OCC-005, OCC-006, OCC-007, OCC-008, OCC-009, OCC-010, OPS-001, OPS-002, OPS-003, P3-001, P3-002, P3-003, P3-004, POR-001, POR-002, POR-003, POR-004, POR-005, POR-006, POR-007, POR-008, POR-009, REN-001, REN-002, REN-003, REN-004, REN-005, REN-006, REN-007, REN-008, REP-001, REP-002, REP-003, REP-004, REP-005, REP-006, REP-007, REP-008, REV-001, REV-002, REV-003, REV-004, REV-005, REV-006, REV-007, REV-008
