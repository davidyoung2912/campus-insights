# Campus One — Extended Enterprise Applications
## Functional Requirements Document (FRD)

**Applications:** Campus Capital, Campus Projects, Campus Talent, Campus Marketplace and Campus Safety  
**Scope:** Proposed U.S.-only Campus One capabilities  
**Status:** Strategic requirements for discovery, validation, estimation and backlog decomposition; not an approved Campus Apartments commitment.  
**Version:** 1.0 — December 20, 2026

# Executive Summary

This document defines five proposed applications that extend Campus One beyond its original six-app suite. Each adds a distinct constituent audience, business domain and measurable value stream:

1. **Campus Capital** — investor, joint-venture and lender relationships; investment performance, reporting, capital activity and governance.
2. **Campus Projects** — development, construction, renovation and major capital-project delivery from authorization through commissioning and operational handover.
3. **Campus Talent** — employee lifecycle, onboarding, learning, role readiness, workforce planning, development and retention.
4. **Campus Marketplace** — a governed commerce and services ecosystem connecting residents and authorized constituents with approved third-party and Campus-provided services.
5. **Campus Safety** — safety reporting, incident coordination, emergency readiness, response communications, case management and prevention intelligence.

These should be distinct audience experiences built on shared Campus One capabilities: identity and delegated relationships, organization and property scope, canonical data, workflow, documents, communications, approvals, analytics, AI governance, audit and integration. They should not become five unrelated software products, nor should they automatically replace existing authoritative systems.

The business proposition is to extend Campus One into five additional outcome areas:

- **Capital confidence:** more timely, consistent and explainable reporting, partner visibility and risk awareness.
- **Project certainty:** better schedule, budget, quality, change control and operational handover.
- **Workforce capability:** employees who are onboarded, qualified, equipped and supported to deliver consistent outcomes.
- **Resident and partner value:** convenient, trusted services with measurable fulfilment and sustainable economics.
- **Safety and resilience:** improved preparedness, reporting, response coordination and prevention under strong governance.

## Executive recommendations

- Build five distinct applications/workspaces because their audiences, permissions, workflows and risk profiles differ.
- Integrate with designated finance/accounting, project, HR/payroll, learning, payment, access-control and emergency systems. Do not assume Campus One should replace them.
- Require a named business owner and measurable outcome for every major workflow.
- Begin with read-first integration, then controlled workflow creation, then human-approved write-back.
- Use AI for bounded summarization, classification, extraction, detection, drafting and recommendations. Do not delegate final investment, employment, safety, emergency, legal or financial decisions to an LLM.
- Measure end-to-end outcomes, not just logins, clicks or task counts.

| Application | Primary promise | Primary value pool | Main audiences |
|---|---|---|---|
| Campus Capital | Confidence in investment performance and capital stewardship | Capital efficiency, reporting quality, risk visibility, partner trust | Investors, JV partners, lenders, finance and investment teams |
| Campus Projects | Deliver the right asset, at the right cost, at the right time, ready to operate | Schedule, budget, quality, change control, stabilization | Development, project teams, architects, contractors, inspectors, operations |
| Campus Talent | Build a prepared, capable and retained workforce | Time-to-productivity, coverage, compliance, retention, service quality | Employees, managers, HR, trainers, staffing partners |
| Campus Marketplace | Make useful services and commerce accessible and accountable | Resident satisfaction, incremental income, partner value, convenience | Residents, families where authorized, merchants, service providers |
| Campus Safety | Prepare, coordinate, respond and learn | Response quality, readiness, reduced preventable harm, resilience | Residents, staff, safety teams, property leadership, authorized partners |

# 1. Product Principles and Shared Requirements

## 1.1 Relationship to the existing Campus One suite

The original applications remain: Campus Insights (employee intelligence and analytics), Campus Leasing (prospect and applicant journeys), Campus Living (resident experience), Campus Family (authorized supporters and guarantors), Campus Crew (vendors and field execution) and Campus Connect (university/P3 relationships).

The five extensions connect these experiences to capital, project delivery, workforce, optional services and safety. They should share platform services but retain distinct application navigation, audience-specific language and authorization policies.

## 1.2 Scope boundaries

Campus Capital is not the accounting ledger, treasury platform or fund administrator. Campus Projects is not automatically a replacement for project scheduling, BIM or construction accounting. Campus Talent is not automatically an HRIS, payroll, benefits, ATS or LMS replacement. Campus Marketplace is not automatically the merchant of record or payment processor. Campus Safety is not an emergency dispatch, law-enforcement, fire, EMS, alarm or access-control replacement.

## 1.3 Requirement conventions

**Must** means required for a credible production capability; **Should** means important but potentially phased; **Could** means optional expansion. Each requirement includes an observable behavior and intended business result. Priorities must be revalidated during discovery.

## 1.4 Shared functional requirements

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| SH-001 | Must | Support one person having multiple independent roles, relationships and app entitlements. | A person who is both employee and resident receives only the permissions active in the current context. |
| SH-002 | Must | Evaluate identity, app audience, role, relationship, resource scope, purpose and delegated grant server-side on every access. | Automated positive and negative authorization tests pass across property, entity, project and partner scopes. |
| SH-003 | Must | Scope external users to their organization and explicit assignments. | One vendor, investor or partner cannot see another organization's records. |
| SH-004 | Must | Make delegations explicit, revocable, auditable and time-bounded where appropriate. | Revocation takes effect within a defined security SLA. |
| SH-005 | Must | Require server-side authorization for all privileged actions, regardless of UI or AI recommendation. | Direct API and forged-request tests are denied. |
| SH-006 | Should | Permit context switching between authorized roles without merging their permissions. | Multi-role users can switch context safely. |
| SH-010 | Must | Register authoritative source, data owner, refresh expectation, lineage and permitted use for each integrated domain. | Users can distinguish authoritative, derived, stale and unknown data. |
| SH-011 | Must | Translate vendor schemas through source adapters into stable Campus domain contracts. | Application APIs are not coupled to one vendor's schema. |
| SH-012 | Must | Support idempotency, retry, dead-letter handling, replay and reconciliation. | Integration failures can be recovered and audited. |
| SH-013 | Must | Use BIGINT primary/foreign keys internally and GUID identifiers in public routes, DTOs and client contracts. | No database integer identifiers leak through APIs. |
| SH-014 | Must | Audit material actions, approvals, disclosures, access grants and AI-assisted recommendations. | A reviewer can reconstruct who/what/when/why with evidence and policy version. |
| SH-015 | Must | Display source freshness and availability for operationally significant records. | Stale data is not presented as current. |
| SH-016 | Should | Publish versioned domain events for material state changes. | Mycroft and cross-app workflows can react reliably. |
| SH-020 | Must | Support workflow owner, status, due date, dependency, evidence, approval and escalation. | Work is measurable from assignment to verified completion. |
| SH-021 | Must | Make notifications role-aware and prevent sensitive content from reaching unauthorized channels. | The correct person receives an appropriate prompt. |
| SH-022 | Must | Persist notifications independently of SignalR connection state. | Offline users do not lose important notifications. |
| SH-023 | Should | Use SignalR for real-time delivery while retaining a durable in-app inbox. | Real-time delivery does not become the system of record. |
| SH-024 | Should | Use Slack only for approved internal collaboration; link back to authorized Campus One records. | Slack is not the workflow or audit record. |
| SH-025 | Must | Require explicit approval for high-impact actions and record approver identity and decision. | Consequential actions remain accountable. |
| SH-030 | Must | Restrict AI to approved, permission-filtered typed tools and data products. | Authorization is checked again at tool execution. |
| SH-031 | Must | Link factual AI explanations to supporting records where the workflow requires evidence. | Users can inspect the evidence. |
| SH-032 | Must | Validate AI output schema and policy before changing workflow state or delivering externally. | Invalid or unsafe output is rejected or reviewed. |
| SH-033 | Must | Prohibit AI final decisions about employment, investment, legal, safety, emergency, credit or eligibility matters. | Human accountability is preserved. |
| SH-034 | Should | Evaluate AI accuracy, groundedness, escalation, fairness, latency and cost. | Quality and operating risk are measurable. |
| SH-035 | Should | Let users flag incorrect recommendations and provide feedback. | Quality can improve systematically. |

All applications must be responsive across phone, tablet and desktop; accessible; resilient to source outages; instrumented with correlation IDs and service telemetry; and support secure uploads, malware scanning, retention policies and clear stale/unknown states.

# 2. Campus Capital

## 2.1 Vision and business outcomes

Campus Capital is the investment and capital-partner experience for Campus Apartments and authorized external stakeholders. It provides a controlled, explainable view of investment entities, property and portfolio performance, capital activity, reporting packages, milestones and approved communications. It coordinates approved information from authoritative systems rather than becoming the ledger or fund administrator.

Target outcomes: reduce report preparation and reconciliation effort; improve reporting timeliness and consistency; provide appropriate partner visibility; identify covenant, funding and performance exceptions earlier; improve internal capital decision preparation; and preserve a durable history of partner communications and acknowledgements.

## 2.2 Personas

- **CA01 Investor / Limited Partner:** external capital participant requiring controlled visibility into specific investments or entities.
- **CA02 Joint-Venture Partner / Co-Investment Representative:** authorized organization representative requiring entity-specific reporting, approvals and coordination.
- **CA03 Lender / Debt Capital Partner:** lender or servicer representative receiving defined financial, operating and covenant reporting.
- **CA04 Capital Relations / Investor Relations Manager:** Campus relationship owner for reporting calendars, partner communications, inquiries and service quality.
- **CA05 Investment Manager / Asset Investment Lead:** internal decision-maker monitoring performance, business plans, capital needs and investment risks.
- **CA06 Capital Accounting / Finance Analyst:** validates inputs, reconciliations, reporting schedules, capital activity and evidence.
- **CA07 Executive Investment Committee Member:** reviews investment recommendations, approvals, exceptions and portfolio-level decisions.

## 2.3 Functional requirements

### Entity access and partner administration

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| CAP-001 | Must | Model legal entities, funds, investments, properties, capital partners and their relationships independently of user accounts. | A partner sees only investments linked to its approved relationship. |
| CAP-002 | Must | Configure access by entity, investment, document class, reporting period and permitted action. | Cross-investment disclosure tests fail safely. |
| CAP-003 | Must | Invite external users through verified organization and identity workflows with explicit access grants. | Invitation and acceptance are auditable. |
| CAP-004 | Must | Support multiple representatives per partner with distinct permissions and delegated administration. | No shared credentials are required. |
| CAP-005 | Must | Support effective dates, expiry, suspension and revocation of grants. | Outdated partner access is removed promptly. |
| CAP-006 | Should | Provide a partner landing page with authorized investments, open requests and recently published reports. | Reduces navigation and routine support enquiries. |

### Performance and reporting

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| CAP-010 | Must | Present approved investment and portfolio measures with definition, period, source and as-of timestamp. | Users can inspect what a metric means and when it was measured. |
| CAP-011 | Must | Distinguish actuals, budget, forecast, underwriting and scenario values. | Unlike values are not conflated. |
| CAP-012 | Must | Compare performance across reporting periods and business-plan milestones. | Variance and trend are visible. |
| CAP-013 | Must | Assemble reporting packages from approved, versioned data snapshots. | Reduces manual report production. |
| CAP-014 | Must | Preserve each published report's exact snapshot, definitions, approvals, attachments and publication timestamp. | Reproducible reporting and audit. |
| CAP-015 | Must | Track draft, validation, approved, published, superseded and withdrawn states. | Draft information cannot be mistaken for approved reporting. |
| CAP-016 | Should | Support templates by investor, JV, lender, fund or entity relationship. | Reduces repeated manual formatting while preserving disclosure rules. |
| CAP-017 | Should | Show source and reconciliation status for material financial values. | Speeds review and reduces disputes. |
| CAP-018 | Could | Provide controlled downloads with watermarking and access logging. | Supports partner use while tracking disclosure. |

### Capital activity and communication

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| CAP-020 | Must | Display approved capital calls, contributions, distributions and configured events from designated sources. | Improves visibility without becoming the ledger. |
| CAP-021 | Must | Show status, effective/due dates, amount, entity and source reference where permitted. | Makes obligations understandable. |
| CAP-022 | Must | Deliver capital notices and supporting documents securely. | Reduces sensitive email attachments. |
| CAP-023 | Must | Track acknowledgement where required without treating receipt as legal acceptance unless defined. | Evidence of communication is available. |
| CAP-024 | Must | Route partner inquiries to an authorized owner and track response SLA. | Improves partner service. |
| CAP-025 | Should | Require designated approval for report publication and selected partner communications. | Prevents premature disclosure. |
| CAP-026 | Should | Maintain searchable, permission-filtered history of documents and communications. | Reduces historical retrieval effort. |

### Covenant, risk and decision support

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| CAP-030 | Must | Configure covenant/reporting obligations with source, threshold, calculation, due date and owner. | Obligations are visible and assigned. |
| CAP-031 | Must | Mycroft monitors approved measures and creates evidence-backed exceptions. | Potential issues are surfaced earlier. |
| CAP-032 | Must | Distinguish confirmed breach, approaching threshold, missing data and unverified condition. | Incomplete feeds do not create false breach declarations. |
| CAP-033 | Must | Assign exception owner, due date, evidence and resolution state. | Alerts become accountable work. |
| CAP-034 | Should | AI summarizes variance drivers and assembles evidence for analyst review. | Reduces investigation time. |
| CAP-035 | Should | Support stress tests and sensitivity scenarios using approved assumptions. | Improves decision preparation. |
| CAP-040 | Must | Create decision briefs linking recommendation, assumptions, alternatives, risks, evidence and approvals. | Improves investment committee readiness. |
| CAP-041 | Must | Version scenario assumptions and separate them from actual results. | Prevents hypothetical values being mistaken for actuals. |
| CAP-042 | Should | Compare current performance with approved investment thesis and business plan. | Identifies thesis drift. |
| CAP-043 | Should | AI may identify unusual changes or missing evidence but cannot make the final investment recommendation. | Supports insight while preserving judgement. |
| CAP-044 | Should | Record decision, conditions, approver and subsequent review date. | Enables learning from prior decisions. |

## 2.4 AI agents

- **Capital Reporting Agent:** assembles draft packages and checks missing sections; finance approves publication.
- **Covenant Watch Agent:** monitors configured measures and distinguishes threshold proximity from data gaps; authorized staff review exceptions.
- **Investor Inquiry Agent:** answers from published, permission-scoped material and routes anything outside the user's entitlement.
- **Performance Explanation Agent:** drafts evidence-linked explanations of variance.
- **Investment Briefing Agent:** assembles assumptions, alternatives and evidence; investment committee decides.

## 2.5 Integrations and KPIs

Integrations: accounting/GL, treasury or capital administration, investment/entity register, Entrata and other approved property sources, budgeting/underwriting, document management, e-signature and identity provider.

KPIs: reporting hours per cycle; on-time publication; post-publication reconciliation adjustments; unresolved exception age; inquiry response time; partner self-service rate; obligations identified before due date; time from close to approved publication.

Controls: strict entity isolation; immutable publication/access audit; retention and legal hold; no sensitive investor information in broad Slack or notification previews; separate AI retrieval partitions for each partner relationship. Legal and finance must review disclosure and communications policies.

# 3. Campus Projects

## 3.1 Vision and business outcomes

Campus Projects coordinates development, construction, renovation and major capital projects from authorization through operational handover. Its differentiator is continuity between what was approved, what is being built, what changed, what was inspected, what was accepted and what operations inherits.

Outcomes: improve on-time/on-budget delivery; reduce avoidable change and rework; shorten approval and dependency delays; improve forecast final cost and schedule visibility; improve quality and commissioning; reduce time between substantial completion and operational readiness.

## 3.2 Personas

- **PJ01 Development Executive / Project Sponsor:** owns business case, scope, funding authorization and executive decisions.
- **PJ02 Development Manager / Project Director:** accountable for delivery, milestones, budget, coordination and escalation.
- **PJ03 Owner's Representative / Construction Manager:** represents Campus in daily delivery, inspections and issue resolution.
- **PJ04 Architect / Design Consultant:** coordinates design deliverables, revisions, RFIs and design intent.
- **PJ05 General Contractor / Construction Manager:** coordinates site execution, subcontractors, schedule, quality and progress.
- **PJ06 Specialty Contractor / Trade Partner:** executes assigned scope and submits required evidence.
- **PJ07 Inspector / Commissioning Agent:** performs inspections, tests, deficiency verification and commissioning.
- **PJ08 Procurement / Contract Administrator:** manages bid packages, contracts, insurance, commitments and change approvals.
- **PJ09 Finance / Project Controls Analyst:** monitors approved budget, commitments, actuals, forecast and draw packages.
- **PJ10 Future Property Operations / Facilities Representative:** ensures assets, documentation and procedures are ready for the receiving team.

## 3.3 Functional requirements

### Portfolio governance and design coordination

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| PRJ-001 | Must | Maintain project register with location, owner, type, stage, approved scope, budget, schedule baseline and governance status. | One portfolio view of project commitments. |
| PRJ-002 | Must | Configure stage gates, required evidence, approvers and exit criteria. | Projects cannot advance without required decisions. |
| PRJ-003 | Must | Maintain decision log with alternatives, rationale, approver, date and evidence. | Decisions are traceable and not repeatedly reopened. |
| PRJ-004 | Must | Enforce project- and organization-specific roles. | Contractors see only assigned projects and packages. |
| PRJ-005 | Must | Show project status and data freshness by source. | Stale schedule/cost information is identified. |
| PRJ-006 | Should | Compare projects using consistent definitions and reporting periods. | Executive prioritization is meaningful. |
| PRJ-010 | Must | Link approved scope packages to design deliverables, contracts, schedule activities and acceptance criteria. | Reduces scope ambiguity. |
| PRJ-011 | Must | Version documents with status, author, reviewer, effective date and superseded relationship. | Teams use current approved documents. |
| PRJ-012 | Must | Route RFIs, submittals and clarifications to reviewers with due dates and escalation. | Reduces design decision latency. |
| PRJ-013 | Must | Support approve, reject, revise or conditional response with comments and attachments. | Review outcomes are traceable. |
| PRJ-014 | Must | Link design issues, RFI responses, drawing revisions, change requests and affected work packages. | Downstream impacts are visible. |
| PRJ-015 | Should | AI extracts proposed dates, entities and requirements from documents for human verification. | Reduces indexing effort without treating extraction as approved fact. |
| PRJ-016 | Should | Provide mobile access to authorized current drawings and field documents. | Reduces field delays. |

### Schedule, cost and change control

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| PRJ-020 | Must | Store controlled schedule baseline and compare current forecast against it. | Schedule variance is consistently measured. |
| PRJ-021 | Must | Milestones include owner, dependencies, planned/forecast/actual dates and evidence. | Critical dependencies are visible. |
| PRJ-022 | Must | Contractors submit progress against assigned work packages with evidence. | Improves progress visibility. |
| PRJ-023 | Must | Deterministic rules identify overdue, blocked and at-risk milestones. | Earlier escalation. |
| PRJ-024 | Should | Mycroft correlates delay, unresolved RFI, long-lead item and approval bottleneck signals. | Compounded schedule risk is surfaced. |
| PRJ-025 | Should | AI summarizes progress reports and flags contradictions with schedule evidence. | Reduces review effort and highlights uncertainty. |
| PRJ-026 | Could | Scenario tools compare recovery options and resource constraints. | Supports recovery planning. |
| PRJ-030 | Must | Distinguish approved budget, committed cost, actual cost, pending change, contingency, forecast final cost and variance. | Prevents misleading project cost views. |
| PRJ-031 | Must | Link commitments to vendor, contract, scope, cost code, approval and source reference. | Cost exposure is traceable. |
| PRJ-032 | Must | Change requests include cause, description, cost/schedule impact, alternatives, evidence and approvals. | Improves change decisions. |
| PRJ-033 | Must | Enforce configurable approval thresholds and separation of duties. | Unauthorized commitments are prevented. |
| PRJ-034 | Must | Approved changes update baselines through a versioned process. | Current baseline remains reliable. |
| PRJ-035 | Should | Compare invoices/pay applications with commitments and progress evidence; route discrepancies. | Reduces overpayment and payment delay risk. |
| PRJ-036 | Should | AI classifies change narratives and finds similar historical issues for reviewer consideration. | Improves consistency and review speed. |

### Quality, commissioning and handover

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| PRJ-040 | Must | Support configurable inspections, assigned inspectors, results, photos and corrective actions. | Standardizes quality evidence. |
| PRJ-041 | Must | Deficiencies include severity, location, responsible party, due date, status, evidence and verification. | Drives closure rather than passive recording. |
| PRJ-042 | Must | Where independent verification is required, the correcting party cannot self-verify closure. | Protects acceptance integrity. |
| PRJ-043 | Must | Commissioning records link system, equipment, test, result, issue, resolution and acceptance. | Improves operational readiness. |
| PRJ-044 | Should | Show open critical deficiencies by building, system, contractor and handover milestone. | Prevents late turnover surprises. |
| PRJ-045 | Should | AI identifies recurring deficiency patterns and proposes preventive review areas. | Reduces repeated defects. |
| PRJ-050 | Must | Define handover package: asset register, warranties, manuals, as-builts, commissioning, permits, training and open items. | Complete handover. |
| PRJ-051 | Must | Transferred assets have stable identity, location, category, warranty and maintenance data where available. | Assets are maintainable from day one. |
| PRJ-052 | Must | Operations can accept, conditionally accept or reject handover items with reasons. | Receiving-team readiness is explicit. |
| PRJ-053 | Must | Track unresolved defects through post-completion and warranty periods. | Protects warranty claims. |
| PRJ-054 | Should | Link completion to leasing readiness, property onboarding and operating-system setup milestones. | Reduces delay before revenue-producing operation. |
| PRJ-055 | Should | Compare project assumptions with early operating performance after opening. | Improves future design and underwriting. |

## 3.4 AI agents, integrations and KPIs

Agents: **Project Controls Agent** (schedule/cost/dependency risk); **RFI and Submittal Triage Agent** (metadata and routing proposal); **Change Impact Agent** (linked scope/cost/schedule evidence); **Field Evidence Agent** (proposed photo/inspection classification, never quality certification); **Handover Completeness Agent** (checks required closeout records); **Portfolio Lessons Agent** (recurring design and contractor patterns).

Integrations: project scheduling, construction management/document control, BIM repositories, procurement/contracts, accounting/AP, e-signature, Campus Crew, Campus Insights, Campus Connect and property/PMS onboarding.

KPIs: milestones on baseline; forecast final cost variance; change-order value and cycle time by cause; RFI/submittal turnaround; critical deficiencies at handover; first-pass handover completeness; time from substantial completion to operational readiness; early-life maintenance defects; reporting preparation hours.

No agent may approve a change order, payment application, contract, schedule baseline or substantial-completion acceptance. Field photo location/tracking requires explicit policy and legal review.

# 4. Campus Talent

## 4.1 Vision and business outcomes

Campus Talent is the employee and workforce capability experience. It helps Campus recruit, onboard, prepare, schedule, develop and retain a capable workforce. It is not assumed to replace HRIS, payroll, benefits, ATS or LMS. It connects people processes with the skills and readiness required to operate properties well.

Outcomes: reduce time from hire to independent role readiness; improve training and qualification currency; reduce staffing gaps during peak periods; improve manager visibility into capability and coverage; support retention and internal mobility; connect learning to service and operating outcomes.

## 4.2 Personas

- **TA01 Prospective Employee / Candidate:** explores roles and completes approved recruiting steps.
- **TA02 New Hire:** completes onboarding, orientation, training and initial milestones.
- **TA03 Frontline Property Employee:** leasing, resident service, maintenance or other on-site employee needing role-specific information and support.
- **TA04 Property / Regional Manager:** accountable for staffing, onboarding, coaching, coverage and team readiness.
- **TA05 HR / People Operations Partner:** owns employee lifecycle processes, policy and sensitive HR routing.
- **TA06 Learning and Development / Training Administrator:** manages curricula, content, certifications and effectiveness.
- **TA07 Workforce Planning / Scheduling Coordinator:** plans staffing levels, shift demand and coverage.
- **TA08 Internal Subject-Matter Expert / Trainer:** provides mentoring, knowledge and structured training.
- **TA09 Senior Leadership / Workforce Strategy Owner:** reviews aggregate workforce health, capacity, capability and retention.

## 4.3 Functional requirements

### Employee workspace and preboarding

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| TAL-001 | Must | Provide employee landing page with role, location, manager, onboarding, required learning and assigned actions from authoritative sources. | Employees know what to do without searching multiple systems. |
| TAL-002 | Must | Distinguish employee identity, job assignment, manager relationship, location and temporary duty. | Accurate scope and routing. |
| TAL-003 | Must | Display approved role expectations, policies, training requirements and support contacts. | Faster self-service and clarity. |
| TAL-004 | Must | Allow permitted profile updates and route restricted changes to authoritative HR process. | Less manual administration without duplicating HR. |
| TAL-005 | Should | Provide role-aware daily workspace with shifts, tasks, learning and notices. | Better focus and readiness. |
| TAL-010 | Must | Display approved role descriptions, locations and requirements from recruiting source. | Consistent candidate experience. |
| TAL-011 | Must | Show candidate status only when authoritative and permitted for disclosure. | Avoids misleading status. |
| TAL-012 | Must | Give accepted candidates a preboarding checklist with owners, due dates and authoritative completion links. | Reduces start-date blockers. |
| TAL-013 | Must | Track readiness dependencies such as equipment, access, manager assignment and training enrollment. | More productive first day. |
| TAL-014 | Should | AI answers approved role/onboarding questions and routes personal or sensitive questions to HR. | Reduces repetitive HR enquiries. |

### Onboarding, learning and competency

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| TAL-020 | Must | Configure role onboarding paths with milestones, learning, shadowing, practice and manager verification. | Consistent time-to-readiness. |
| TAL-021 | Must | Give required tasks an owner, due date, status, evidence and escalation. | Prevents incomplete onboarding. |
| TAL-022 | Must | Let managers verify demonstrated competencies using defined rubrics. | Distinguishes course completion from practical capability. |
| TAL-023 | Must | Show readiness with unmet requirements and supporting evidence. | Managers know whether duties can be assigned. |
| TAL-024 | Should | Provide role checklists for leasing season, turns, move-in and other recurring cycles. | Better peak-period preparation. |
| TAL-030 | Must | Assign learning paths by role, property, responsibility, policy and effective date. | Relevant learning reaches the right people. |
| TAL-031 | Must | Track enrollment, progress, completion, assessment and expiry where supported by source. | Reliable training currency. |
| TAL-032 | Must | Version training content with effective date and owner. | Employees receive current procedures. |
| TAL-033 | Must | Search approved knowledge articles with source and review date. | Faster consistent answers. |
| TAL-034 | Should | Recommend learning from role requirements, verified gaps and employee development goals. | More targeted development. |
| TAL-035 | Should | Capture learner/trainer feedback and flag unclear or outdated content. | Improves learning quality. |
| TAL-036 | Could | Support microlearning and scenario simulations for selected frontline procedures. | Better knowledge retention. |

### Workforce planning and development

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| TAL-040 | Must | Show approved staffing plans, role coverage and vacancies for authorized scope. | Earlier awareness of staffing gaps. |
| TAL-041 | Must | Compare required coverage with scheduled/confirmed availability from authoritative sources. | Identifies coverage shortfalls. |
| TAL-042 | Must | Route gaps to authorized managers with due dates and approved options. | Faster resolution. |
| TAL-043 | Should | Support seasonal demand assumptions for leasing, turns and move-in. | Better peak-season planning. |
| TAL-044 | Should | AI forecasts workload pressure from approved historical/planned data. | Better planning, not automated employment decisions. |
| TAL-045 | Must | Do not independently change pay, employment status, entitlements or disciplinary records. | Protects employment governance. |
| TAL-050 | Must | Allow employees/managers to record agreed development goals and review milestones. | Makes development actionable. |
| TAL-051 | Must | Record coaching actions and follow-up with appropriate access restrictions. | Improves coaching continuity. |
| TAL-052 | Must | Support discovery of internal roles and published career requirements. | Encourages internal mobility. |
| TAL-053 | Should | Collect employee feedback through approved privacy-aware mechanisms. | Surfaces systemic issues. |
| TAL-054 | Should | Show aggregate retention/engagement indicators only where cohort size and privacy rules permit. | Supports leadership without exposing individuals. |
| TAL-055 | Could | AI helps employees create development plans and managers prepare coaching conversations using authorized context. | Better development support with human control. |
| TAL-060 | Must | Send approved aggregate workforce measures to Campus Insights with lineage and privacy thresholds. | Connects workforce readiness to business outcomes. |
| TAL-061 | Should | Compare training/readiness with service and operating measures at suitable aggregate levels. | Tests learning effectiveness. |
| TAL-062 | Should | Show time-to-fill, time-to-productivity, coverage, training currency and retention trends. | Supports workforce investment decisions. |

## 4.4 AI agents, integrations and KPIs

Agents: **Onboarding Navigator** (guides milestones and detects blockers); **Role Readiness Coach** (explains competencies and learning); **Knowledge Concierge** (answers from approved policy); **Coverage Forecast Agent** (highlights staffing pressure); **Learning Effectiveness Agent** (aggregate learning/outcome analysis); **Manager Preparation Agent** (organizes goals and employee-provided context).

Integrations: HRIS, ATS, payroll/time, LMS/certifications, scheduling/workforce management, identity provisioning, Campus Insights and Campus Crew where workflows overlap.

KPIs: time-to-productivity; onboarding completion by target; training completion/expiry; time to fill critical roles; uncovered shifts; internal fill rate; aggregate turnover/retention; self-service resolution; manager onboarding administration time.

Do not rank candidates, infer protected characteristics, recommend termination, determine compensation or promotion, diagnose health, or create hidden employee surveillance profiles. Employment-related analytics require HR/legal/fairness review.

# 5. Campus Marketplace

## 5.1 Vision and business outcomes

Campus Marketplace is a trusted commerce and services layer around Campus communities. Residents and explicitly authorized users discover, compare and access approved services from Campus, university and third-party providers. Initial categories might include moving/storage, furniture, cleaning, laundry, local merchants, transportation, meal options and technology support.

Outcomes: improve convenience and satisfaction; provide optional services without burdening the lease; create incremental revenue or negotiated value; reduce friction in move-in/out; measure fulfilment and partner quality; offer providers a controlled channel to reach relevant audiences.

## 5.2 Personas

- **MK01 Resident Shopper / Service Seeker:** discovers and purchases or requests optional services.
- **MK02 Parent / Authorized Supporter:** discovers or pays for selected services only where resident delegation permits.
- **MK03 Merchant / Service Provider Owner:** manages business listing, offer, fulfilment and commercial relationship.
- **MK04 Provider Staff / Fulfilment Worker:** fulfils assigned orders with minimum necessary information.
- **MK05 Marketplace Partner Manager:** owns provider onboarding, commercial terms, quality and performance.
- **MK06 Marketplace Operations / Customer Support Specialist:** handles orders, refunds, complaints and exceptions.
- **MK07 Marketplace Finance / Revenue Analyst:** manages commissions, settlement reconciliation, refunds and unit economics.
- **MK08 University / Local Community Partner:** promotes selected services, events or offers to a defined audience.

## 5.3 Functional requirements

### Catalog and provider governance

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| MKT-001 | Must | Maintain approved products/services/offers with provider, category, terms, eligibility and availability. | Trusted discovery. |
| MKT-002 | Must | Target listings by property, geography, date and approved eligibility rules. | Relevant offers reach eligible users. |
| MKT-003 | Must | Disclose provider, fulfilment party, price, fees, cancellation terms and Campus relationship/sponsorship. | Transparent expectations. |
| MKT-004 | Must | Route listing changes through review where policy requires. | Prevents misleading content. |
| MKT-005 | Must | Support active, paused, expired, rejected and withdrawn states. | Removes stale offers. |
| MKT-006 | Should | Search/filter by category, location and availability. | Reduces discovery time. |
| MKT-007 | Should | Personalize from explicit preferences with an opt-out. | Improves discovery and preserves choice. |
| MKT-010 | Must | Onboard provider with legal identity, authorized contacts, coverage, payment/settlement details and required documents. | Reduces partner risk. |
| MKT-011 | Must | Track insurance, licensing and certification expiry/review where applicable. | Prevents overlooked expired credentials. |
| MKT-012 | Must | Require designated Campus approval of providers and record evidence. | Controlled provider admission. |
| MKT-013 | Must | Scope provider users to their organization, listings, orders and assigned services. | Protects customer data. |
| MKT-014 | Must | Allow provider/listing suspension and stop new transactions while retaining records. | Fast response to quality/compliance concerns. |
| MKT-015 | Should | Measure fulfilment, cancellation, complaint and quality performance. | Evidence-based partner management. |

### Transactions, fulfilment and payments

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| MKT-020 | Must | Support configured purchase, booking, service request, redemption or external referral transaction types. | Different commercial models are supported. |
| MKT-021 | Must | Assign unique transaction ID, customer, provider, item/service, price terms, status and timestamps. | Traceable lifecycle. |
| MKT-022 | Must | Confirm accepted transaction and clearly state next step. | Reduces uncertainty. |
| MKT-023 | Must | Give providers only fulfilment information required for assigned transaction. | Minimizes personal data. |
| MKT-024 | Must | Support cancellation, rescheduling, no-show and exception policies by service type. | Predictable handling. |
| MKT-025 | Must | Record completion with evidence or customer confirmation where required. | Fulfilment accountability. |
| MKT-026 | Should | Track status and send time-sensitive reminders. | Fewer missed appointments. |
| MKT-030 | Must | Use approved payment provider; never store raw card credentials in Campus One. | Reduces payment security exposure. |
| MKT-031 | Must | Disclose merchant of record, payment recipient, taxes, fees and refund responsibility for each model. | Clear commercial responsibility. |
| MKT-032 | Must | Reconcile payment, refund, dispute and settlement states against payment provider. | Financial accuracy. |
| MKT-033 | Must | Apply configured authority, reason and approval rules to refunds. | Prevents uncontrolled refunds. |
| MKT-034 | Must | Calculate partner settlement/commission from versioned terms and reconcile before payout. | Reliable partner economics. |
| MKT-035 | Should | Allow finance to investigate exceptions and export reconciliation data. | Reduces settlement administration. |

### Support, quality and ecosystem

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| MKT-040 | Must | Let customers open tracked cases about order, booking, cancellation or provider issue. | Clear support ownership. |
| MKT-041 | Must | Show support staff relevant transaction/policy context without unrelated resident/lease access. | Faster least-privilege resolution. |
| MKT-042 | Must | Record complaint category, provider, resolution, refund/credit and customer response. | Service quality is measurable. |
| MKT-043 | Should | Collect structured post-fulfilment feedback. | Useful provider-quality signals. |
| MKT-044 | Should | Detect repeated complaints/failures and route to partner manager. | Earlier provider intervention. |
| MKT-045 | Could | Add loyalty, bundles or subscriptions after unit economics are validated. | Encourages repeat use without premature complexity. |
| MKT-050 | Should | Allow approved university/local partners to submit offers through controlled workflow. | Expands useful choice. |
| MKT-051 | Should | Support eligibility, redemption limits, dates, geography and usage tracking. | Promotions become measurable. |
| MKT-052 | Should | Measure referrals, redemption and partner outcomes without unnecessary personal disclosure. | Demonstrates partner value. |
| MKT-053 | Could | Consider resident-to-resident resale only after fraud, safety, moderation and liability controls are designed. | Potential circular-economy value with safeguards. |

## 5.4 AI agents, integrations and KPIs

Agents: **Marketplace Concierge** (finds approved services); **Provider Onboarding Agent** (checks document completeness); **Fulfilment Exception Agent** (detects delays and drafts follow-up); **Partner Quality Agent** (summarizes performance); **Offer Performance Agent** (analyzes aggregate campaigns); **Support Resolution Agent** (answers policy-grounded questions and escalates disputes).

Integrations: payment provider, provider verification, catalog/booking systems, Campus Living, Campus Family, Campus Crew, Campus Connect, communications, tax and accounting systems as required by the merchant model.

KPIs: active and repeat users; listing-to-transaction conversion; gross transaction value and net Campus contribution; fulfilment success/on-time rate; cancellation/refund/dispute/complaint rate; provider activation and retention; support contacts per transaction; resident satisfaction; contribution after support and operating costs.

Controls: decide merchant-of-record and liability model before transactions; disclose provider and terms; never condition lease or essential services on marketplace participation; minimize resident data shared with providers; establish fraud, dispute and suspension processes; review commissions, referrals, taxes and data sharing.

# 6. Campus Safety

## 6.1 Vision and business outcomes

Campus Safety is a safety-readiness and incident-coordination environment for residents, employees and authorized partners. It makes it easier to report concerns, understand approved procedures, coordinate responsibilities, communicate verified information and learn from incidents.

It is **not** a replacement for 911, emergency dispatch, law enforcement, fire, EMS, building alarm systems or established emergency protocols. Immediate-danger guidance must direct users to emergency services. The platform must support prevention without becoming generalized surveillance.

Outcomes: easier reporting and correct routing; better emergency preparedness; reduced delay from unclear ownership; better coordination with authorized university partners; accurate incident timelines; systemic improvements from privacy-controlled trend analysis.

## 6.2 Personas

- **SF01 Resident / Safety Reporter:** reports concerns, accesses guidance and receives relevant verified updates.
- **SF02 Property Safety / Incident Coordinator:** triages reports, coordinates internal response and follow-up.
- **SF03 Campus Security / Authorized Response Personnel:** receives assigned information and coordinates under established protocols.
- **SF04 Property / Regional Manager:** oversees property readiness, response accountability and corrective action.
- **SF05 University Safety / Emergency Liaison:** coordinates defined shared-campus or P3 responsibilities.
- **SF06 Facilities / Maintenance Responder:** corrects assigned physical hazards or building issues.
- **SF07 Corporate Risk / Legal / Compliance Reviewer:** oversees policy, reportability, records, insurance and review.
- **SF08 Emergency Preparedness / Business Continuity Coordinator:** owns plans, drills, contact rosters and readiness evidence.
- **SF09 Parent / Authorized Emergency Contact:** receives specifically authorized notices under defined protocol; no general incident access is implied.

## 6.3 Functional requirements

### Preparedness and intake

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| SAF-001 | Must | Display approved property safety information, emergency contacts and instructions with owner/review date. | Current guidance is discoverable. |
| SAF-002 | Must | Clearly direct immediate-danger users to call 911/applicable emergency service and state Campus Safety is not dispatch. | Prevents dangerous reliance on app. |
| SAF-003 | Must | Version emergency plans by property and require designated approval. | Staff use current procedures. |
| SAF-004 | Must | Maintain response rosters, role assignments and escalation contacts with verification dates. | More reliable coordination. |
| SAF-005 | Must | Support drills, participant records, findings and corrective actions. | Demonstrable preparedness. |
| SAF-006 | Should | Surface relevant safety orientation through Campus Living. | Improves resident awareness. |
| SAF-010 | Must | Provide guided concern/incident intake with emergency instructions. | Easier reporting and better initial information. |
| SAF-011 | Must | Distinguish emergency, urgent, routine concern, maintenance hazard and general feedback. | Appropriate routing. |
| SAF-012 | Must | Capture description, location, time, optional attachments and safe contact preference. | Useful initial evidence. |
| SAF-013 | Must | Support anonymous/confidential reporting where policy permits and explain limitations. | Improves access without promising absolute confidentiality. |
| SAF-014 | Must | Provide receipt/reference and explain expected follow-up where appropriate. | Reduces uncertainty. |
| SAF-015 | Must | Apply restricted access based on case sensitivity and role. | Protects reporter and affected people. |
| SAF-016 | Should | Support accessible mobile and low-bandwidth reporting. | Improves reach. |

### Triage, response and communications

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| SAF-020 | Must | Route reports into controlled triage queue with category, severity, property, time, status and owner. | Clear ownership. |
| SAF-021 | Must | Use approved deterministic rules for initial routing by category, location, urgency and protocol. | Consistent routing. |
| SAF-022 | Must | Let authorized coordinators assign, reassign, escalate, hold or close cases with reason. | Accountable case handling. |
| SAF-023 | Must | Record acknowledgement, assignment, response milestones and status changes. | Reliable timeline. |
| SAF-024 | Must | Provide approved escalation and fallback contacts for critical/urgent cases. | No single-channel dependency. |
| SAF-025 | Must | Show queued, delivered, acknowledged or failed notification status where provider evidence exists. | Communication status is visible without equating delivery to response. |
| SAF-026 | Should | Create least-privilege corrective tasks for facilities and field responders. | Enables remediation without exposing full case. |
| SAF-030 | Must | Require designated approver/incident commander for emergency messages under protocol. | Prevents unverified mass messages. |
| SAF-031 | Must | Target messages by approved property/building/audience data. | Reduces missed or misdirected notices. |
| SAF-032 | Must | Support multiple approved channels and track delivery status. | Resilience when a channel fails. |
| SAF-033 | Must | Distinguish verified facts, instructions, unknowns and next update time. | Reduces misinformation. |
| SAF-034 | Must | Allow updates/all-clear only from authorized sources. | Preserves message integrity. |
| SAF-035 | Should | Provide approved scenario templates and accessible formats. | Faster consistent communication. |
| SAF-036 | Must | Exclude sensitive details from lock-screen previews, broad Slack channels and general notifications unless explicitly approved. | Limits disclosure. |

### Case, evidence and prevention

| ID | Priority | Requirement | Business outcome / acceptance evidence |
|---|---|---|---|
| SAF-040 | Must | Maintain controlled timeline of reports, assignments, notes, communications, actions and outcomes. | Reconstructable history. |
| SAF-041 | Must | Preserve attachment uploader, timestamp, access history and retention class. | Evidence integrity. |
| SAF-042 | Must | Restrict note visibility and distinguish observation from opinion or unverified statement. | Better record quality. |
| SAF-043 | Must | Track corrective actions with owner, due date, evidence and independent verification where required. | Turns learning into prevention. |
| SAF-044 | Must | Require closure reason, disposition and required review. | Prevents premature closure. |
| SAF-045 | Should | Create redacted summaries for defined external partners. | Coordination with limited disclosure. |
| SAF-046 | Must | Apply approved retention, legal hold, disclosure and deletion policies. | Defensible information lifecycle. |
| SAF-050 | Must | Mycroft identifies configured trends in incident categories, recurring hazards and overdue actions using privacy-controlled aggregates. | Earlier systemic risk awareness. |
| SAF-051 | Must | Show data coverage, period, source and confidence limitations for trend findings. | Avoids overstating patterns. |
| SAF-052 | Should | Link recurring physical hazards to Campus Crew or designated facilities workflows. | Faster remediation. |
| SAF-053 | Should | Support after-action reviews with lessons, owners and milestones. | Converts experience into readiness. |
| SAF-054 | Should | Show aggregate readiness measures with small-cohort suppression and sensitive detail controls. | Oversight without exposing individuals. |
| SAF-055 | Could | Provide scenario-based training and drill simulations. | Improves preparedness. |

## 6.4 AI agents, integrations and KPIs

Agents: **Safety Intake Assistant** (helps describe a concern and directs emergencies to emergency services); **Triage Support Agent** (suggests category/routing for human confirmation); **Response Coordinator Agent** (prepares checklists and summaries); **Verified Communications Agent** (drafts from confirmed facts/templates for approval); **Corrective Action Agent** (tracks remediation); **After-Action Learning Agent** (organizes timelines and themes for human review).

Integrations: approved emergency notification providers, minimal recipient directory attributes, property/building reference, Campus Crew/facilities, Campus Connect, access/building systems only where approved, incident/insurance/records systems and approved communication providers.

KPIs: report-to-acknowledgement time; acknowledgement-to-triage time; urgent routing within target; notification delivery/acknowledgement; plan review currency; drill completion; corrective action closure; repeat hazard rate; record completeness; user confidence.

Prohibited: AI credibility or blame decisions; dangerousness prediction about named people; facial recognition; autonomous emergency dispatch; suppression of reports; unapproved emergency messages; generalized resident surveillance. Do not launch urgent response until a 24/7 operating model, fallback channels, runbooks and tested escalation exist.

# 7. Cross-App Workflows

## 7.1 Development-to-operating-property lifecycle

Campus Projects defines scope, milestones, assets and handover. Contractors submit progress evidence. Commissioning and deficiency workflows verify readiness. Operations accepts the handover. Campus Insights receives approved operating assumptions and KPI definitions. Campus Leasing receives verified inventory and opening dates. Campus Living activates resident services when acceptance criteria are met.

**Outcome:** shorter time from completion to revenue readiness, fewer missing handover records and fewer early-life maintenance failures.

## 7.2 Investment decision-to-performance lifecycle

Campus Capital presents the approved investment thesis and capital plan. Campus Insights monitors actual performance. Campus Projects tracks capital work. Campus Connect tracks university/P3 commitments. Mycroft creates evidence-backed variance findings. Authorized staff prepare decision briefs and approvals. Campus Capital publishes approved partner reporting.

**Outcome:** better capital allocation, fewer reporting surprises and clearer links between capital deployed and asset outcomes.

## 7.3 Workforce readiness-to-operating performance

Campus Talent tracks role readiness and coverage. Campus Insights monitors aggregate service indicators. Campus Crew coordinates field work. Campus Living captures resident service outcomes. Managers use evidence to target coaching and learning.

**Outcome:** stronger peak-period readiness, lower time-to-productivity and improved service quality.

## 7.4 Marketplace service-to-resident experience

A resident discovers an approved service, books under transparent terms, and the provider receives minimum necessary fulfilment data. Campus Crew coordinates field work where needed. A supporter may pay only with explicit delegation. Campus Living receives appropriate status and Campus Insights measures satisfaction and economics.

**Outcome:** convenience, measurable incremental value and partner accountability.

## 7.5 Safety concern-to-prevention lifecycle

A resident or employee reports a concern. Campus Safety routes it under approved protocol. A physical hazard goes to Campus Crew/facilities. Campus Connect coordinates approved university responsibilities. Mycroft identifies recurring hazards using privacy-controlled aggregates. Corrective actions and reviews improve readiness.

**Outcome:** faster remediation, better communication and fewer repeat hazards.

# 8. Shared Technical and Data Architecture

## 8.1 Recommended approach

Retain the established stack: C# / ASP.NET Core REST APIs, React/TypeScript PWA, SQL Server, OIDC/JWT, durable asynchronous messaging, SignalR for connected-user delivery, Slack for approved internal collaboration, and Claude through a governed AI orchestration service. Begin with a modular monolith or bounded modules; extract services only when scale, security boundary, ownership or deployment independence justifies it.

## 8.2 Shared bounded contexts

Identity and Relationships; Organization and Access Scope; Canonical Property and Asset Model; Documents and Evidence; Workflow and Approvals; Notifications and Communications; Integration Hub; Reporting and Metrics; Mycroft Detection and Findings; AI Orchestration and Agent Tools; Audit, Privacy and Retention; External Partner Management.

## 8.3 Core domain entities

- **Capital:** investment, fund, legal entity, ownership interest, capital partner, reporting package, reporting period, capital event, covenant, obligation, investment thesis, decision brief, approval.
- **Projects:** project, phase, stage gate, scope package, schedule baseline, milestone, work package, contract, commitment, change request, RFI, submittal, inspection, deficiency, asset, commissioning test, handover package.
- **Talent:** employee reference, candidate reference, role assignment, manager relationship, onboarding path, competency, learning path, course, certification, training evidence, staffing plan, coverage requirement, development goal.
- **Marketplace:** provider, provider user, listing, offer, eligibility rule, catalog item, service, booking, order, fulfilment, payment reference, refund, settlement, complaint, rating, partner agreement.
- **Safety:** safety plan, emergency contact, drill, report, case, incident category, severity, assignment, response milestone, communication, evidence item, corrective action, after-action review.

## 8.4 Data ownership pattern

| Domain | Likely authoritative source | Campus One responsibility |
|---|---|---|
| Investment ledger/capital balances | Accounting, fund administration or treasury | Present approved snapshots and coordinate reporting |
| Project schedule/construction documents | Designated project controls/document platform | Campus governance, milestone/risk coordination and handover |
| Employee master/employment status | HRIS | Permitted employee experience and readiness workflow |
| Learning completion | LMS or designated learning platform | Role paths and readiness orchestration |
| Marketplace payment | Payment provider/merchant system | Transaction coordination and reconciliation |
| Property/resident records | Entrata or designated PMS | Approved references and scoped data |
| Emergency response | Established protocols and responders | Intake, coordination and communication; never replace dispatch |

This is a proposed ownership pattern, not a claim about current Campus Apartments systems. Complete a source-of-truth register before implementation.

## 8.5 API and event requirements

- BIGINT keys remain internal; public identifiers are GUIDs.
- Source IDs live in crosswalk tables; APIs use stable Campus domain terms.
- Write operations use idempotency keys.
- Responses expose freshness/source status where material.
- Events are versioned and include tenant/scope, occurred-at, observed-at, correlation and causation IDs; avoid unnecessary sensitive payloads.
- Example events: `CapitalReportPublished`, `CapitalCovenantThresholdApproaching`, `ProjectMilestoneForecastChanged`, `ProjectChangeRequestSubmitted`, `ProjectHandoverAccepted`, `EmployeeOnboardingMilestoneOverdue`, `TrainingCertificationExpiring`, `WorkforceCoverageGapDetected`, `MarketplaceProviderApproved`, `MarketplaceFulfilmentDelayed`, `MarketplaceRefundRequested`, `SafetyReportSubmitted`, `SafetyCaseAssigned`, `EmergencyMessageApproved`, `CorrectiveActionOverdue`.

## 8.6 Notification delivery

Commit domain change and transactional outbox; publish event; resolve authorized recipients and channels; persist durable notification; deliver via SignalR to connected users; send approved internal Slack cards where appropriate; use SMS/email/push only under separate policy; record delivery/acknowledgement evidence. SignalR is not the durable store, Slack is not the workflow record, and emergency communications require a separately tested multi-channel protocol.

# 9. AI Agency Operating Model

Use deterministic C# for permissions, calculations, thresholds, routing, deadlines and state transitions. Use Claude for bounded classification, extraction, summarization, comparison, drafting and evidence-based recommendations. Agents receive narrow typed tools, never unrestricted SQL or generic HTTP access. Authorization is rechecked at tool execution. Output is schema-validated and policy-checked; evidence references are retained; consequential actions require human approval.

| App | Agent | Primary job | Human control |
|---|---|---|---|
| Capital | Capital Reporting Agent | Assemble and validate draft reports | Finance/IR approves publication |
| Capital | Covenant Watch Agent | Monitor thresholds and evidence | Finance/legal reviews exception |
| Capital | Investment Brief Agent | Prepare decision evidence/scenarios | Investment committee decides |
| Projects | Project Controls Agent | Identify schedule/cost/dependency risk | Project manager decides response |
| Projects | Change Impact Agent | Assemble scope/cost/schedule impact | Authorized approver decides |
| Projects | Handover Agent | Check closeout completeness | Operations accepts handover |
| Talent | Onboarding Navigator | Guide milestones and detect blockers | Manager/HR verifies readiness |
| Talent | Knowledge Concierge | Answer policy-grounded questions | HR handles sensitive matters |
| Talent | Coverage Forecast Agent | Highlight staffing pressure | Manager determines staffing |
| Marketplace | Marketplace Concierge | Find approved services | User confirms transaction |
| Marketplace | Fulfilment Agent | Detect delay and coordinate follow-up | Support/partner manager resolves |
| Marketplace | Provider Quality Agent | Summarize performance patterns | Human approves provider action |
| Safety | Safety Intake Assistant | Guide reporting and emergency directions | Human response owner |
| Safety | Triage Support Agent | Suggest routing from approved rules | Coordinator confirms |
| Safety | After-Action Agent | Organize timeline and lessons | Human review/approval |

Autonomy levels: **0 Observe**, **1 Recommend**, **2 Prepare**, **3 Execute bounded low-risk reversible action**, **4 Autonomous consequential action**. Level 4 is not proposed. Level 3 may include an internal reminder or agent-owned follow-up status, not investment publication, project approval, employment action, unapproved refund or emergency message.

# 10. Security, Privacy, Legal and Governance

Common controls: OIDC and MFA for privileged/external access as appropriate; RBAC/ABAC; encryption; vault-managed secrets; audit of access/export/approval/admin changes; minimization and purpose limitation; retention/deletion/legal hold; security monitoring; subprocessor review; secure uploads; periodic access recertification.

Heightened review:
- **Capital:** investor confidentiality, entity separation, financial disclosure, securities-related communications, covenants and material non-public information.
- **Projects:** contract confidentiality, IP, claims, payment evidence, insurance, construction safety and document retention.
- **Talent:** employment privacy, candidate data, accommodations, protected characteristics, employee relations and automated-decision laws.
- **Marketplace:** consumer protection, payment security, merchant-of-record, taxes, refunds, chargebacks, provider liability and marketing consent.
- **Safety:** sensitive incident data, emergency duties, retention, disclosure, accessibility and law-enforcement requests.

Before sending data to Claude or another model, confirm permitted data categories, purpose, contractual rights, retention/training settings, subprocessors, processing location, third-party confidentiality, retrieval partitioning and deletion behavior. A user's permission to view a record does not automatically mean the record may be sent to an LLM.

# 11. Release Strategy and Prioritization

## Wave 0 — Shared foundations
Identity/external organization management; access scopes; document/evidence; workflow/approvals; durable notifications; integration observability; audit; metric definitions.

## Wave 1 — Campus Projects and Campus Capital
Projects: register, stage gates, milestone/risk, change control, document coordination, deficiency and handover. Capital: partner access, approved reporting, reporting calendar, inquiry workflow and basic entity/portfolio views. These connect directly to asset creation, capital deployment and stewardship.

## Wave 2 — Campus Talent
Employee workspace, onboarding, role learning/readiness, staffing coverage and knowledge concierge. Workforce readiness supports all other Campus One workflows.

## Wave 3 — Campus Marketplace pilot
Start with a small number of service categories and selected properties. Validate provider quality, economics, support burden and legal/merchant model before scaling.

## Wave 4 — Campus Safety controlled pilot
Start with safety information, preparedness, drills, non-emergency intake and corrective actions. Add urgent notification/coordination only after 24/7 ownership, escalation, redundancy and drills are proven.

| App | Value potential | Complexity | Risk | Posture |
|---|---|---|---|---|
| Campus Capital | High | High | High | Controlled partner reporting and finance-led pilot |
| Campus Projects | Very high | High | Medium-high | Strong early candidate; start with governance/handover |
| Campus Talent | High | Medium-high | High employment privacy | HR-owned foundational employee experience |
| Campus Marketplace | Medium-high; possible new revenue | High | High commercial/payment risk | Narrow pilot; prove unit economics |
| Campus Safety | Very high mission value | High | Very high operational/privacy risk | Governance-first staged release |

## First 90-day discovery outputs

For each app: named executive sponsor and accountable product owner; validated personas and research; current-state process maps; source-of-truth/integration register; data classification and legal review; KPI baseline and targets; prioritized MVP and exclusions; permission matrix and threat model; workflow prototype; delivery estimate and support model.

# 12. Acceptance, Testing and Production Readiness

Functional tests must cover positive/negative authorization; multi-role and delegated access; workflow transitions and approvals; freshness and outages; retry/duplicate/replay/reconciliation; document versions; notification delivery failures/reconnect; AI schema/grounding/refusal/escalation; accessibility; audit and retention.

Business acceptance scenarios:
- **Capital:** investor sees only authorized reports; analyst validates and publishes approved snapshot; covenant warning is distinguished from confirmed breach; inquiry is routed and resolved.
- **Projects:** manager creates baseline; contractor submits evidence; change follows approval threshold; operations accepts complete handover.
- **Talent:** new hire completes role path; manager verifies practical readiness; employee finds current procedure; staffing gap reaches authorized manager without automated employment action.
- **Marketplace:** provider approved; resident completes permitted booking with transparent terms; delay creates tracked exception; refund/settlement reconcile.
- **Safety:** resident receives emergency direction and submits non-emergency concern; case routes correctly; restricted data remains restricted; corrective action is verified before closure.

No app launches without an operational owner/support rota, SLOs, incident/outage runbooks, access recertification, backup/recovery, retention/deletion policy, approved integrations/contracts, KPI instrumentation, training, security/privacy sign-off and fallback process. Campus Safety additionally requires live exercises and validated escalation.

# 13. Product Management and Traceability

Every requirement maps to persona/job, problem/baseline, desired outcome, workflow/UI acceptance, data source/owner, API/domain contract, authorization/disclosure, stale/failure behavior, audit/retention, telemetry/KPI, test and release dependency.

A feature is done only when the persona can complete the job; permissions are tested; source/freshness are understood; exceptions are handled; actions are auditable; KPIs are instrumented; support procedures exist; tests pass; and the business owner confirms the workflow improves the intended outcome.

Governance cadence: weekly delivery/dependency review; monthly business outcome review; quarterly access and data-use recertification for sensitive external scopes; quarterly AI quality/cost review; semiannual strategic value review.

# 14. Open Decisions Requiring Campus Apartments Validation

**Campus Capital:** Which entities/JVs/lenders are in scope? Which systems own ownership, capital activity, reporting and covenant calculations? What is currently delivered to partners? Which reports may be self-served? What disclosure constraints apply?

**Campus Projects:** Which project, scheduling, construction accounting, BIM and document-control tools are used? Is there a standard stage-gate model? Who owns budget, commitments, forecast and change approval? What is minimum handover? Which project type is best for a pilot?

**Campus Talent:** Which HRIS, ATS, LMS, scheduling and time systems are authoritative? What is already covered? Which role readiness/training requirements are mandatory? Which workforce measures may be aggregated? What employee data may be surfaced to whom?

**Campus Marketplace:** Which services are most desired? Is Campus merchant of record, referral partner or intermediary? Who owns support, refunds, chargebacks and disputes? What provider credentials are required? What is the minimum viable category/property cohort?

**Campus Safety:** What response processes exist? Who owns 24/7 response? Which university/emergency partners participate? What incident, alarm, access and notification systems exist? Which categories belong in Campus One? What privacy, disclosure and retention rules apply?

# 15. Final Strategic Recommendation

Campus One should not expand simply to accumulate more app icons. Each application should extend the platform into a new business relationship or value stream that the existing six apps do not adequately serve.

- **Campus Capital** connects operating performance to investment stewardship and partner confidence.
- **Campus Projects** connects capital authorization to physical delivery and operational readiness.
- **Campus Talent** connects workforce capability to the quality and consistency of operations.
- **Campus Marketplace** connects resident needs to trusted services, partner economics and potential incremental revenue.
- **Campus Safety** connects preparedness, reporting, response coordination and prevention.

The durable advantage is the shared Campus One operating fabric: a consistent model of people, properties, assets, projects, partners, obligations, services and outcomes; governed integrations; cross-app workflows; and evidence-backed intelligence that measures whether the business is getting better.

**North Star:** Campus One should connect the capital invested, the projects delivered, the people doing the work, the services experienced by residents and the safety of the communities—then make the performance of that entire system measurable and continuously improvable.

# Appendix A — Suggested MVP Boundaries

| App | MVP | Explicitly defer |
|---|---|---|
| Campus Capital | Partner access, approved report library, reporting calendar, inquiry workflow, basic entity/portfolio views | Capital transaction execution, fund accounting, investor tax reporting, autonomous investment recommendations |
| Campus Projects | Project register, stage gates, milestone tracking, change requests, document links, deficiency and handover checklist | Full BIM authoring, construction accounting, full CPM replacement, autonomous contract approval |
| Campus Talent | Employee workspace, onboarding checklist, role learning paths, knowledge search, manager readiness view | Payroll, benefits, candidate ranking, automated performance scoring, employee surveillance |
| Campus Marketplace | Curated catalog, provider onboarding, basic booking/referral, order status, support and partner reporting | Open marketplace, peer resale, complex subscriptions, broad financial wallet |
| Campus Safety | Safety information, non-emergency intake, controlled case routing, preparedness and corrective actions | Emergency dispatch replacement, facial recognition, person-risk scoring, generalized surveillance |

# Appendix B — Initial Business Outcome Scorecards

- **Campus Capital:** reporting cycle time; on-time publication; partner self-service; reconciliation exceptions; covenant/obligation visibility.
- **Campus Projects:** schedule reliability; forecast cost variance; change approval cycle; critical deficiencies at handover; time to operational readiness.
- **Campus Talent:** time-to-productivity; training currency; coverage gaps; internal mobility; aggregate avoidable turnover.
- **Campus Marketplace:** adoption/repeat use; fulfilment success; support cost per transaction; net contribution after costs; resident satisfaction.
- **Campus Safety:** acknowledgement/triage time; preparedness/drill completion; corrective-action closure; repeat hazards; reporting confidence without increased privacy exposure.

**Measurement rule:** establish baseline definitions, data coverage and comparison cohorts before claiming impact. Use controlled pilots or matched comparisons where feasible, and distinguish correlation from demonstrated causal improvement.
