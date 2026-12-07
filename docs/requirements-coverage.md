# Requirements coverage, Phases 0 to 15

Date: 2026-12-07. Source: the Master Functional Requirements (193 distinct requirement ids). **Method and limits:** most Built entries are requirements whose ID is named in code, tests or docs; the 88 that nothing names were classified by hand against the code. I did not re-run each requirement's acceptance tests, and a reference by ID is evidence of intent, not proof it passes. Treat Built as 'present', and the Partly and Not built lists as the work remaining.

| Status | Count |
|---|---|
| Built | 131 |
| Partly built | 18 |
| Not built | 23 |
| Out of scope for the synthetic demonstration (decision) | 21 |

## Partly built

| ID | Priority | Requirement | Evidence or reason |
|---|---|---|---|
| ACT-003 | Must | Link exception to source metrics, property, period and business domain. | Exceptions link to property, domain and period; a link to the source metric code is not stored. |
| DAT-001 | Must | Maintain source-to-target lineage for every certified KPI and report dataset. | Metric definitions record the source objects in the KPI dictionary and registry; no machine-readable lineage endpoint. |
| DAT-004 | Must | Maintain historical snapshots and effective-dated hierarchy/status changes. | Snapshots exist (pace, occupancy, ownership); effective-dated hierarchy is limited to account mapping. |
| DAT-008 | Should | Maintain effective-dated mappings for accounts, properties, campaigns, vendors and statuses. | `dw.AccountMapping` is effective-dated; property, vendor and status mappings are not. |
| DAT-009 | Should | Provide data-quality scorecards by domain/source/property/period. | Data quality results by rule and dataset on Data health; no scorecard by domain/property/period. |
| ENT-007 | Should | Offer configurable widgets and role-based dashboard composition. | Persona catalogue composes widgets (`Domain/WorkspaceCatalog.cs`); a user cannot configure their own. |
| GOV-001 | Must | Assign business owner, data steward and technical custodian to every certified metric and dataset. | Owner role per metric exists; steward and custodian are not recorded. |
| GOV-003 | Must | Maintain an assumption register for non-verified business rules and synthetic defaults. | Assumptions are listed in docs; no in-app register. |
| IAM-005 | Must | Separate employee, investor, university-partner and platform-administrator access domains. | Investor and partner views need their own permission and grant; no separate identity domain. |
| INT-001 | Must | Define source integration contracts for identity, property/inventory, leasing, finance and planning data. | Source contracts are documented in the technical architecture only. |
| OPS-002 | Must | Support configurable freshness classes and critical-metric staleness thresholds. | Datasets carry a next-expected time; no configurable freshness classes or per-metric thresholds. |
| OPS-003 | Should | Provide incident communication, service status banners and runbook references. | Runbooks exist (`docs/runbooks/`); no in-app incident banner. |
| P3-003 | Must | Generate partner-approved KPI packs with agreement version and reporting period. | Partnership KPIs and obligations exist; no generated partner KPI pack. |
| POR-003 | Must | Separate property operation, legal ownership entity, fund/JV, manager and university partner. | Ownership vehicles and agreements exist; managers and entities are not separate dimensions. |
| POR-006 | Must | Support on-campus, off-campus, mixed-use and scattered-site configurations where applicable. | Property types in the seed; scattered-site is not modelled. |
| POR-007 | Should | Maintain property business plan, underwriting baseline and approved annual targets. | Underwriting NOI and plan milestones exist (Phase 12); approved annual targets only as budget. |
| POR-009 | Should | Provide a property profile with contacts, documents, market, campus, services and project relationships. | Property profile with inventory and dashboard; no contacts or documents. |
| REP-004 | Must | Support scheduled report delivery to approved internal recipients. | Schedules are claimed and run in app (Phase 11); delivery outside the app is not built. |

## Not built

| ID | Priority | Requirement | Evidence or reason |
|---|---|---|---|
| ACT-001 | Must | Create exceptions from configured business rules and thresholds. | No rules engine: exceptions are seeded, not raised from thresholds, so there is no duplicate suppression. Needs a rule table and a decision on dataset-level exceptions (see phase-13-15-plan). |
| ACT-005 | Must | Suppress duplicate/noisy alerts and allow controlled acknowledgement. | No rules engine: exceptions are seeded, not raised from thresholds, so there is no duplicate suppression. Needs a rule table and a decision on dataset-level exceptions (see phase-13-15-plan). |
| ACT-006 | Should | Link actions to initiatives, business-plan goals and expected financial outcome. | No initiative or expected-outcome link on an action. |
| DAT-005 | Must | Quarantine unknown, duplicate, malformed or unmapped source records rather than silently discard them. | No ingestion: the synthetic seed is loaded by script, so there is nothing to quarantine. |
| DAT-007 | Should | Reconcile warehouse aggregates to source-system control totals. | No source control totals exist in synthetic data; finance bridge reconciles within the warehouse. |
| DEV-005 | Should | Compare project underwriting with actual results and updated forecast. | Development shows budget, schedule and forecast at completion; no underwriting-versus-actual or cross-project comparison. |
| DEV-006 | Should | Support stage-gate approvals and evidence links. | No stage-gate approvals or evidence links. |
| DEV-007 | Should | Compare cost, schedule and operating outcomes across completed projects. | Development shows budget, schedule and forecast at completion; no underwriting-versus-actual or cross-project comparison. |
| ENT-008 | Should | Provide cross-domain search over accessible properties, reports, metrics, actions and projects. | No cross-domain search. |
| ENT-009 | Should | Support user annotations and commentary attached to a period or metric. | No annotations on a period or metric (actions have comments only). |
| GOV-004 | Should | Operate a recurring metric certification/review calendar. | No certification calendar and no glossary. |
| GOV-005 | Should | Maintain a business glossary and approved synonym set. | No certification calendar and no glossary. |
| IAM-004 | Must | Support temporary delegated access with approver, reason, constrained scope and expiry. | No delegated temporary access. |
| IAM-006 | Should | Provide periodic access certification and stale-grant review. | No access certification or stale-grant review. |
| INT-005 | Should | Detect schema drift and quarantine incompatible feeds. | No ingestion: the synthetic seed is loaded by script, so there is nothing to quarantine. |
| P3-005 | Should | Compare P3 project delivery, operating outcomes and approved financial commitments. | No partner packs archive, issue log or financial linkage. |
| P3-006 | Bonus | Provide a secure partner-facing report portal with tenant isolation. | No partner packs archive, issue log or financial linkage. |
| P3-007 | Should | Link partnership performance to project and asset financial outcomes. | No partner packs archive, issue log or financial linkage. |
| POR-008 | Should | Maintain lifecycle state: acquisition, development, lease-up, stabilized, repositioning, disposition or other configured state. | No lifecycle state on a property. |
| REP-006 | Should | Support report commentary and annotation with author/time. | No report commentary, meeting packs or follow-up actions from a report. |
| REP-007 | Should | Support recurring meeting packs and agenda-linked performance views. | No report commentary, meeting packs or follow-up actions from a report. |
| REP-008 | Should | Support approved action follow-up from report findings. | No report commentary, meeting packs or follow-up actions from a report. |
| REV-005 | Should | Forecast cash collections using approved history and source status. | No collections forecast; receivables aging only. |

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

## Built, by id reference or by hand

LEG-002 is built by design: the legal register holds dates, owners and statuses only and the assistant has no document tool, so neither can present a legal interpretation.

ACT-002, ACT-004, ACT-007, AI-001, AI-002, AI-003, AI-004, AI-005, AI-006, AI-007, AI-009, AST-001, AST-002, AST-003, AST-004, AST-005, AST-006, DAT-002, DAT-003, DAT-006, DEV-001, DEV-002, DEV-003, DEV-004, ENT-001, ENT-002, ENT-003, ENT-004, ENT-005, ENT-006, EXP-001, EXP-003, EXP-004, EXP-005, EXP-006, EXP-007, EXP-008, EXP-009, EXP-010, FIN-001, FIN-002, FIN-003, FIN-004, FIN-005, FIN-006, FIN-007, FIN-008, FIN-009, FIN-010, FIN-011, FIN-012, FIN-013, FIN-014, GOV-002, IAM-002, IAM-003, IAM-007, INV-001, INV-002, INV-003, LEA-001, LEA-002, LEA-003, LEA-004, LEA-005, LEA-006, LEA-007, LEA-008, LEA-009, LEA-010, LEA-011, LEA-012, LEA-013, LEA-014, LEA-015, LEG-001, LEG-003, MKT-001, MKT-002, MKT-003, MKT-004, MKT-005, MKT-006, MNT-001, MNT-002, MNT-003, MNT-004, MNT-005, MNT-006, MNT-007, MNT-008, MNT-009, MNT-010, OCC-001, OCC-002, OCC-003, OCC-004, OCC-005, OCC-006, OCC-007, OCC-008, OCC-009, OCC-010, OPS-001, P3-001, P3-002, P3-004, POR-001, POR-002, POR-004, POR-005, REN-001, REN-002, REN-003, REN-004, REN-005, REN-006, REN-007, REN-008, REP-001, REP-002, REP-003, REP-005, REV-001, REV-002, REV-003, REV-004, REV-006, REV-007, REV-008
