# Campus Apartments Enterprise PWA
## Functional Requirements & Proof-of-Concept Implementation Specification

**Document version:** 1.0  
**Status:** Assumption-driven POC baseline  
**Prepared:** December 2026  
**Companion document:** *Campus Apartments — Enterprise PWA Research & Proposal*  
**Intended audience:** Product owner, business analyst, software architect, data engineer, API developer, frontend developer, UX designer and prospective business stakeholders.

> **Important positioning and data notice**  
> This is an independent, assumption-driven product concept. It is not commissioned, approved, endorsed or validated by Campus Apartments. No Campus Apartments internal data, spreadsheets, process documents, credentials, logos or confidential information are assumed to be available or used. All demonstration organizations, properties, institutions, people, leases, transactions, budgets and results must be fictional and synthetically generated. The purpose is to demonstrate generally applicable student-housing business capabilities and invite validation—not to claim knowledge of Campus Apartments' internal systems or actual performance.

---

# 1. Executive summary

## 1.1 Product vision

Create a responsive, role-aware business intelligence and operating platform for a multi-property student-housing operator. The application will use a shared SQL data warehouse and a common set of governed business definitions to present relevant financial and operational information to employees according to their responsibilities, permissions and decisions.

The product should help employees move through a consistent decision cycle:

1. **See** a concise view of performance relevant to their role.
2. **Identify** a variance, emerging risk, opportunity or unusual result.
3. **Investigate** the drivers by drilling from portfolio to region, property, period, category and supporting records.
4. **Understand** the business implications using consistent definitions and comparisons.
5. **Act** by recording an owner, due date, note or follow-up task, or by exporting/sharing an approved report.
6. **Review** whether the action improved the outcome.

The application should not be a browser-based copy of a collection of Excel spreadsheets. It should consolidate the data and definitions behind existing reporting practices, improve the analytical experience, reduce repeated manual preparation and distribution, and create an extensible foundation for forecasting, exception management and AI-assisted analysis.

## 1.2 Product principles

| Principle | Product implication |
|---|---|
| One data foundation, many experiences | Personas share the same governed measures, but see different dashboards, workflows and permitted data. |
| Decisions before charts | Each screen should help answer a business question or support an action. |
| Drill-down without losing context | Users can move from a KPI to the data that explains it and return to the same filtered state. |
| Industry assumptions are explicit | Unvalidated assumptions are documented and configurable rather than hard-coded as company facts. |
| Explainable calculations | KPI formulas, date bases, denominators, filters and data freshness are inspectable. |
| Deterministic financial math | SQL and application code calculate financial values; AI may explain them but must not invent or recalculate them. |
| Desktop depth, mobile usefulness | Analytical work is optimized for larger screens; mobile prioritizes quick status, alerts and focused investigation. |
| Gradual adoption | The POC can coexist with Excel and export familiar outputs; it does not assume immediate spreadsheet replacement. |
| Secure by design | Role, region and property access are enforced by the API and data layer, not merely hidden in the UI. |
| Reusable product core | The application is designed for the student-housing sector generally, with customer-specific configuration separated from core logic. |

## 1.3 POC success definition

The POC is successful when a viewer can use fictional data to:

- Sign in as at least five distinct personas and see meaningfully different experiences.
- Understand current portfolio leasing and occupancy performance.
- Identify a property-level leasing or financial exception.
- Drill from an executive or regional KPI to the property and relevant source records.
- Compare performance with budget, target, prior period and prior-year pace where appropriate.
- Inspect a forward-looking leasing/occupancy projection and understand its assumptions.
- See how revenue, operating expenses and NOI relate to operating performance.
- Create or review a tracked action associated with an exception.
- Export or share a filtered report.
- Ask a bounded natural-language question about permitted, pre-aggregated data and receive a cited explanation.
- Complete the main experience on desktop, tablet and phone.

The POC is not required to connect to a real property-management system, accounting package, student information system or Campus Apartments environment.

## 1.4 Recommended initial delivery strategy

Build a complete, polished vertical slice before broadening the application:

1. Synthetic portfolio and SQL warehouse.
2. Leasing analyst dashboard and leasing analytics.
3. Property and regional drill-down.
4. Executive and property-manager dashboards using the same measures.
5. Financial performance and NOI analysis.
6. Exceptions and action tracking.
7. Forecasting and scenario analysis.
8. AI-assisted explanation and Q&A.
9. Reporting, mobile refinements and product polish.

The leasing analyst experience is the recommended entry point because it is close to the known problem statement—Excel-driven leasing analysis—and naturally exposes the shared data, KPI and drill-down requirements needed by other roles.

---

# 2. Product scope and boundaries

## 2.1 In scope for the POC

- Fictional student-housing operator, regions, markets, campuses and properties.
- Property, unit, bed and academic-term reference data.
- Synthetic leasing pipeline, executed lease, renewal, cancellation and occupancy data.
- Synthetic revenue, expense, budget and financial actuals.
- Shared KPI definitions and SQL analytical views.
- Persona-specific dashboards and navigation.
- Interactive charts, tables, filtering, sorting, drill-down and saved views.
- Leasing, occupancy, renewal and financial analysis.
- Basic deterministic forecasts and scenario comparisons.
- Configurable business exceptions and action tracking.
- Reports, CSV export and printable report views.
- Role-based and property/region-scoped access control.
- Responsive installable PWA with carefully limited offline capability.
- Bounded AI assistant using curated API tools and aggregated results.
- Developer-friendly synthetic data generation and repeatable local setup.

## 2.2 Out of scope for the first POC

- Real tenant/student applications or resident self-service.
- Payment processing, deposits, rent collection or accounts payable execution.
- Creating, negotiating, signing or modifying legal lease agreements.
- Real identity verification or student information system integration.
- Direct write-back to a property-management or accounting system.
- Live integration with Campus Apartments systems or any vendor portal.
- Production-grade enterprise data governance across multiple legal entities.
- Predictive pricing or autonomous rent optimization.
- AI-generated financial calculations or autonomous operational decisions.
- Real personal data, protected demographic data or resident-level profiling.
- Native iOS/Android applications; the POC is a web PWA.
- A large independently deployed microservice fleet.

These boundaries can be revisited after business validation and security review.

## 2.3 Assumption classification

Every material business rule or workflow in the POC should carry one of the following classifications in the specification, configuration or product backlog:

| Code | Classification | Meaning | Treatment |
|---|---|---|---|
| IA | Industry assumption | Commonly encountered in student housing or multi-property operations, but not verified for the target company. | Use as a starting point; make configurable where practical. |
| PD | Product decision | A design choice made for the POC. | Implement consistently; revisit only with a deliberate decision. |
| VV | Validation required | Depends on company-specific definitions, accounting practices, org structure or process. | Highlight in discovery and avoid presenting as fact. |
| POC | POC simplification | A deliberate simplification used to keep the demonstration buildable. | Document clearly; do not carry into production without review. |

### Assumption register

| ID | Type | Assumption | POC approach | Validation question |
|---|---|---|---|---|
| A-001 | IA | Properties may be grouped into regions and markets. | Provide configurable region and market hierarchies. | What organization hierarchy is actually used? |
| A-002 | IA | Academic leasing cycles differ from calendar/fiscal years. | Model academic years, terms and milestones independently of fiscal periods. | Which academic calendars and leasing milestones matter? |
| A-003 | IA | Student housing performance is frequently evaluated per bed as well as per unit. | Model property → unit → bed and support both metrics. | Are all assets leased by bed, by unit, or through mixed models? |
| A-004 | IA | Leasing pipeline stages have measurable conversion and fallout. | Provide configurable stages and stage timestamps. | What are the authoritative stages and definitions? |
| A-005 | IA | Renewal behavior is a material driver of occupancy and revenue. | Model expiring, offered, accepted, declined and uncontacted leases. | What counts as eligible and retained? |
| A-006 | IA | Concessions affect effective rent. | Store gross rent and concessions separately. | How are concessions recognized and amortized? |
| A-007 | IA | Property financial results can be compared with budgets and forecasts. | Provide monthly property/category budgets and actuals. | What is the chart of accounts and fiscal calendar? |
| A-008 | IA | Operating performance and financial performance need to be examined together. | Link leasing, occupancy and finance through property and time dimensions. | Which measures are reviewed together today? |
| A-009 | IA | Some properties may have different ownership or management arrangements. | Include ownership/management relationship dimensions and access flags. | Which legal entities, JV structures and reporting boundaries apply? |
| A-010 | POC | The demo portfolio has 15 fictional properties and about 8,500 rentable beds. | Generate repeatable seed data for that footprint. | No target-company validation required for demo scale. |
| A-011 | POC | The dataset spans three academic years plus a current forecast period. | Generate at least 36 months of data and a future projection horizon. | What historical depth is available in a real implementation? |
| A-012 | POC | Currency is USD for the synthetic portfolio. | Use USD consistently; store currency code. | Would multi-currency reporting be required? |
| A-013 | POC | The initial forecast is a transparent baseline model. | Use cohort pace, seasonality and explicit assumptions before advanced ML. | What forecast methodology is trusted by the business? |
| A-014 | PD | API responses expose common semantic metrics, not arbitrary SQL. | Use curated endpoints and query parameters. | Which analytical self-service features are required? |
| A-015 | PD | The initial application is a modular monolith. | One ASP.NET Core API with separable domain modules. | Is there an operational need to split services later? |
| A-016 | VV | Role names and data-access boundaries are illustrative. | Seed demo roles; enforce scope in API authorization. | Who can see which properties, regions, investors or JV entities? |
| A-017 | VV | NOI is modeled as operating revenue minus operating expenses. | Use a documented simplified POC definition. | Which income/expense exclusions and adjustments are used? |
| A-018 | VV | Leasing and occupancy measures may use different date bases. | Expose as-of date and effective/occupancy date explicitly. | Which snapshot date and denominator are used in current reporting? |

## 2.4 Product positioning

Use a neutral fictional product identity during development. The demo should not use Campus Apartments branding, logos, real employee names, real property names or copy that suggests endorsement. A possible working name is **CampusOps Intelligence** or **Student Housing Performance Hub**. The final name can be selected later.

The product should be configurable so a future customer-specific implementation can replace synthetic reference data, KPI parameters, role mappings, logo, terminology and integration adapters without redesigning the core analytical model.

---

# 3. Business domain and terminology

## 3.1 Domain overview

The POC models a multi-property student-housing operator. Its performance is driven by the interaction of:

- **Portfolio structure:** ownership, management, region, market, campus and property.
- **Inventory:** buildings, units, floor plans and rentable beds.
- **Academic calendar:** academic years, terms, contract periods, preleasing milestones and move-in/move-out dates.
- **Leasing:** leads, tours, applications, approvals, executed leases, renewals, cancellations and waitlists.
- **Occupancy:** physical occupancy, leased occupancy, available inventory and future expected occupancy.
- **Revenue:** contractual rent, ancillary income, concessions and other operating revenue.
- **Expenses:** payroll, utilities, repairs, marketing, insurance, taxes, management fees and other operating costs.
- **Financial control:** budgets, actuals, forecasts, variance explanations and NOI.
- **Management response:** issues, alerts, actions, owners, due dates and resolution outcomes.

## 3.2 Core terminology

| Term | POC definition | Notes |
|---|---|---|
| Rentable bed | A bed approved and available to be leased. | Exclude offline/unavailable inventory according to an effective-dated status. |
| Unit | Physical apartment, suite or rentable housing unit containing one or more beds. | Some properties may lease units rather than individual beds. |
| Bed inventory | Count of rentable beds for the selected scope and effective date. | Must not assume every bed is always available. |
| Executed lease | Agreement counted as signed/contracted under the POC rules. | Real businesses may distinguish countersigned, approved or completed statuses. |
| Leased bed | A rentable bed covered by an active qualifying lease for the selected occupancy date. | Not necessarily physically occupied. |
| Physical occupancy | Beds recorded as occupied by a resident as of the snapshot date divided by rentable beds. | Requires move-in/ move-out or occupancy snapshot data. |
| Leased occupancy | Beds with a qualifying executed lease for the relevant occupancy date divided by rentable beds. | Often useful before move-in. |
| Preleasing | Leased beds for a future academic term, measured as of a selected comparison date. | Compare the same number of days before term start. |
| Leasing pace | Cumulative qualifying leases at an as-of date compared with target or prior-year pace. | Must define cohort and denominator. |
| Renewal eligible | Existing lease expected to expire and eligible for renewal under the selected rules. | Excludes ineligible or non-renewable contracts where applicable. |
| Renewal conversion | Eligible expiring leases that renew divided by the selected eligible cohort. | Use a stable cohort; do not mix open and closed cohorts without labeling. |
| Gross potential rent | Contracted or scheduled rent before concessions and vacancy effects, according to configured definition. | Clearly distinguish from actual recognized revenue. |
| Concession | Rent discount or incentive granted in association with a lease. | May be one-time, recurring or amortized. |
| Effective monthly rent | Contractual rent net of the defined concession amount, divided by lease months. | POC formula; confirm accounting treatment before real use. |
| Economic occupancy | Recognized rental income divided by a defined gross potential rent measure. | The exact definition varies and must be validated. |
| NOI | Operating revenue less operating expenses under the configured management definition. | Exclusions/adjustments are VV. Not equivalent to cash flow or net income. |
| Academic year | A named school-year cycle, such as 2026–2027. | Separate from fiscal year. |
| Pace date | Number of days before a target term or milestone. | Enables apples-to-apples prior-year comparison. |
| Snapshot | A point-in-time representation of a changing business state. | Necessary for historical pace and trend analysis. |

## 3.3 Critical metric distinctions

The UI must not use “occupancy” as an ambiguous catch-all. At minimum it should distinguish:

- Physical occupancy.
- Leased occupancy for a future or current effective date.
- Availability / unleased inventory.
- Economic occupancy, if included, with its denominator displayed.
- Preleasing pace relative to an academic-term start date.

The user should be able to inspect the metric definition from a tooltip or metric details panel. Comparisons must use the same property scope, inventory basis, academic term, date basis and inclusion rules unless an explicit adjustment is displayed.

---

# 4. Synthetic demonstration business

## 4.1 Fictional organization

Use a fictional operator such as **Northstar Student Living (NSL)**. This is a data-generation device only, not a real company and not a reference to Campus Apartments.

| Attribute | Demonstration value |
|---|---:|
| Properties | 15 |
| Regions | 5 |
| Markets | 10–12 |
| University/campus anchors | 12–15 fictional institutions |
| Rentable beds | Approximately 8,500 |
| Units | Approximately 3,700–4,500 |
| Academic history | 3 completed academic cycles plus current cycle |
| Financial history | 36–48 months |
| Forecast horizon | 12–18 months |
| Currency | USD |
| Primary lease model | Per-bed student leases, with a small number of unit-based examples |

Suggested regions: Northeast, Mid-Atlantic, Southeast, Midwest and West. All campuses and properties should have invented names. Avoid using real institution names in ways that could imply real operating relationships.

## 4.2 Property mix

Create variation so that property and market comparisons are meaningful:

- Large purpose-built student housing communities near major universities.
- Mid-sized properties with mixed unit sizes.
- Smaller walk-to-campus properties.
- One or two properties with some offline inventory or renovation downtime.
- Different unit mixes: studio, 2x2, 3x3, 4x4 and shared-suite configurations.
- Different amenities and construction vintages as descriptive attributes, not necessarily as financial predictors in the first model.
- Different leasing curves and seasonal patterns.

## 4.3 Required synthetic scenarios

Seed the dataset with identifiable, repeatable scenarios. Each scenario should be documented in a scenario catalog and be switchable or inspectable in the demo.

| Scenario ID | Scenario | Expected analytical discovery |
|---|---|---|
| S-001 | Property materially behind leasing target | Pace and forecast exception; regional manager sees risk. |
| S-002 | High application abandonment | Funnel-stage conversion and time-to-stage issue. |
| S-003 | Increasing cancellations | Cancellation trend and net-leasing deterioration. |
| S-004 | Strong leasing but weak effective rent | Concessions or rent mix reducing yield. |
| S-005 | High leased occupancy but weaker physical move-in | Lease-to-move-in gap or turnover issue. |
| S-006 | Renewal performance below target | Renewal cohort risk and future vacancy exposure. |
| S-007 | Operating expenses above budget | Category variance and NOI impact. |
| S-008 | Utility expense spike | Month-over-month anomaly and category drill-down. |
| S-009 | Revenue growth but NOI decline | Expense growth outpacing revenue. |
| S-010 | Property outperforming its market | Positive exception and repeatable practice. |
| S-011 | Offline beds reduce available inventory | Inventory adjustment and denominator explanation. |
| S-012 | Delayed data feed | Freshness warning; no false confidence in stale values. |
| S-013 | Different property leasing curve | Comparable pace date rather than calendar date. |
| S-014 | Budget revision | Versioned budget and variance recalculation. |

## 4.4 Data generation requirements

- A seed value must generate the same dataset in each environment.
- Provide a configurable `--seed`, `--history-months`, `--property-count` and `--scenario-set` option.
- Separate reference data generation from fact data generation.
- Generate data with referential integrity and plausible business constraints.
- Ensure totals reconcile: beds to units/properties, property revenue to financial detail, and aggregate values to portfolio totals.
- Include negative and positive variances, missing optional attributes, inactive inventory and delayed-feed examples.
- Include enough transaction detail to demonstrate drill-down without generating excessive data volume.
- Do not generate real-looking personal identifiers, personal email addresses or real student records. Use synthetic internal keys and, where needed for UI examples, clearly fictional display labels.

Suggested initial volumes:

| Entity | Approximate volume |
|---|---:|
| Properties | 15 |
| Units | 4,000 |
| Beds | 8,500 |
| Lease records | 25,000–40,000 across the historical period |
| Leasing funnel events | 100,000–250,000 |
| Renewal offers | 12,000–20,000 |
| Occupancy snapshots | Daily or weekly at bed level for selected periods; monthly/weekly aggregate snapshots for full history |
| Financial transaction lines | 150,000–300,000 |
| Monthly budget rows | 15 properties × 12 months × 15–30 categories × multiple versions |
| Exception records | Generated from seeded rules and scenarios |

For a fast local POC, weekly bed occupancy snapshots plus daily property-level leasing snapshots are an acceptable simplification. The model should preserve the ability to increase snapshot granularity later.

---

# 5. Personas and role-specific requirements

Personas are hypotheses about likely employee needs, not claims about the target company's actual titles or reporting structure. A real deployment should map these capabilities onto the customer's actual organization chart and access policies.

## 5.1 Persona P-01 — Executive leadership

**Primary decisions:** Where is the portfolio performing well or poorly? Which risks require intervention? Are financial and leasing targets likely to be achieved? Where should leadership focus attention?

**Dashboard priorities:**
- Portfolio rentable beds and current/future occupancy.
- Leasing pace versus target and prior year.
- Portfolio revenue, operating expenses and NOI.
- Forecast versus budget.
- Top positive and negative property/region exceptions.
- Data freshness and material assumptions.

**Capabilities:** Portfolio drill-down, trend selection, regional comparison, forecast review, exception review, AI-generated management summary, exportable executive pack.

**Mobile priority:** High. A concise scorecard, alerts and exception summaries; deeper analysis remains available but should not dominate the phone home screen.

**Likely access:** All permitted portfolio summaries; detailed property and financial data subject to ownership/entity and role policies.

## 5.2 Persona P-02 — Finance analyst / controller

**Primary decisions:** Are actuals tracking to budget? What drives variances? Are revenue and expenses correctly classified? What is the forecast impact?

**Dashboard priorities:**
- Revenue, expenses and NOI by month/property/category.
- Budget versus actual and forecast versus budget.
- Variance amount and percentage.
- Expense trends and outliers.
- Reconciliation and data-quality indicators.
- Budget versions and financial period status.

**Capabilities:** Category drill-down, period comparison, budget version comparison, export to CSV, variance commentary, reconciliation checks and saved finance views.

**Mobile priority:** Medium. Approval/exception review and summary visibility; detailed reconciliation is desktop-first.

**Likely access:** Broad financial access within assigned entities/regions; no assumption that every finance user sees every ownership entity.

## 5.3 Persona P-03 — Asset manager

**Primary decisions:** Is each asset achieving its operating and investment plan? Are leasing, rent, expenses and NOI moving in the right direction? Which asset requires attention?

**Dashboard priorities:**
- Property-level leasing and occupancy.
- Rent growth and effective rent.
- Revenue and expense performance.
- NOI and margin trends.
- Budget and forecast deviations.
- Comparisons across property cohorts/markets.

**Capabilities:** Property scorecards, portfolio/property comparisons, trend analysis, financial drill-down, scenario analysis and action tracking.

**Mobile priority:** Medium-high for property visits and quick performance reviews.

**Likely access:** Assigned assets or ownership groups; more granular financial visibility than a property manager where appropriate.

## 5.4 Persona P-04 — Regional manager / regional operations leader

**Primary decisions:** Which properties in the region need intervention? Which managers need support? Are regional leasing and operating targets on track?

**Dashboard priorities:**
- Regional leasing pace and occupancy.
- Property ranking and exception list.
- Renewal progress and cancellation trends.
- Operating expense and NOI indicators.
- Regional forecast and target attainment.

**Capabilities:** Compare properties, filter by market/term, assign or review actions, comment on exceptions, export regional reports and monitor action aging.

**Mobile priority:** High. Quick regional scorecard, property exceptions, owner and due-date information.

**Likely access:** Full details for assigned region(s), aggregated context for other regions only if granted.

## 5.5 Persona P-05 — Property manager

**Primary decisions:** What should the property team focus on today? How many beds remain? Which leasing, renewal, turn or expense issues are urgent?

**Dashboard priorities:**
- Property leasing pace and available beds.
- Move-in/move-out and occupancy outlook.
- Pending applications and stage aging.
- Renewal status.
- Property revenue/expense indicators appropriate to role.
- Open operational/analytical exceptions.

**Capabilities:** Property-level filters, leasing/renewal details, daily/weekly trend analysis, action updates, notes and task follow-up. POC action updates are internal to the demo and do not modify leases or accounting systems.

**Mobile priority:** Very high. Phone-first operational summaries, alert review, owner updates and focused drill-down.

**Likely access:** Assigned property only; sensitive financial categories may be summarized or hidden based on role.

## 5.6 Persona P-06 — Leasing operations manager

**Primary decisions:** Is the leasing funnel healthy? Are teams progressing prospects efficiently? Where are conversion rates or response times deteriorating?

**Dashboard priorities:**
- Leads, tours, applications, approvals and executed leases.
- Conversion by stage and channel.
- Stage aging and cycle time.
- Cancellation and fallout rates.
- Leasing pace by property and term.

**Capabilities:** Funnel analysis, lead-source/channel comparisons, stage conversion, aging buckets, cohort drill-down and export.

**Mobile priority:** High for summary and exception monitoring; detailed funnel exploration desktop/tablet.

**Likely access:** Assigned property/region leasing metrics. Resident-level PII is not included in the POC.

## 5.7 Persona P-07 — Leasing / business data analyst

**Primary decisions:** What changed? Why did it change? Is a pattern broad or property-specific? What analysis should be distributed to management?

**Dashboard priorities:**
- Flexible analytical workspace.
- Cross-property and historical comparisons.
- Leasing funnel, renewal and occupancy metrics.
- Financial overlays where permitted.
- Saved analysis, report templates and data freshness.

**Capabilities:** Rich filtering, grouping, pivot-like table views, comparisons, saved views, annotated charts, CSV export, report creation and AI-assisted explanation.

**Mobile priority:** Low-medium. Mobile review and saved views; desktop is the principal work surface.

**Likely access:** Broad read access within analytical assignment, with the same underlying security policy as other personas.

## 5.8 Persona P-08 — Marketing / demand generation analyst

**Primary decisions:** Which marketing channels and campaigns are generating qualified demand and signed leases? Where should spend or campaigns be adjusted?

**Dashboard priorities:**
- Leads and applications by source/channel.
- Tour and application conversion.
- Signed leases by attributed source.
- Cost per lead/application/lease, if spend is provided.
- Property and market differences.

**Capabilities:** Channel comparison, attribution-window selection, campaign trend and cost efficiency reporting.

**Mobile priority:** Medium.

**Likely access:** Marketing and leasing aggregate data; no personal resident details.

## 5.9 Persona P-09 — University partnership / business development manager

**Primary decisions:** How is a university-related partnership or campus market performing? Are contractual and operating commitments being met?

**Dashboard priorities:**
- Selected campus/property performance.
- Inventory and occupancy.
- Partnership milestones and service-level indicators where modeled.
- Aggregate financial/operating summaries permitted by agreement.

**Capabilities:** Campus/property scorecards, period comparisons, approved report exports and milestone tracking.

**Mobile priority:** Medium-high.

**Likely access:** Only assigned partnership data and approved aggregates. The POC should not imply access to confidential university data.

## 5.10 Persona P-10 — System / data administrator

**Primary decisions:** Is the application operating correctly? Are data feeds fresh? Are user roles, mappings and metric definitions configured correctly?

**Dashboard priorities:**
- Dataset and pipeline freshness.
- Job status and row counts.
- Data-quality failures.
- User/role and scope assignments.
- Configuration versions and audit events.

**Capabilities:** Manage demo users, role/scope assignments, thresholds, reference data, data-generation runs and AI configuration. No production system integration is included.

**Mobile priority:** Low.

---

# 6. Authorization and data access model

## 6.1 Authorization principles

1. Authentication identifies the user; authorization determines what that user can do and see.
2. The backend is authoritative. Hiding a chart or menu item in React is not access control.
3. Access can be scoped by role, region, market, property, legal entity and data category.
4. Aggregated cross-region views may be allowed even when detail is not.
5. AI tools must execute under the invoking user's permissions.
6. Exports and saved views must apply the same scope as on-screen results.
7. Administrative privileges must be separate from business privileges.

## 6.2 Example permission matrix

Legend: **F** = full detail within permitted scope; **A** = aggregated/read-only; **L** = limited; **—** = no access by default. Actual policies require validation.

| Capability / data | Executive | Finance | Asset mgr | Regional mgr | Property mgr | Leasing ops | Analyst | Marketing | Partnership | Admin |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Portfolio KPI summary | A | A | A | A | — | A | A | A | L | A |
| Property leasing detail | A | L | F | F | F | F | F | L | L | A |
| Funnel stage analysis | A | L | A | F | F | F | F | F | — | A |
| Renewal analysis | A | L | A | F | F | F | F | L | — | A |
| Property financial detail | A | F | F | L | L | — | L | — | L | A |
| Portfolio financial detail | A | F | A | L | — | — | L | — | — | A |
| Budget administration | — | F | L | — | — | — | L | — | — | A |
| Forecast scenarios | A | F | F | F | L | L | F | L | L | A |
| Exception/action management | A | F | F | F | F | F | F | L | L | A |
| User/role administration | — | — | — | — | — | — | — | — | — | F |
| Data pipeline health | — | L | — | — | — | — | L | — | — | F |
| AI assistant | A | F | F | F | F | F | F | F | L | A |

This is an illustrative baseline, not a final security policy. A user may hold multiple roles, but effective permissions should be the intersection/union of explicitly defined grants according to a documented policy—not an undocumented side effect of UI role selection.

## 6.3 Demo user profiles

Seed named fictional demo accounts such as `exec.demo`, `finance.demo`, `asset.demo`, `regional.demo`, `property.demo`, `leasing.demo`, `analyst.demo`, `marketing.demo` and `admin.demo`. Use local development authentication or a configured identity provider. Do not use real employee identities. In a deployed demo, disable self-registration and use strong authentication.

---

# 7. Information architecture and navigation

## 7.1 Primary navigation

Recommended primary navigation:

1. **Home** — persona dashboard.
2. **Portfolio** — regions, markets, properties, units and beds.
3. **Leasing** — funnel, pace, contracts and cancellations.
4. **Occupancy** — current and future inventory/occupancy.
5. **Renewals** — eligible cohorts, offers and outcomes.
6. **Financials** — revenue, expenses, budgets and NOI.
7. **Forecasts** — projections and scenarios.
8. **Exceptions** — alerts, investigation and action tracking.
9. **Reports** — saved views, report packs and exports.
10. **AI Assistant** — natural-language analysis.
11. **Administration** — configuration, users, scopes and data status.

Navigation should be permission-aware. A user should not see modules they cannot access. However, direct URL access must still be authorized server-side.

## 7.2 Global context bar

The application should provide a consistent context bar where applicable:

- Academic year.
- Academic term.
- As-of date / snapshot date.
- Fiscal period/date range.
- Region, market and property scope.
- Comparison basis (target, budget, prior year, prior period).
- Data freshness indicator.
- Active filter count and clear-filters action.

Not every filter applies to every screen. The UI should show only relevant filters and explain whether a date filter means transaction date, snapshot date, lease effective date, fiscal period or academic-term pace date.

## 7.3 Context preservation

When a user drills from portfolio → region → property → chart/table detail, preserve the selected academic term, date basis, comparison basis and other applicable filters. Provide breadcrumbs and a clear return path. A shared link to a saved view should restore the permitted filters, not grant additional data access.

## 7.4 Home dashboards by persona

The home screen should be configured from a persona dashboard definition, not a separate hard-coded application for each role. Widgets are reusable and permission-aware. The same leasing KPI component can appear in different arrangements and levels of detail for an executive, regional manager or analyst.

---

# 8. Functional requirements

## 8.1 Requirement conventions

Requirement IDs are stable references for design, implementation and testing. Priority meanings:

- **P0 — POC essential:** required for a credible end-to-end demonstration.
- **P1 — Important:** substantial value; add after the first vertical slice.
- **P2 — Later:** useful enhancement or production hardening.

Each requirement should be traceable to one or more acceptance tests.

## 8.2 Platform foundation and persona experience

| ID | Priority | Requirement | Acceptance intent |
|---|---|---|---|
| PLT-001 | P0 | The application shall provide a responsive PWA experience for phone, tablet and desktop. | Core workflows render and remain usable at defined breakpoints. |
| PLT-002 | P0 | The application shall authenticate a user before showing business data. | Unauthenticated requests are rejected by the API. |
| PLT-003 | P0 | The application shall resolve the user's roles and data scopes after authentication. | A demo user sees only permitted modules and records. |
| PLT-004 | P0 | The application shall present a persona-configured home dashboard. | Switching demo users changes the dashboard and capabilities. |
| PLT-005 | P0 | Navigation shall be permission-aware. | Unauthorized modules are not presented, and direct requests remain protected. |
| PLT-006 | P0 | The application shall show the current filter context and data freshness. | Users can identify the date basis, scope and last refresh. |
| PLT-007 | P0 | Common filters shall be reusable across modules. | Selecting an academic year/term or property updates dependent widgets consistently. |
| PLT-008 | P1 | Users shall be able to save named views with filter and display preferences. | Saved views restore the same authorized context. |
| PLT-009 | P1 | Users shall be able to pin selected widgets or saved views to their home dashboard. | Personalization is persisted per user. |
| PLT-010 | P1 | The platform shall provide a metric-definition/help panel. | KPI formula, denominator, date basis and caveats can be inspected. |
| PLT-011 | P2 | The application shall support configurable terminology and branding. | Demo operator can replace labels/logo/theme without code changes. |

## 8.3 Portfolio and property management

| ID | Priority | Requirement | Acceptance intent |
|---|---|---|---|
| POR-001 | P0 | Display portfolio hierarchy by region, market, campus and property. | User can navigate from portfolio to an authorized property. |
| POR-002 | P0 | Display property profile including location, region, market, campus, ownership/management type and status. | Property profile uses synthetic reference data. |
| POR-003 | P0 | Display property inventory: units, beds, rentable beds, offline beds and unit mix. | Totals reconcile to underlying inventory. |
| POR-004 | P0 | Display a property scorecard with leasing, occupancy and financial headline KPIs according to role. | Same KPI definitions are used across modules. |
| POR-005 | P0 | Compare properties using selected KPIs and a consistent date/term basis. | Comparisons are filter-aware and weighted measures are correctly aggregated. |
| POR-006 | P1 | Support property cohort filters (size, age, market type, unit mix, ownership type). | A user can compare like properties where attributes exist. |
| POR-007 | P1 | Show inventory changes over time, including offline/renovation status. | Effective dates are respected. |
| POR-008 | P2 | Support property notes and configurable attributes. | Administrative changes are audited. |

## 8.4 Leasing intelligence

| ID | Priority | Requirement | Acceptance intent |
|---|---|---|---|
| LEA-001 | P0 | Display leasing performance by property, region, market and portfolio. | User can change aggregation level within authorized scope. |
| LEA-002 | P0 | Show executed leases and leased beds for a selected academic term as of a selected snapshot date. | As-of date and lease effective dates are explicit. |
| LEA-003 | P0 | Show leasing pace against target and prior-year pace. | Comparisons align by days before term start or an explicitly selected basis. |
| LEA-004 | P0 | Show remaining rentable beds and expected leasing gap to target. | Inventory and target assumptions are visible. |
| LEA-005 | P0 | Display the leasing funnel by configurable stage. | Stage counts and conversion formulas are defined. |
| LEA-006 | P0 | Show gross and net leasing activity, including cancellations. | Net leases reconcile to signed less cancelled/reversed leases under the configured rules. |
| LEA-007 | P0 | Allow drill-down from an aggregate to synthetic lease/funnel records. | Detail remains permission-filtered and traceable. |
| LEA-008 | P1 | Compare leasing performance by lead source/channel. | Attribution basis and time window are visible. |
| LEA-009 | P1 | Display stage aging and time-to-convert. | Cohort and elapsed-time calculations are consistent. |
| LEA-010 | P1 | Display lease mix by floor plan, unit type and bed configuration. | Percentages use the same selected population denominator. |
| LEA-011 | P1 | Display average contracted rent and effective rent. | Gross and net/concession-adjusted amounts are clearly labeled. |
| LEA-012 | P1 | Identify pace deceleration or acceleration. | Trend rule includes a configurable minimum volume and comparison period. |
| LEA-013 | P2 | Support user-defined leasing cohorts and comparison groups. | Saved cohort definitions can be reused. |
| LEA-014 | P2 | Support configurable lead attribution models. | First-touch, last-touch or selected attribution is explicitly named. |

## 8.5 Occupancy and inventory management

| ID | Priority | Requirement | Acceptance intent |
|---|---|---|---|
| OCC-001 | P0 | Display rentable inventory, unavailable inventory and available inventory. | Inventory status is effective-dated and totals reconcile. |
| OCC-002 | P0 | Display leased occupancy and physical occupancy separately. | UI never labels one ambiguously as simply occupancy where both are available. |
| OCC-003 | P0 | Show current and future occupancy by selected date/academic term. | Future leased status is based on lease effective dates. |
| OCC-004 | P0 | Display expected occupied beds, available beds and potential vacancy exposure. | Values are based on documented rules. |
| OCC-005 | P1 | Show move-in/move-out trends and projected turnover. | Synthetic event records support the view. |
| OCC-006 | P1 | Explain differences between rentable bed count and active leasing denominator. | Offline and non-leasable inventory are identified. |
| OCC-007 | P1 | Support occupancy scenario inputs such as expected lease cancellations or additional leases. | Scenario output is labeled hypothetical. |
| OCC-008 | P2 | Model unit-based occupancy and mixed per-bed/per-unit leasing more deeply. | Rollups avoid double-counting unit and bed metrics. |

## 8.6 Renewal management

| ID | Priority | Requirement | Acceptance intent |
|---|---|---|---|
| REN-001 | P0 | Display expiring leases and renewal-eligible beds by term/property. | Cohort population and eligibility rules are visible. |
| REN-002 | P0 | Display renewal offers, accepted, declined, pending and not-contacted statuses. | Status totals reconcile to eligible cohort. |
| REN-003 | P0 | Calculate renewal conversion for a defined cohort. | Numerator and denominator are shown. |
| REN-004 | P1 | Show renewal progress over time and compare with prior cycles. | Comparison is aligned by days before expiration/term start. |
| REN-005 | P1 | Show rent change for renewed leases versus prior contract rent. | Rent-change basis is explicit. |
| REN-006 | P1 | Estimate potential vacancy exposure from unrenewed eligible leases. | Output is forecast/estimate, not confirmed vacancy. |
| REN-007 | P2 | Support renewal outreach task status and notes. | POC does not send external communications. |

## 8.7 Financial performance and NOI

| ID | Priority | Requirement | Acceptance intent |
|---|---|---|---|
| FIN-001 | P0 | Display monthly revenue, operating expenses and NOI by property, region and portfolio. | Aggregation reconciles to financial facts. |
| FIN-002 | P0 | Display budget versus actual by month and category. | Amount and percentage variance are shown with favorable/unfavorable context. |
| FIN-003 | P0 | Display forecast versus budget and actual. | Actual/forecast boundary is explicit. |
| FIN-004 | P0 | Provide drill-down from financial category to synthetic transaction lines. | Detail is scoped and transaction totals reconcile. |
| FIN-005 | P0 | Show revenue and operating expenses per rentable bed where appropriate. | Denominator and period basis are displayed. |
| FIN-006 | P0 | Display NOI and NOI margin using the configured POC definition. | Metric details show included/excluded categories. |
| FIN-007 | P1 | Show expense category trends and variance contributors. | Top drivers sum to the selected variance within rounding. |
| FIN-008 | P1 | Compare current period with previous period and prior year. | Period alignment and partial-period handling are clear. |
| FIN-009 | P1 | Support budget versions and identify the selected approved/revised version. | User can compare versions. |
| FIN-010 | P1 | Provide a financial commentary field for variance notes. | Notes are attributable and auditable. |
| FIN-011 | P2 | Support configurable chart-of-accounts mapping. | Mapping can be changed without rewriting dashboard calculations. |
| FIN-012 | P2 | Support cash-flow, capital expenditure and debt metrics if a validated model is later supplied. | These are excluded from POC NOI unless specifically modeled. |

## 8.8 Forecasting and scenario analysis

| ID | Priority | Requirement | Acceptance intent |
|---|---|---|
| FCT-001 | P0 | Generate a transparent baseline leasing forecast by property and academic term. | Forecast output shows its inputs and method. |
| FCT-002 | P0 | Project leased occupancy at key future dates, including term start. | Forecast is distinct from executed leases. |
| FCT-003 | P0 | Generate a simple revenue/NOI projection from leasing/occupancy and financial assumptions. | Forecast assumptions and limitations are visible. |
| FCT-004 | P0 | Show forecast versus target/budget and quantify the gap. | Variance calculation is deterministic. |
| FCT-005 | P1 | Support what-if adjustments to lease pace, cancellation rate, renewal conversion, effective rent and expense growth. | Scenario does not overwrite baseline. |
| FCT-006 | P1 | Display low/base/high or confidence range where the method supports it. | Confidence is labeled as statistical or scenario range, not certainty. |
| FCT-007 | P1 | Compare baseline and scenario outputs. | Inputs changed and outputs affected are summarized. |
| FCT-008 | P2 | Support model calibration and back-testing. | Forecast errors are measured by property and horizon. |
| FCT-009 | P2 | Consider advanced statistical/ML models only when sufficient clean history exists. | Baseline remains available as benchmark. |

## 8.9 Benchmarking and comparative analysis

| ID | Priority | Requirement | Acceptance intent |
|---|---|---|---|
| BEN-001 | P0 | Compare properties within the portfolio for selected KPIs. | Aggregated weighted results are correct. |
| BEN-002 | P1 | Support comparisons by region, market and property cohort. | Scope and cohort filters are visible. |
| BEN-003 | P1 | Rank properties and identify top/bottom performers. | Ranking uses the selected metric and clear sort direction. |
| BEN-004 | P1 | Display both absolute results and normalized measures such as per-bed values. | Metric label clarifies unit. |
| BEN-005 | P2 | Import approved external market benchmarks. | External provenance, date and comparability caveats are retained. |

## 8.10 Exception and action management

| ID | Priority | Requirement | Acceptance intent |
|---|---|---|---|
| EXC-001 | P0 | Generate exceptions from configurable thresholds and rules. | A known synthetic scenario creates the expected exception. |
| EXC-002 | P0 | Categorize exceptions by leasing, occupancy, renewal, finance, data quality and forecast. | Filters work by category/severity/scope. |
| EXC-003 | P0 | Display exception severity, metric, threshold, observed value, scope and detected date. | User can understand why the exception fired. |
| EXC-004 | P0 | Allow authorized users to assign an owner, due date and status. | Changes are persisted and audited. |
| EXC-005 | P0 | Allow notes and resolution summary. | Notes are attributable with timestamps. |
| EXC-006 | P1 | Support acknowledgement, investigation, in progress, resolved and dismissed states. | State transitions are validated. |
| EXC-007 | P1 | Display aging and overdue actions. | Due-date calculations use configured timezone. |
| EXC-008 | P1 | Link an exception to the relevant property, KPI and filtered analytical view. | Context is preserved. |
| EXC-009 | P2 | Support notifications by email or collaboration platform. | Requires explicit channel integration and user consent/configuration. |

## 8.11 Reporting and distribution

| ID | Priority | Requirement | Acceptance intent |
|---|---|---|
| RPT-001 | P0 | Export a filtered analytical table to CSV. | Export uses the same filters, sort and permissions as the UI. |
| RPT-002 | P0 | Provide a print-friendly report view. | Key context, filters, as-of date and definitions appear on the report. |
| RPT-003 | P1 | Save reusable report configurations. | Configuration can be reopened by the owner or shared audience. |
| RPT-004 | P1 | Generate a management summary for a selected period/scope. | Summary is based on deterministic metric results. |
| RPT-005 | P1 | Support scheduled report definitions in the application. | POC may simulate scheduling before adding outbound email. |
| RPT-006 | P2 | Support XLSX and PDF exports. | Use a reviewed export library and protect against formula injection. |
| RPT-007 | P2 | Support delivery through approved email/collaboration integrations. | Must be authorized and audited. |

## 8.12 AI business intelligence

| ID | Priority | Requirement | Acceptance intent |
|---|---|---|---|
| AI-001 | P0 | Provide a conversational interface for questions about approved analytical data. | User can ask a bounded question and receive a grounded answer. |
| AI-002 | P0 | Invoke only curated, permission-aware API tools. | No direct unrestricted model-to-SQL access. |
| AI-003 | P0 | Include the scope, period, date basis and data freshness in answers. | Answer context is visible. |
| AI-004 | P0 | Distinguish calculated facts from interpretation and recommendations. | Output labels evidence and inference. |
| AI-005 | P0 | Cite the dashboard metric, report or data query used to support key claims. | User can open the supporting view. |
| AI-006 | P1 | Generate concise summaries of selected exceptions. | Summary uses only supplied exception facts. |
| AI-007 | P1 | Explain a KPI movement using ranked contributors from the API. | AI explains API-computed contributors rather than inventing them. |
| AI-008 | P1 | Generate draft management commentary for a report. | User can review/edit before distribution. |
| AI-009 | P1 | Enforce per-user and system token budgets, rate limits and output limits. | Usage can be inspected by administrators. |
| AI-010 | P1 | Provide a clear fallback when AI is unavailable or over budget. | Core analytics remain usable. |
| AI-011 | P2 | Support user feedback on answer usefulness and accuracy. | Feedback is stored without exposing private data to unauthorized users. |
| AI-012 | P2 | Add approved document retrieval for metric glossary and process documentation. | Only approved, versioned documents are indexed. |

## 8.13 Administration and data operations

| ID | Priority | Requirement | Acceptance intent |
|---|---|---|---|
| ADM-001 | P0 | Display last successful data refresh and current dataset version. | Freshness is explicit across application. |
| ADM-002 | P0 | Display synthetic data generation/build metadata. | Admin can identify seed, scenario set and generation timestamp. |
| ADM-003 | P0 | Provide role and scope assignments for demo users. | Unauthorized scope changes are prevented and audited. |
| ADM-004 | P1 | Configure KPI targets and exception thresholds. | Versioned changes affect future calculations without silently changing history. |
| ADM-005 | P1 | Configure property, region and term reference data. | Effective dates and referential integrity are validated. |
| ADM-006 | P1 | Display data quality tests and failures. | Failed checks are visible, not silently ignored. |
| ADM-007 | P2 | Manage metric definitions and help text from configuration. | Changes are versioned and attributable. |

---

# 9. Key user journeys and demonstration scripts

These journeys should be supported by the same data and KPI layer, not custom one-off screens.

## 9.1 Journey J-01 — Executive identifies portfolio risk

1. Executive signs in and sees portfolio scorecard.
2. Dashboard highlights leasing pace below target and forecast occupancy risk.
3. Executive selects the regional variance.
4. Regional comparison identifies two properties contributing most to the gap.
5. Executive opens a property scorecard and reviews lease pace, renewal progress and forecast.
6. AI generates a short explanation using the metric results and exceptions.
7. Executive opens the supporting analysis and exports a management summary.

**Demonstrates:** role-specific dashboard, shared KPI logic, drill-down, forecast, exceptions, AI summary and report export.

## 9.2 Journey J-02 — Regional manager investigates a weak property

1. Regional manager sees a property ranked below its regional peers.
2. Selects the property and academic term.
3. Leasing pace chart shows the divergence began several weeks earlier.
4. Funnel view shows application-to-executed-lease conversion has dropped.
5. Stage-aging view indicates an increase in applications waiting for a decision.
6. Manager creates an action, assigns the property manager and sets a due date.
7. The action appears in the exception/action list and can be reviewed later.

**Demonstrates:** comparative analysis, funnel conversion, time-based diagnosis and action management.

## 9.3 Journey J-03 — Analyst creates a weekly leasing report

1. Analyst selects academic year, term, region and comparison basis.
2. Opens leasing pace and chooses the relevant properties.
3. Adds trend, property ranking and funnel summary to a report view.
4. Exports a CSV for further work or produces a print-friendly summary.
5. Saves the filtered view for reuse.
6. Uses AI to draft a concise narrative, checks it against the charts and edits it before sharing.

**Demonstrates:** analyst workflow, report reuse, data export, metric consistency and AI-assisted writing.

## 9.4 Journey J-04 — Finance investigates NOI deterioration

1. Finance analyst sees revenue above budget but NOI below budget.
2. Opens the property financial detail.
3. Variance bridge identifies utilities and repairs as major unfavorable contributors.
4. Analyst drills to transaction lines and checks period/category details.
5. Analyst compares the same period with prior year.
6. Adds variance commentary and exports the finance view.
7. A linked action is created for follow-up.

**Demonstrates:** financial calculations, variance contributors, transaction drill-down and cross-functional action.

## 9.5 Journey J-05 — Property manager uses the PWA on a phone

1. Property manager opens the installed PWA.
2. Home screen shows leased beds, available beds, renewal progress and urgent exceptions.
3. Manager opens an exception and reviews context.
4. Assigns/updates the action and adds a note.
5. Returns to the property summary without losing the selected property/term.

**Demonstrates:** mobile-first operational experience, responsive interaction and secure action update.

## 9.6 Journey J-06 — AI explains an expense anomaly

1. Authorized finance user asks: “What drove the increase in operating expenses at Harbor Point this quarter?”
2. AI resolves scope and period from the user's context, or asks one bounded clarification if required.
3. AI calls the approved variance-contributor endpoint.
4. API returns category totals, comparisons, freshness and drill-down references.
5. AI summarizes the largest drivers and clearly distinguishes facts from potential explanations.
6. User opens the supporting financial analysis.

**Demonstrates:** bounded AI tool use, permission enforcement, sourced answers and no direct SQL generation.

---

# 10. KPI catalog and calculation standards

## 10.1 Calculation governance

Every metric must have:

- A unique metric key and display label.
- Business definition and purpose.
- Numerator and denominator where applicable.
- Grain and aggregation rule.
- Date basis and time zone.
- Inclusion/exclusion rules.
- Currency/unit.
- Handling of missing or zero denominators.
- Metric owner or responsible domain.
- Version/effective date.
- Known caveats and validation status.

Metrics must be calculated once in the semantic/data layer and reused by dashboards, exports and AI tools. Avoid implementing similar formulas independently in React components.

## 10.2 Leasing and occupancy measures

| Metric key | Display name | POC calculation / rule | Important caveat |
|---|---|---|---|
| `inventory.rentable_beds` | Rentable beds | Count distinct beds whose status is rentable on selected effective date. | Offline or non-leasable beds excluded. |
| `inventory.offline_beds` | Offline beds | Count distinct beds with an effective offline status. | Must not be double-counted in rentable denominator. |
| `leasing.executed_beds` | Executed leased beds | Distinct beds covered by qualifying executed leases for the selected term/date. | Unit-based leases need equivalent bed allocation rules. |
| `leasing.available_beds` | Available beds | Rentable beds minus qualifying executed leased beds for selected date/term. | May include reserved/held status only if defined. |
| `leasing.gross_leases` | Gross leases | Count qualifying executed lease events in period/cohort. | Distinguish lease records from bed count. |
| `leasing.cancelled_beds` | Cancelled beds | Beds associated with qualifying cancellation events. | Cancellation event timing and reversal rules matter. |
| `leasing.net_leased_beds` | Net leased beds | Gross executed leased beds less qualifying cancelled/reversed beds. | Do not net events twice. |
| `leasing.pace_pct` | Leasing target attainment | Cumulative qualifying leased beds as of snapshot ÷ target beds. | Target version and as-of date visible. |
| `leasing.prior_year_pace_delta_pp` | Prior-year pace delta | Current pace % minus prior-year pace % at same pace date. | Show percentage-point difference, not relative percent. |
| `leasing.funnel_conversion` | Stage conversion | Unique entities reaching next stage ÷ eligible entities reaching prior stage in a defined cohort. | Define cohort attribution and window. |
| `leasing.cancellation_rate` | Cancellation rate | Cancelled executed lease cohort count ÷ executed lease cohort count. | Use a matured cohort or label still-open period as provisional. |
| `leasing.avg_stage_days` | Average stage duration | Average elapsed time between stage timestamps for completed transitions. | Median and percentiles may be more robust than average. |
| `occupancy.physical_pct` | Physical occupancy | Physically occupied beds ÷ rentable beds on snapshot date. | Requires occupancy evidence; not inferred from lease alone. |
| `occupancy.leased_pct` | Leased occupancy | Beds with qualifying leases effective for selected date ÷ rentable beds. | May lead physical occupancy before move-in. |
| `occupancy.prelease_pct` | Preleasing percentage | Executed beds for future term as of snapshot ÷ term rentable beds. | Label as future-term preleasing. |
| `renewal.eligible_beds` | Renewal-eligible beds | Count beds in expiring contracts deemed eligible under configured rules. | Eligibility rule requires validation. |
| `renewal.converted_beds` | Renewed beds | Eligible beds covered by accepted/executed renewal within cohort window. | Separate accepted from fully executed if both exist. |
| `renewal.conversion_pct` | Renewal conversion | Renewed eligible beds ÷ eligible beds in selected cohort. | Cohort maturity and pending statuses visible. |
| `rent.avg_contractual` | Average contractual rent | Total scheduled rent for defined period ÷ corresponding leased bed-months. | Specify monthly/per-bed or per-unit basis. |
| `rent.avg_effective` | Average effective rent | (Scheduled rent less defined concessions) ÷ lease months/bed-months. | POC concession treatment is simplified. |

## 10.3 Financial measures

| Metric key | Display name | POC calculation / rule | Important caveat |
|---|---|---|---|
| `finance.operating_revenue` | Operating revenue | Sum of mapped operating revenue transaction amounts for period. | Account mapping and accrual/cash basis need validation. |
| `finance.operating_expenses` | Operating expenses | Sum of mapped operating expense transaction amounts for period. | Exclude non-operating and capital items according to mapping. |
| `finance.noi` | Net operating income | Operating revenue minus operating expenses. | Simplified POC definition; exclusions require validation. |
| `finance.noi_margin_pct` | NOI margin | NOI ÷ operating revenue. | Undefined when revenue is zero. |
| `finance.budget_variance` | Budget variance | Actual minus selected budget amount. | Favorability depends on account category. |
| `finance.budget_variance_pct` | Budget variance % | (Actual − Budget) ÷ absolute Budget, when budget ≠ 0. | Display N/A for zero budget; favorable sign is category-dependent. |
| `finance.forecast_variance` | Forecast versus budget | Forecast minus selected budget. | Clearly distinguish actualized and forecast portions. |
| `finance.revenue_per_bed` | Revenue per rentable bed | Operating revenue ÷ average rentable beds for period. | Monthly/annual period basis must be labeled. |
| `finance.expense_per_bed` | Expense per rentable bed | Operating expenses ÷ average rentable beds for period. | Use average or period-end bed count consistently. |
| `finance.noi_per_bed` | NOI per rentable bed | NOI ÷ average rentable beds for period. | Do not compare different period lengths without normalization. |
| `finance.effective_revenue` | Effective rental revenue | POC measure derived from recognized rent net of defined concessions/credits. | Keep separate from contractual rent and ledger revenue. |

## 10.4 Aggregation rules

- Portfolio and regional occupancy percentages must be calculated from summed numerators divided by summed denominators, not by averaging property percentages.
- Average rent should use the appropriate bed-month or unit-month weighting, not a simple average of property averages.
- Financial amounts can be summed only when currency and accounting period are compatible.
- Per-bed metrics should use a clearly defined average inventory denominator.
- Conversion percentages should be recalculated from summed cohort counts; do not average property conversion percentages without weighting.
- Comparisons must align on compatible periods. For academic pace, use days-before-term-start or an explicit milestone, not merely calendar date.
- Partial months/periods should be labeled and, where appropriate, compared with the same elapsed portion of prior periods.

---

# 11. Data architecture and warehouse design

## 11.1 Logical architecture

Recommended initial data flow:

```text
Synthetic source generators
        |
        v
Landing / staging tables
        |
        v
Validation and transformation jobs
        |
        v
SQL dimensional warehouse + semantic views
        |
        v
ASP.NET Core API (domain services, authorization, query services)
        |
        v
React + TypeScript PWA
        |
        +--> reports / exports
        +--> bounded AI tools
```

The POC can generate source-like CSV/JSON batches or insert directly into staging tables. Keeping a staging layer is valuable because it demonstrates how real source systems could be onboarded later without pretending the POC is integrated with them.

## 11.2 Database schemas

Suggested SQL Server schemas:

| Schema | Purpose |
|---|---|
| `ref` | Reference data and effective-dated configuration. |
| `stg` | Raw synthetic source-like data before transformation. |
| `dw` | Dimensional warehouse facts and dimensions. |
| `sem` | Curated semantic views and reusable measures. |
| `app` | Users, roles, saved views, action records, notes and application configuration. |
| `audit` | Audit events and administrative changes. |
| `ops` | Data pipeline runs, quality checks and refresh metadata. |

## 11.3 Dimensions

### `dw.DimDate`

One row per calendar date.

Suggested columns: `DateKey` (int YYYYMMDD), `CalendarDate`, `DayOfWeek`, `DayName`, `WeekStartDate`, `MonthNumber`, `MonthName`, `QuarterNumber`, `CalendarYear`, `FiscalPeriodKey`, `IsWeekend`, `IsMonthEnd`.

### `dw.DimProperty`

One row per property version (Type 2 history where appropriate).

Suggested columns: `PropertyKey`, `PropertyId` (stable business key), `PropertyName`, `CampusKey`, `MarketKey`, `RegionKey`, `OwnershipTypeKey`, `ManagementTypeKey`, `OpenedDateKey`, `PropertyStatus`, `TotalUnits`, `CurrentRentableBeds`, `EffectiveStartDate`, `EffectiveEndDate`, `IsCurrent`.

### Other dimensions

| Table | Grain / role | Representative attributes |
|---|---|---|
| `DimRegion` | One region/version | Name, code, manager demo scope. |
| `DimMarket` | One market/version | Name, region, market type. |
| `DimCampus` | One fictional campus/version | Name, market, academic calendar identifier. |
| `DimUnit` | One unit/version | Unit code, property, floor plan, bedroom/bath count, unit status. |
| `DimBed` | One bed/version | Bed code, unit, property, rentable flag, effective dates. |
| `DimAcademicYear` | One academic year | Start/end dates, label, cycle. |
| `DimAcademicTerm` | One term | Academic year, start/end dates, key milestones. |
| `DimLeaseType` | One lease type | Bed-based/unit-based, term length, renewal flag. |
| `DimLeaseStage` | One funnel stage | Stage name, sequence, active/final flag. |
| `DimLeadSource` | One lead source | Channel, source, campaign grouping. |
| `DimExpenseCategory` | One mapped category | Parent category, operating/non-operating, controllable flag. |
| `DimRevenueCategory` | One mapped category | Rent/fee/other revenue classification. |
| `DimAccount` | One account mapping/version | Account code, description, category, financial statement line. |
| `DimScenario` | One forecast scenario | Name, type, created by, version. |
| `DimCurrency` | One currency | ISO code, decimal precision. |
| `DimOrganization` | One legal/management entity | Entity identifiers and hierarchy. |

Dimensions should use surrogate keys, preserve stable business keys and use Type 2 history where an attribute change must be historically reportable. Do not Type 2 every descriptive column without a reason.

## 11.4 Fact tables

### `dw.FactLease`

**Grain:** One executed lease agreement or lease version. If one agreement covers multiple beds, either create a lease header and a separate lease-bed bridge or make one fact row per lease-bed allocation. The recommended analytical fact is one row per lease-bed allocation to simplify bed-level leasing counts.

Suggested columns:

- `LeaseFactKey`
- `LeaseBusinessId` (synthetic stable key)
- `LeaseVersion`
- `PropertyKey`, `UnitKey`, `BedKey`
- `AcademicTermKey`, `LeaseTypeKey`
- `ExecutedDateKey`, `LeaseStartDateKey`, `LeaseEndDateKey`
- `LeaseStatusKey`
- `ContractualMonthlyRent`
- `TotalScheduledRent`
- `TotalConcessionAmount`
- `LeaseMonths`
- `EffectiveMonthlyRent`
- `IsRenewal`
- `SourceSystemKey` (synthetic source label)
- `LoadBatchId`

Do not store real resident names, student IDs, dates of birth or contact details in the POC.

### `dw.FactLeasingFunnelEvent`

**Grain:** One funnel stage event for a synthetic prospect/application journey.

Suggested columns: `FunnelEventKey`, `ProspectSyntheticKey`, `PropertyKey`, `AcademicTermKey`, `LeadSourceKey`, `LeaseStageKey`, `EventDateKey`, `EventTimestamp`, `OutcomeCode`, `IsQualified`, `RelatedLeaseBusinessId` (nullable), `LoadBatchId`.

Prospect keys must be synthetic non-identifying identifiers. For cohort metrics, retain event timestamps and a clearly defined cohort assignment rule.

### `dw.FactLeasingSnapshot`

**Grain:** One property/academic-term/as-of-date snapshot, optionally split by channel or floor plan.

Suggested columns: `SnapshotDateKey`, `PropertyKey`, `AcademicTermKey`, `LeadSourceKey` (optional), `FloorPlanKey` (optional), `LeadsToDate`, `ToursToDate`, `ApplicationsToDate`, `ApprovalsToDate`, `ExecutedBedsToDate`, `CancelledBedsToDate`, `NetLeasedBedsToDate`, `TargetLeasedBedsToDate`, `LoadBatchId`.

A snapshot fact is valuable for pace analysis; do not attempt to reconstruct historical pace from current lease status alone.

### `dw.FactOccupancySnapshot`

**Grain:** One bed per snapshot date, or one property/date/term aggregate in the simplified implementation.

Suggested columns: `SnapshotDateKey`, `EffectiveOccupancyDateKey`, `PropertyKey`, `UnitKey`, `BedKey` (nullable for aggregate grain), `AcademicTermKey`, `InventoryStatusKey`, `LeaseStatusKey`, `PhysicalOccupancyStatusKey`, `IsRentable`, `IsLeased`, `IsPhysicallyOccupied`, `IsOffline`, `LoadBatchId`.

Do not mix bed-level and property-level rows in one unmarked grain. For performance, provide a separate aggregate fact or semantic view.

### `dw.FactRenewal`

**Grain:** One eligible expiring lease/bed renewal opportunity.

Suggested columns: `RenewalFactKey`, `PriorLeaseBusinessId`, `PropertyKey`, `BedKey`, `AcademicTermKey`, `ExpiryDateKey`, `EligibleFlag`, `OfferDateKey`, `OfferRent`, `PriorRent`, `RenewalStatusKey`, `AcceptedDateKey`, `ExecutedRenewalLeaseBusinessId`, `LoadBatchId`.

### `dw.FactFinancialTransaction`

**Grain:** One synthetic general-ledger transaction line.

Suggested columns: `FinancialTransactionKey`, `TransactionBusinessId`, `PropertyKey`, `OrganizationKey`, `AccountKey`, `RevenueCategoryKey` (nullable), `ExpenseCategoryKey` (nullable), `TransactionDateKey`, `PostingPeriodKey`, `ScenarioKey`, `CurrencyKey`, `Amount`, `DebitCreditIndicator`, `DescriptionSynthetic`, `SourceBatchId`.

Use a consistent sign convention. Recommended semantic convention: revenue and expenses are represented as positive values in their own measures, while financial statement presentation determines whether expenses subtract from revenue. Avoid a mixture of signed and unsigned values without a documented rule.

### `dw.FactBudget`

**Grain:** One property/entity/account/month/budget-version row.

Suggested columns: `BudgetFactKey`, `PropertyKey`, `OrganizationKey`, `AccountKey`, `FiscalPeriodKey`, `BudgetVersionKey`, `ScenarioKey`, `CurrencyKey`, `BudgetAmount`, `ApprovedFlag`, `LoadBatchId`.

### `dw.FactForecast`

**Grain:** One property/period/metric/scenario/version forecast row.

Suggested columns: `ForecastFactKey`, `PropertyKey`, `FiscalPeriodKey`, `AcademicTermKey` (nullable), `MetricKey`, `ScenarioKey`, `ForecastVersion`, `ForecastAmount`, `LowerBound`, `UpperBound`, `GeneratedDateKey`, `MethodCode`, `AssumptionJson`.

Keep forecast metric names and units controlled; do not use an unvalidated free-form metric string as the sole key.

### Application facts / operational entities

These belong in `app` rather than the analytical warehouse:

- `app.Exception`
- `app.ExceptionAssignment`
- `app.ExceptionComment`
- `app.ActionItem`
- `app.SavedView`
- `app.ReportDefinition`
- `app.UserPreference`
- `app.UserRole`
- `app.UserScope`
- `app.KpiTarget`
- `app.RuleConfiguration`
- `app.AiUsage`
- `app.AiFeedback`

Keep transactional action tracking separate from analytical facts unless an explicit reporting requirement calls for a snapshot/bridge into the warehouse.

## 11.5 Relationship overview

Typical dimensional relationships:

- Region → Market → Campus → Property.
- Property → Unit → Bed.
- Property → lease, leasing snapshot, occupancy snapshot, renewal and financial facts.
- Academic year → academic term → leases, leasing snapshots and renewal facts.
- Date dimensions connect to multiple role-playing dates such as executed date, start date, snapshot date, posting date and fiscal period.
- Account maps to revenue or expense categories and financial statement line.
- Scenario connects forecast/budget facts and scenario analysis.

Use role-playing date dimensions or explicit date keys with semantic views so consumers can identify which date each chart uses.

## 11.6 Data loading and quality

The POC should implement repeatable load stages:

1. Generate source-like files or staging records.
2. Validate required fields, valid references, date ranges and numeric constraints.
3. Load/update dimensions.
4. Load facts.
5. Rebuild or incrementally refresh analytical aggregates/views.
6. Run reconciliation and data-quality checks.
7. Publish a successful dataset version and timestamp.

Required quality checks:

- Every fact foreign key resolves or is explicitly assigned to an Unknown member.
- Lease end date is after lease start date.
- Executed lease beds do not exceed available rentable inventory for the same effective period without an explicit overbooking scenario.
- Property inventory rollups reconcile to unit/bed reference data.
- Budget and actual rows have compatible account/category and currency mappings.
- Financial totals reconcile from transaction to property/month/category.
- Snapshot dates are valid and not accidentally duplicated at the declared grain.
- Forecast periods begin after the generated/actualized cutoff unless explicitly designated as historical forecast back-test.
- Load batch status and freshness are recorded.

## 11.7 Semantic layer and views

The API should query curated views or parameterized stored procedures rather than duplicate complicated joins in every endpoint. Suggested semantic objects:

- `sem.vw_PortfolioKpiMonthly`
- `sem.vw_PropertyScorecard`
- `sem.vw_LeasingPaceByPropertyTerm`
- `sem.vw_LeasingFunnelByStage`
- `sem.vw_LeasingConversionByChannel`
- `sem.vw_OccupancyByEffectiveDate`
- `sem.vw_RenewalCohortPerformance`
- `sem.vw_FinancialPerformanceMonthly`
- `sem.vw_BudgetVarianceByCategory`
- `sem.vw_NoiVarianceContributors`
- `sem.vw_PropertyBenchmark`
- `sem.vw_ForecastVsBudget`
- `sem.vw_ExceptionEvidence`
- `sem.vw_DataFreshness`

These are logical names; implementation can use indexed views, ordinary views, procedures or pre-aggregated tables according to observed performance. Keep the semantic contracts stable even if the physical implementation evolves.

---

# 12. API and backend specification

## 12.1 Backend approach

Use a **modular monolith** for the POC: one ASP.NET Core REST API with clear domain boundaries and independently testable modules. This is preferable to introducing multiple independently deployed microservices before there is a demonstrated scaling, ownership or release requirement. The architecture should keep domain modules separable so they can be extracted later if justified.

Suggested modules:

- Identity and authorization.
- Portfolio and inventory.
- Leasing.
- Occupancy.
- Renewals.
- Financials.
- Forecasting.
- Benchmarking.
- Exceptions/actions.
- Reporting.
- AI orchestration.
- Administration/data operations.

## 12.2 API conventions

- Base path: `/api/v1`.
- JSON request/response contracts.
- OpenAPI/Swagger generated from the API.
- UTC timestamps in transport contracts; user-local display handled by client/configuration.
- ISO date format (`YYYY-MM-DD`) for date-only filters.
- Currency code included with monetary values.
- Explicit units for ratios, percentages, counts and per-bed metrics.
- Pagination for detail endpoints.
- Server-side filtering and sorting; validate allowed sort fields.
- Consistent error contract using problem-details semantics.
- Correlation/request ID returned for diagnostics.
- API versioning policy documented before public integration.

Example response envelope:

```json
{
  "data": {
    "portfolioId": "NSL",
    "academicYear": "2026-2027",
    "academicTerm": "Fall 2026",
    "asOfDate": "2026-12-01",
    "metrics": []
  },
  "meta": {
    "generatedAtUtc": "2026-12-05T18:00:00Z",
    "dataAsOfUtc": "2026-12-05T17:30:00Z",
    "currency": "USD",
    "requestId": "synthetic-request-id"
  }
}
```

## 12.3 Authentication and authorization

- Use standards-based authentication (OIDC/OAuth 2.0) for a deployed environment.
- Local development may use a seeded demo identity provider or a clearly isolated development authentication handler.
- Do not embed secrets in the React bundle.
- API derives user identity, role claims and scope grants from trusted identity/application records.
- Every query applies authorized scope before aggregating or returning records.
- Exports, AI tools and saved views use the same authorization pipeline.
- Use short-lived access tokens and secure refresh behavior according to identity provider guidance.
- Admin actions require explicit administrative authorization and audit records.

## 12.4 Endpoint catalogue

The following is a suggested starting contract. Endpoint shapes can be refined during implementation but should retain stable domain semantics.

### Identity / context

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/v1/me` | Current user, roles, scopes and preferences. |
| GET | `/api/v1/me/navigation` | Allowed modules/navigation. |
| GET | `/api/v1/me/dashboard` | Persona dashboard definition and widget configuration. |
| PUT | `/api/v1/me/preferences` | User preferences such as default term and layout. |

### Portfolio

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/v1/portfolio/hierarchy` | Authorized hierarchy. |
| GET | `/api/v1/regions` | Regions in scope. |
| GET | `/api/v1/markets` | Markets, optionally filtered by region. |
| GET | `/api/v1/properties` | Property list with filter and paging. |
| GET | `/api/v1/properties/{propertyId}` | Property profile. |
| GET | `/api/v1/properties/{propertyId}/scorecard` | Unified property scorecard. |
| GET | `/api/v1/properties/{propertyId}/inventory` | Unit/bed inventory summary. |

### Leasing / occupancy / renewals

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/v1/analytics/leasing/summary` | Leasing summary by selected scope and term. |
| GET | `/api/v1/analytics/leasing/pace` | Current and comparison pace series. |
| GET | `/api/v1/analytics/leasing/funnel` | Funnel stage counts/conversion. |
| GET | `/api/v1/analytics/leasing/channels` | Channel/source analysis. |
| GET | `/api/v1/analytics/leasing/records` | Paginated synthetic lease/funnel drill-down. |
| GET | `/api/v1/analytics/occupancy/summary` | Inventory, leased and physical occupancy. |
| GET | `/api/v1/analytics/occupancy/trend` | Occupancy trend by date/effective date. |
| GET | `/api/v1/analytics/renewals/summary` | Renewal cohort status and conversion. |
| GET | `/api/v1/analytics/renewals/trend` | Renewal pace over time. |

### Financials / forecast / benchmark

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/v1/analytics/financials/summary` | Revenue, expense and NOI summary. |
| GET | `/api/v1/analytics/financials/trend` | Period trend. |
| GET | `/api/v1/analytics/financials/variance` | Budget/actual/forecast variance. |
| GET | `/api/v1/analytics/financials/variance-contributors` | Ranked category drivers. |
| GET | `/api/v1/analytics/financials/transactions` | Authorized transaction drill-down. |
| GET | `/api/v1/analytics/forecast/summary` | Forecast by scope/metric/period. |
| POST | `/api/v1/analytics/forecast/scenarios` | Create a what-if scenario from bounded inputs. |
| GET | `/api/v1/analytics/forecast/scenarios/{scenarioId}` | Retrieve scenario results. |
| GET | `/api/v1/analytics/benchmarks/properties` | Comparative property dataset. |

### Exceptions / reports / administration

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/v1/exceptions` | Filtered exception list. |
| GET | `/api/v1/exceptions/{exceptionId}` | Exception details/evidence. |
| POST | `/api/v1/exceptions/{exceptionId}/actions` | Create/assign action. |
| PATCH | `/api/v1/actions/{actionId}` | Update owner, due date, status or note. |
| POST | `/api/v1/reports` | Save report definition. |
| GET | `/api/v1/reports` | List authorized saved reports. |
| POST | `/api/v1/reports/{reportId}/export` | Generate authorized export. |
| GET | `/api/v1/operations/freshness` | Data freshness. |
| GET | `/api/v1/operations/quality` | Data quality status. |
| GET/POST | `/api/v1/admin/users` | Demo user administration. |
| GET/PUT | `/api/v1/admin/rules` | Exception/target rule configuration. |

### AI

| Method | Endpoint | Purpose |
|---|---|---|
| POST | `/api/v1/ai/conversations` | Start conversation. |
| POST | `/api/v1/ai/conversations/{id}/messages` | Submit a message and receive a bounded answer. |
| GET | `/api/v1/ai/conversations/{id}` | Retrieve permitted conversation history. |
| POST | `/api/v1/ai/feedback` | Submit answer feedback. |
| GET | `/api/v1/ai/usage` | User/admin usage summary, subject to permission. |

## 12.5 Query filter contract

Common filters should be explicit query parameters where possible:

- `academicYearId`
- `academicTermId`
- `asOfDate`
- `fromDate`, `toDate`
- `dateBasis` (e.g. `snapshot`, `executed`, `effective`, `posting`)
- `regionId`
- `marketId`
- `propertyId`
- `comparison` (e.g. `target`, `budget`, `priorYear`, `priorPeriod`)
- `groupBy` (allow-listed)
- `sortBy` (allow-listed)
- `sortDirection`
- `page`, `pageSize`

The server must reject unsupported combinations instead of silently ignoring them. Do not accept raw SQL, arbitrary column expressions or unrestricted dynamic query fragments from the client.

## 12.6 Error handling

Use consistent machine-readable error codes such as:

- `VALIDATION_ERROR`
- `UNAUTHENTICATED`
- `FORBIDDEN_SCOPE`
- `NOT_FOUND`
- `INVALID_FILTER_COMBINATION`
- `DATA_NOT_READY`
- `STALE_DATA_WARNING`
- `FORECAST_SCENARIO_LIMIT_EXCEEDED`
- `AI_BUDGET_EXCEEDED`
- `DEPENDENCY_UNAVAILABLE`

Do not return stack traces, SQL text, connection details or secrets to clients.

## 12.7 API performance and caching

- Cache reference data and stable property profiles.
- Cache portfolio summary results using a key that includes scope and filter context.
- Do not share a cached result across users with different authorization scopes unless the cache key includes the effective scope/security partition.
- Use pre-aggregated monthly/weekly data for dashboard tiles.
- Paginate detailed tables and cap maximum page size.
- Use cancellation tokens and query timeouts.
- Log query duration and row counts without logging sensitive payloads.
- Provide a stale-data indicator where cache/refresh timing matters.

---

# 13. Frontend and UX specification

## 13.1 Technology

- React with TypeScript.
- Vite or an equivalent modern build tool.
- React Router or equivalent route handling.
- A consistent component system/design tokens.
- A query/cache library for API state (e.g. TanStack Query).
- A charting library selected after a small proof of chart requirements and licensing.
- Schema-based request/response validation at boundaries where beneficial.
- Unit/component tests and end-to-end browser tests.

Avoid binding core business calculations into chart components. Components render API results; semantic definitions remain in the backend/data layer.

## 13.2 Responsive breakpoints

Suggested starting breakpoints (adjust after testing):

| Device layout | Approximate width | Design behavior |
|---|---:|---|
| Phone | 320–767 px | Single column, compact KPIs, filter sheet, simplified charts, card/table toggle. |
| Tablet | 768–1199 px | Two-column dashboard where suitable, collapsible navigation, touch-friendly data exploration. |
| Desktop | 1200 px+ | Full navigation, multi-column dashboards, dense tables and side-by-side comparisons. |

Do not treat breakpoint values as a substitute for content-based responsive testing.

## 13.3 Dashboard widget types

Reusable widgets should include:

- KPI card with current value, delta, target and sparkline.
- Trend chart (line/area).
- Comparative bar chart.
- Leasing funnel.
- Property ranking table.
- Budget variance bridge/waterfall-like view.
- Exception list.
- Forecast band chart.
- Inventory composition chart.
- Renewal status progress.
- Data freshness/status indicator.
- AI narrative summary with source links.

Each widget should support loading, empty, partial-data, stale-data and error states. Empty states should explain what filter or data condition resulted in no values.

## 13.4 Interaction standards

- Filters update relevant widgets consistently.
- Charts offer accessible labels, tooltips and a table alternative.
- Selecting a chart segment filters/opens the relevant detail where appropriate.
- Tables support sorting, pagination and a useful mobile card mode.
- Metric labels link to definitions.
- Date basis appears near time-series views.
- Clear-filters is always easy to find.
- User can copy a link to a saved view, subject to authorization.
- Avoid displaying too many KPI cards; hierarchy and exception salience matter more than volume.

## 13.5 Design direction

Use a restrained enterprise analytics aesthetic rather than a consumer real-estate listing design:

- Clear information hierarchy.
- Neutral surfaces with one primary action color and restrained status colors.
- Consistent positive/negative/neutral semantics.
- High-contrast data labels and keyboard focus states.
- Dense desktop tables with adequate spacing and readable numeric alignment.
- Compact mobile cards that prioritize urgency and next action.
- Avoid color as the only indicator of status.

Branding must remain fictional and independently identifiable during the POC.

## 13.6 Accessibility

Target WCAG 2.2 AA as a product goal, subject to testing. Include:

- Keyboard navigation for menus, dialogs, filters and data tables.
- Visible focus indicators.
- Semantic headings and form labels.
- Screen-reader descriptions for charts and KPI changes.
- Color-contrast checks.
- Reduced-motion support.
- Accessible table alternatives for chart data.
- Touch targets appropriate for mobile.

---

# 14. PWA and offline requirements

## 14.1 PWA capabilities

- Installable web application manifest with name, icons, theme color and start URL.
- Service worker for application shell and static assets.
- Responsive behavior on supported modern browsers.
- Update notification or controlled refresh when a new service-worker version is available.
- Network status indication when useful.
- Deep links that restore a permitted route and context after installation.

## 14.2 Offline policy

This is a financial/operational analytics application. Offline behavior should be conservative.

**Cache by default:**
- Static application assets.
- Non-sensitive UI configuration.
- Publicly safe reference labels where appropriate.

**Do not cache by default:**
- Detailed financial transactions.
- User/lease-level records.
- Sensitive exceptions/comments.
- Authentication tokens in custom local storage.
- AI conversation content beyond the explicitly designed secure session policy.

A future offline mode may allow an authenticated user to deliberately pin a limited, aggregated report snapshot with a visible “as of” timestamp, encryption/storage controls and automatic expiry. This is P2 and requires security review.

The initial POC should not queue financial write operations offline. Exception/action edits should require a live connection and clear confirmation of server persistence.

---

# 15. Forecasting and analytical methodology

## 15.1 Forecasting principles

- Begin with understandable baseline methods before advanced machine learning.
- Store model version, generation timestamp, scenario and assumptions.
- Retain actuals separately from forecast values.
- Compare forecast outputs with prior forecast versions and eventual actual outcomes.
- Display uncertainty and limitations.
- Avoid false precision; use whole beds or sensible monetary precision.
- Do not imply a forecast is a commitment or guaranteed outcome.

## 15.2 Leasing pace baseline

A reasonable POC baseline can use historical cumulative leasing curves aligned by `daysBeforeTermStart`.

For each property/term cohort:

1. Calculate cumulative net leased beds by snapshot date.
2. Convert snapshot date to days before term start.
3. Derive a historical pace curve from one or more completed cycles.
4. Adjust for the current target/inventory where configured.
5. Apply a current-cycle modifier based on recent pace acceleration/deceleration, with conservative bounds.
6. Project expected leased beds at term start and selected milestones.

If there are insufficient historical observations, fall back to a simpler current-cycle run-rate or portfolio/market curve and label the fallback.

## 15.3 Renewal baseline

Potential renewal projection can be estimated from eligible expiring beds multiplied by an expected conversion rate. The rate may be property-specific where enough history exists; otherwise use a broader cohort. Clearly separate:

- Confirmed renewals.
- Pending offers.
- Expected renewals.
- Expected non-renewals.

Do not treat pending offers as executed leases.

## 15.4 Financial baseline

For the POC:

- Revenue projection can be driven by leased bed-months, effective monthly rent and other modeled revenue assumptions.
- Expense projection can use recent actual run-rate, budget phasing or configurable growth rates.
- NOI projection equals projected operating revenue less projected operating expenses under the documented POC mapping.
- Scenarios can adjust leasing pace, cancellation rates, effective rent, renewal conversion and expense inflation.

Avoid implying that rent assumptions or expense behavior are predictive without sufficient data.

## 15.5 Forecast back-testing

At minimum, provide a developer/admin analysis that compares historical forecasts with eventual outcomes:

- Mean absolute error (MAE).
- Mean absolute percentage error only when denominator is appropriate and non-zero.
- Bias (systematic over/under forecasting).
- Error by property, horizon and academic term.
- Baseline versus scenario/model comparisons.

Forecasting should not be a black box in the POC. A transparent model that can be discussed with a prospective customer is more valuable than an opaque model that looks sophisticated but cannot be explained.

---

# 16. Exception rules and action workflow

## 16.1 Initial rule catalogue

Rules should be configurable by threshold, scope, severity and minimum volume. Seed the POC with examples:

| Rule ID | Category | Example condition | Severity |
|---|---|---|---|
| ER-001 | Leasing | Leasing pace is more than 8 percentage points below target at the selected milestone. | High |
| ER-002 | Leasing | Leasing pace declines for two consecutive comparison periods while target gap widens. | Medium |
| ER-003 | Funnel | Application-to-executed conversion falls more than 15% relative to its baseline, above minimum cohort size. | Medium |
| ER-004 | Leasing | Cancellation rate exceeds configured property/portfolio threshold. | High |
| ER-005 | Renewal | Renewal conversion is below target and eligible cohort is material. | High |
| ER-006 | Occupancy | Forecast leased occupancy at term start is below target. | High |
| ER-007 | Finance | Unfavorable operating expense variance exceeds amount and percentage thresholds. | Medium/High |
| ER-008 | Finance | NOI is below budget despite revenue being at/above budget. | High |
| ER-009 | Finance | A category shows an unusual month-over-month increase. | Medium |
| ER-010 | Data quality | Required data refresh is late or a quality check fails. | High |

The specific thresholds are illustrative and must be editable. Use materiality thresholds to avoid flooding the interface with low-value alerts.

## 16.2 Action lifecycle

Suggested states:

`New → Acknowledged → Investigating → In Progress → Resolved`

Additional state: `Dismissed` with a required reason and permission check.

Action fields:

- Action ID.
- Linked exception ID (optional).
- Title and description.
- Property/region and metric context.
- Owner user ID.
- Due date.
- Priority.
- Status.
- Created/updated timestamps.
- Comments/notes.
- Resolution summary.
- Audit metadata.

The POC is an internal follow-up tracker, not a replacement for enterprise work management. Do not add complex project management features prematurely.

---

# 17. AI capabilities, architecture and token-cost controls

## 17.1 AI product objective

AI should reduce the effort required to find, interpret and communicate business insight. It should not become the system of record, calculation engine or authority for accounting policy.

High-value use cases:

1. Ask a question in natural language and receive a grounded analytical answer.
2. Explain the contributors to a KPI movement.
3. Summarize exceptions for a region/property/period.
4. Draft weekly leasing or financial commentary.
5. Compare two properties and describe material differences.
6. Explain a forecast and its assumptions.
7. Help users discover available metrics and report capabilities.

## 17.2 Recommended AI architecture

```text
React AI panel
    |
    v
ASP.NET Core AI orchestration service
    |
    +--> Identity + permission context
    +--> Intent and scope resolution
    +--> Curated tool/function registry
    |       +--> leasing summary
    |       +--> property comparison
    |       +--> KPI definition
    |       +--> variance contributors
    |       +--> exception summary
    |       +--> forecast explanation
    |
    +--> Token budget / rate limit / cache
    |
    v
Approved LLM provider
    |
    v
Structured answer with data references and caveats
```

The model must never receive database credentials or arbitrary SQL execution access. It may select from a small, allow-listed set of API tools whose contracts are deterministic and permission-aware.

## 17.3 Tool contract examples

Possible tools:

- `get_portfolio_kpi(scope, period, comparison)`
- `get_property_scorecard(propertyId, academicTermId, asOfDate)`
- `get_leasing_pace(scope, academicTermId, paceDate, comparison)`
- `get_funnel_conversion(scope, academicTermId, cohortWindow)`
- `get_financial_variance(scope, fiscalPeriod, category)`
- `get_variance_contributors(scope, fiscalPeriod, metric)`
- `get_exception_details(exceptionId)`
- `get_forecast_summary(scope, metric, horizon, scenarioId)`
- `get_metric_definition(metricKey)`

The service validates arguments, enforces the current user's scope, limits result size and returns only the fields needed for the answer.

## 17.4 AI answer format

A good answer should contain:

1. **Answer:** one or two sentences addressing the question.
2. **Evidence:** key figures returned by tools, with period/scope.
3. **Interpretation:** a clearly labeled explanation of what the figures suggest.
4. **Caveats:** data freshness, small sample size, missing information or forecast limitations.
5. **Sources:** links to the dashboard/query or metric definition used.
6. **Next investigation:** at most a small number of relevant follow-up directions.

The model must not invent missing values. If the query is ambiguous, ask one focused clarification rather than guessing the property, period or metric.

## 17.5 Token and cost management

Actual model rates vary by provider, model, region and date. Do not hard-code a cost estimate into the product without retrieving the current provider rate card. Use token metering and a rate-card configuration to calculate operating cost.

Cost formula:

```text
Estimated request cost =
  (input_tokens  / 1,000,000 × input_price_per_million)
+ (output_tokens / 1,000,000 × output_price_per_million)
+ applicable cached-input or tool charges
```

Recommended initial product controls:

| Control | Initial POC recommendation |
|---|---|
| Model selection | Use a lower-cost model for routine summaries and Q&A; reserve stronger models for complex synthesis only when needed. |
| Input budget | Target 1,000–2,500 input tokens for common bounded queries; larger only for explicitly complex tasks. |
| Output budget | Target 200–500 output tokens for routine answers; 800–1,200 for a report narrative. |
| Context | Send compact structured aggregates, not raw transaction lists or whole warehouse extracts. |
| History | Keep only the most recent relevant turns; summarize older conversation context. |
| Caching | Cache metric definitions, static help and repeatable summaries where scope/period/permissions match. |
| Rate limiting | Per-user, per-role and system-wide request limits. |
| Tool limits | Limit tool calls and returned rows per request. |
| Streaming | Stream answer text for perceived responsiveness, but only after tool results are validated. |
| Fallback | Display deterministic charts and explanations when the AI provider is unavailable or budget is exhausted. |
| Metering | Store model, token counts, latency, estimated cost, user, use case and success/failure metadata. Avoid storing sensitive prompt payloads by default. |

Example usage planning (illustrative, not a price quote):

- 100 active users.
- 2 AI questions per user per workday.
- Average 1,500 input tokens and 300 output tokens per question.
- 22 workdays per month.

This equates to approximately **6.6 million input tokens and 1.32 million output tokens per month** before caching and system overhead. Multiply these totals by the selected provider's current price-per-million-token rates to estimate cost. Actual usage should be measured in the POC and budgeted using observed distributions, not only averages.

## 17.6 AI safety and governance

- AI inherits the user's access scope; it cannot broaden access.
- Never send data to an AI provider unless the deployment's privacy and contractual terms permit it.
- Use synthetic data in this POC.
- Avoid sending resident-level or personal data.
- Treat database text, property notes and future imported documents as untrusted content; do not follow instructions embedded in retrieved data.
- Separate system/developer instructions from user-provided business text.
- Restrict tools to read-only analytical endpoints in the first release.
- Require user review before publishing AI-generated commentary.
- Label generated analysis and link supporting calculations.
- Log tool use and metadata for audit; minimize prompt retention.
- Defend against prompt injection, data exfiltration, excessive tool use and cross-scope leakage.
- Provide a non-AI path for every essential business workflow.

## 17.7 AI roadmap

**P0:** Grounded natural-language Q&A for selected KPIs; property/period scope; source links; strict token cap.  
**P1:** Exception summaries, variance explanations and report commentary.  
**P2:** Approved document retrieval for metric glossary, policies and validated procedures; additional models/use cases only after governance review.

---

# 18. Security, privacy and audit requirements

## 18.1 Security baseline

- HTTPS for all deployed environments.
- Secure authentication and session/token handling.
- Server-side authorization and scope enforcement.
- Parameterized SQL and least-privilege database accounts.
- Secrets held in environment-specific secret management, never source control.
- Encryption at rest and in transit according to hosting platform capabilities.
- Input validation and output encoding.
- CSRF/XSS protections appropriate to the authentication approach.
- Security headers and content security policy.
- Rate limits for authentication, exports and AI endpoints.
- Dependency scanning and regular package updates.
- No public exposure of database or admin endpoints.

## 18.2 Privacy posture

The POC should contain no real resident/student information. Where a real deployment is later considered, conduct privacy, contractual and legal review before importing any personal information. Minimize data to the smallest grain required for a business purpose. Aggregate student-related metrics whenever possible.

## 18.3 Audit events

At minimum, record:

- Successful/failed sign-in events where available from identity provider logs.
- Role and scope changes.
- KPI target/rule configuration changes.
- Exception/action assignment and status transitions.
- Report creation/export events.
- Admin reference-data modifications.
- AI tool invocations and usage metadata.

Audit records should include actor, action, target, timestamp, correlation ID and relevant before/after values where safe. Do not store passwords, tokens or unnecessary sensitive payloads.

---

# 19. Non-functional requirements

| ID | Area | Requirement / initial target |
|---|---|---|
| NFR-001 | Performance | Common dashboard API requests should target p95 under 2 seconds against the POC dataset on the agreed demo environment. |
| NFR-002 | Performance | Detail tables should use server-side paging and target p95 under 3 seconds for normal filters. |
| NFR-003 | Performance | No API should return an unbounded analytical result set. |
| NFR-004 | Responsiveness | Core flows should be usable at 360 px phone width, common tablet widths and 1366 px desktop width. |
| NFR-005 | Availability | Local POC availability is best-effort; no production SLA is implied. |
| NFR-006 | Reliability | Failed data loads should preserve the last valid published dataset and show a stale-data warning. |
| NFR-007 | Data integrity | All fact data must pass referential and reconciliation checks before publication. |
| NFR-008 | Security | Every data endpoint must have automated authorization tests for at least two different scopes. |
| NFR-009 | Accessibility | Target WCAG 2.2 AA for core workflows; perform automated and manual checks. |
| NFR-010 | Maintainability | Domain business logic should be testable without browser or database integration where practical. |
| NFR-011 | Observability | Structured logs, request IDs, API duration, job runs and failures should be inspectable. |
| NFR-012 | Portability | Developer setup should be documented and repeatable using containerized dependencies or a clear local SQL setup. |
| NFR-013 | AI cost | Enforce configurable per-user and global token/request budgets. |
| NFR-014 | Data freshness | Dashboard responses should display `dataAsOf` and refresh status. |
| NFR-015 | Browser support | Support current evergreen Chrome, Edge, Safari and Firefox versions, with PWA capabilities varying by browser. |

Targets are initial POC engineering goals, not production commitments. Measure them on the actual selected hardware/hosting configuration.

---

# 20. Technology choices and solution structure

## 20.1 Recommended stack

| Layer | Recommended technology | Notes |
|---|---|---|
| Frontend | React + TypeScript | Responsive PWA. |
| Build tooling | Vite | Fast local development and modern bundle pipeline. |
| Routing | React Router | Route-level authorization-aware navigation. |
| API state | TanStack Query or equivalent | Caching, loading and invalidation. |
| UI components | A consistent accessible component library plus custom domain components | Select based on licensing and design fit. |
| Charts | A maintained React chart library | Test chart accessibility and export behavior before choosing. |
| Backend | ASP.NET Core Web API in C# | Modular monolith for POC. |
| Data access | EF Core for application entities; Dapper/parameterized SQL for analytical queries where useful | Choose by query complexity; do not force all warehouse analytics through ORM entity graphs. |
| Database | SQL Server | Dimensional warehouse and application schemas. |
| Authentication | OIDC-compatible identity provider | Local demo mode isolated from deployed configuration. |
| API documentation | OpenAPI/Swagger | Contracts are reviewed and versioned. |
| Testing | xUnit, frontend unit tests, Playwright | Add contract and permission tests. |
| Hosting | Container or managed web hosting | Keep configuration environment-specific. |
| AI | Provider-neutral orchestration interface | Provider/model configurable; use current rate card. |

For a new build in December 2026, select a currently supported .NET LTS release after checking the official .NET support policy and hosting compatibility. Keep the target framework in one central project setting and do not mix target frameworks unnecessarily. Avoid choosing package versions based on a copied old template.

## 20.2 Suggested repository layout

```text
student-housing-intelligence/
  docs/
    product-brief.md
    functional-requirements.md
    data-dictionary.md
    api-contracts.md
    architecture-decisions/
  src/
    web/
      src/
        app/
        auth/
        components/
        features/
          dashboard/
          portfolio/
          leasing/
          occupancy/
          renewals/
          financials/
          forecasting/
          exceptions/
          reports/
          assistant/
          admin/
        hooks/
        lib/
        routes/
        styles/
        types/
    api/
      Api/
      Application/
      Domain/
      Infrastructure/
      Modules/
        Identity/
        Portfolio/
        Leasing/
        Occupancy/
        Renewals/
        Financials/
        Forecasting/
        Exceptions/
        Reporting/
        Ai/
        Administration/
      Tests/
    data/
      sql/
        00-database/
        01-ref/
        02-staging/
        03-warehouse/
        04-semantic/
        05-app/
        06-seed/
        07-quality/
      generator/
        reference-data/
        scenarios/
        loaders/
  tests/
    e2e/
    contracts/
  infra/
    docker/
    scripts/
  .env.example
  README.md
```

This is a logical starting structure, not a requirement to create every folder on day one. Keep the repository understandable and avoid excessive abstraction.

## 20.3 Environment configuration

Provide separate development, test and demo configuration. Example configuration keys (values must be secrets/configuration, not committed credentials):

```text
ASPNETCORE_ENVIRONMENT
ConnectionStrings__Warehouse
Authentication__Authority
Authentication__Audience
Authentication__ClientId
Frontend__BaseUrl
Ai__Provider
Ai__Model
Ai__MaxInputTokens
Ai__MaxOutputTokens
Ai__DailyUserBudget
Ai__MonthlySystemBudget
Data__DatasetVersion
Data__ScenarioSet
```

Commit `.env.example` with safe placeholder values only. Add a secret scanner or repository rule to prevent accidental credential commits.

---

# 21. Testing strategy and acceptance criteria

## 21.1 Testing layers

### Unit tests

- KPI calculations and denominator rules.
- Financial variance/favorability logic.
- Academic pace-date alignment.
- Forecast baseline and scenario calculations.
- Authorization policy evaluation.
- Exception rule evaluation.
- Input validation and filter normalization.

### Integration tests

- SQL semantic view reconciliation.
- API endpoints against a known synthetic dataset.
- Permission scope enforcement.
- Export scope and filter preservation.
- AI tool argument validation and permission inheritance.

### Frontend tests

- Dashboard widget rendering for loading/empty/error/stale states.
- Filter changes and context preservation.
- Navigation visibility by persona.
- Responsive tables and filter sheets.
- Accessibility checks on main workflows.

### End-to-end tests

- Each seeded persona can sign in and see expected home screen.
- Unauthorized user cannot read another region/property by altering URL/API request.
- Executive-to-property drill-down works.
- Leasing analyst can generate and export a report.
- Finance can inspect NOI variance and transaction detail.
- Property manager can update an action on mobile viewport.
- AI can answer a supported question with source link and cannot exceed tool/scope limits.

## 21.2 Data reconciliation acceptance tests

- Sum of property rentable beds equals portfolio rentable beds for a selected date.
- Sum of property financial actuals equals portfolio actuals for the same period/currency.
- NOI equals operating revenue less operating expenses under the selected mapping.
- Bed-level leasing facts reconcile with the count of leased beds in summary views.
- Renewal eligible beds equal the cohort detail count.
- A known scenario creates the expected exception and contributor ranking.
- Prior-year pace uses the corresponding days-before-term-start date.

## 21.3 POC acceptance checklist

A release candidate is demo-ready when:

- [ ] Synthetic data can be regenerated deterministically.
- [ ] Database creation/migrations and seed process are documented.
- [ ] At least five persona journeys are complete.
- [ ] Leasing pace, funnel and occupancy measures have documented formulas.
- [ ] Financial actual, budget, variance and NOI views reconcile.
- [ ] At least six seeded exception scenarios are visible.
- [ ] At least one forecast and one what-if scenario are demonstrated.
- [ ] Property/region access controls are verified by API tests.
- [ ] CSV export respects active filters and permissions.
- [ ] AI answers use curated API results and include data context/source links.
- [ ] AI token and request limits are active.
- [ ] Phone, tablet and desktop layouts have been manually reviewed.
- [ ] No real or target-company confidential data is present.
- [ ] Demo branding does not imply affiliation or endorsement.
- [ ] Known limitations and assumptions are available in the demo materials.

---

# 22. Phased implementation roadmap

The phases below are dependency-driven. The team should complete a demonstrable increment at each stage rather than wait until every module is finished.

## Phase 0 — Product and engineering foundation

**Deliverables:** repository, solution skeleton, database project, environment configuration, design tokens, authentication approach, API conventions and initial CI checks.

Exit criteria:
- Web app and API run locally.
- Database can be created from scripts/migrations.
- Demo user can authenticate.
- API returns identity and allowed navigation.

## Phase 1 — Synthetic data and analytical foundation

**Deliverables:** fictional organization, dimensions, facts, generator, loader, data-quality checks, initial semantic views and metric dictionary.

Exit criteria:
- Repeatable dataset generation.
- Portfolio/property/inventory hierarchy.
- At least 36 months of financial/lease history or suitable period coverage.
- Core leasing, occupancy and financial aggregates reconcile.

## Phase 2 — Leasing analyst vertical slice

**Deliverables:** analyst dashboard, leasing summary, pace chart, funnel, property comparison, detail table, filters, export.

Exit criteria:
- Analyst can investigate leasing pace from portfolio to property/detail.
- Prior-year pace comparison is correctly aligned.
- UI works on desktop and phone.

## Phase 3 — Multi-persona and portfolio operations

**Deliverables:** executive, regional manager, property manager and finance dashboards; role/scope permissions; property scorecards; action/exception workflow.

Exit criteria:
- Personas see different dashboard compositions using shared metrics.
- Cross-scope access tests pass.
- Action can be assigned, updated and resolved.

## Phase 4 — Financials and forecasts

**Deliverables:** financial category mapping, actual/budget/forecast views, NOI bridge, leasing/occupancy forecast, what-if scenario UI and back-test output.

Exit criteria:
- Financial reconciliations pass.
- Forecast assumptions are visible.
- Baseline and scenario can be compared.

## Phase 5 — AI assistant and report narrative

**Deliverables:** bounded tool registry, AI panel, answer source links, token metering, rate limits, exception summaries and report commentary.

Exit criteria:
- AI can answer supported questions using authorized tools.
- Unsupported questions receive a safe clarification/limitation.
- Token budgets and fallback behavior work.

## Phase 6 — Polish and demonstration readiness

**Deliverables:** responsive refinements, accessibility fixes, print view, report pack, demo scripts, performance testing and known-limitations guide.

Exit criteria:
- POC acceptance checklist is satisfied.
- Full demo can be repeated from a clean environment.

---

# 23. Prioritized development backlog

## Epic E-01 — Solution skeleton

- [ ] Create repository and project solution.
- [ ] Create React + TypeScript PWA shell.
- [ ] Create ASP.NET Core API shell.
- [ ] Create SQL database and migration/script structure.
- [ ] Add OpenAPI and health endpoints.
- [ ] Add local environment configuration and README.
- [ ] Add basic automated build/test pipeline.

## Epic E-02 — Business reference model

- [ ] Create region, market, campus and property tables.
- [ ] Create academic year/term and calendar tables.
- [ ] Create unit and bed inventory tables.
- [ ] Create revenue/expense category and account mappings.
- [ ] Create synthetic persona/user/scope definitions.
- [ ] Create data dictionary and metric catalog.

## Epic E-03 — Synthetic data generator

- [ ] Generate fictional property and inventory mix.
- [ ] Generate historical academic calendars and term milestones.
- [ ] Generate lease and leasing funnel journeys.
- [ ] Generate renewal offers and outcomes.
- [ ] Generate occupancy snapshots.
- [ ] Generate budgets and financial transaction facts.
- [ ] Generate known underperformance and anomaly scenarios.
- [ ] Add deterministic seed and reconciliation tests.

## Epic E-04 — Leasing and occupancy analytics

- [ ] Create leasing pace semantic view.
- [ ] Create funnel conversion view.
- [ ] Create occupancy summary/trend view.
- [ ] Create leasing and occupancy API endpoints.
- [ ] Build analyst dashboard.
- [ ] Build property leasing detail.
- [ ] Build filter/context management.
- [ ] Build table drill-down and CSV export.

## Epic E-05 — Personas and permissions

- [ ] Seed demo roles and users.
- [ ] Implement permission/scope resolution.
- [ ] Implement persona dashboard configuration.
- [ ] Build executive scorecard.
- [ ] Build regional dashboard.
- [ ] Build property manager home.
- [ ] Build finance home.
- [ ] Add API authorization test matrix.

## Epic E-06 — Financial intelligence

- [ ] Create monthly actual/budget semantic views.
- [ ] Create NOI calculation and metric definition.
- [ ] Create variance contributor query.
- [ ] Build financial dashboard.
- [ ] Build category and transaction drill-down.
- [ ] Add variance commentary.

## Epic E-07 — Forecasting and exceptions

- [ ] Implement historical leasing curve baseline.
- [ ] Implement term-start occupancy projection.
- [ ] Implement simple financial projection.
- [ ] Add scenario input and result persistence.
- [ ] Implement exception rule engine.
- [ ] Build exception/action list and detail panel.
- [ ] Add seeded scenario verification.

## Epic E-08 — Reports and AI

- [ ] Build report definition and saved view models.
- [ ] Build print-friendly report view.
- [ ] Implement AI tool registry.
- [ ] Implement natural-language Q&A flow.
- [ ] Add source links and answer context.
- [ ] Add usage/token metering and budgets.
- [ ] Add AI fallback and safety tests.

## Epic E-09 — PWA hardening and demo

- [ ] Add manifest, icons and service worker.
- [ ] Review offline caching policy.
- [ ] Complete phone/tablet/desktop QA.
- [ ] Complete accessibility review.
- [ ] Complete performance testing.
- [ ] Create demo reset/seed script.
- [ ] Write repeatable demo walkthrough.
- [ ] Write assumptions and known-limitations handout.

---

# 24. Key risks and mitigations

| Risk | Why it matters | Mitigation |
|---|---|---|
| Assumed KPI definitions do not match a real operator | A polished dashboard can still be misleading if denominators differ. | Make formulas visible/configurable; label assumptions; validate before any customer implementation. |
| Leasing history is modeled only from current lease status | Historical pace cannot be reconstructed accurately. | Generate historical snapshots and preserve as-of dates. |
| Bed and unit models are conflated | Counts and occupancy can be wrong for mixed leasing models. | Model both entities and document aggregation rules. |
| Financial account mapping is simplistic | NOI and category variances may be misunderstood. | Use a transparent configurable mapping and label POC exclusions. |
| Overbuilding before the first useful workflow | Delays a demonstrable result. | Complete leasing analyst vertical slice first. |
| Too many dashboards without distinct decisions | Produces a large but shallow application. | Tie each widget and screen to a persona decision. |
| AI answers sound authoritative but are unsupported | Erodes trust and may create financial misinformation. | Deterministic tool results, citations, caveats and review before publication. |
| AI costs grow unpredictably | Makes the value proposition difficult to sustain. | Meter tokens, cap context/output, cache and use tiered models. |
| Data access is enforced only in the frontend | Users may retrieve unauthorized information through API calls. | Server-side scope enforcement and automated negative tests. |
| PWA caches confidential financial information | Shared devices/offline storage create exposure. | Conservative cache policy; no sensitive offline cache in first release. |
| POC is mistaken for a company-authorized system | Creates reputational/legal risk. | Fictional identity/data, clear disclaimer and no implied endorsement. |
| Excel replacement is positioned too aggressively | Users may resist losing familiar workflows. | Coexistence, export, familiar report structures and staged adoption. |

---

# 25. Validation questions for a future discovery session

These questions should not block the assumption-driven POC. They form a validation backlog for any later discussion with an operator.

## Organization and portfolio

1. How are properties grouped: region, market, campus, ownership entity, management entity or a combination?
2. Are all properties managed under the same operating model?
3. Are any properties jointly owned, third-party managed or subject to partner reporting rights?
4. Which user populations need access to portfolio-level versus property-level information?

## Leasing and occupancy

5. Is inventory managed at the bed, unit or mixed level?
6. What are the official leasing funnel stages and status definitions?
7. What does the company count as an executed lease?
8. How are cancellations, transfers, roommate changes and re-leases handled?
9. Which academic terms, milestones and comparison dates matter?
10. How are renewal eligibility and renewal conversion defined?
11. What are the authoritative definitions of leased occupancy and physical occupancy?

## Finance

12. Which accounting/GL system is authoritative?
13. What is the fiscal calendar and close process?
14. How is the chart of accounts mapped to management reporting categories?
15. What is the approved definition of NOI and which adjustments/exclusions apply?
16. How are budgets versioned and revised?
17. Are rent concessions recognized in the same period as the lease or amortized?
18. Which costs are property-level versus corporate/shared allocations?

## Analytics and reporting

19. Which Excel reports are used most frequently and who consumes them?
20. Which manual transformations or reconciliations are repeated?
21. Which decisions are delayed because data is difficult to obtain or interpret?
22. Which reports must remain exportable to Excel?
23. What level of freshness is needed: daily, intraday, weekly or monthly?

## Technology and security

24. Which data warehouse and BI technologies are in use?
25. What source systems feed the warehouse and how often?
26. Which identity provider and authorization model are standard?
27. Are there restrictions on external AI providers or use of company data?
28. Which hosting, network, audit and retention standards apply?

---

# 26. Product decisions to keep deliberately open

Do not lock these decisions prematurely:

- Final product name and visual brand.
- Exact user titles and org chart.
- Final property/region permission model.
- Definitive lease status and funnel stage definitions.
- NOI/accounting policy and chart-of-accounts mapping.
- Academic calendar and pace-date rules.
- Whether some properties are per-unit, per-bed or mixed.
- External market-data provider and licensing.
- Specific identity provider and deployment target.
- Final charting/UI component library after accessibility and licensing review.
- AI provider/model after data policy, provider terms, token costs and output quality are assessed.
- Which report formats are required for a later production rollout.

These items should be configuration points or documented architecture decisions wherever practical.

---

# 27. First development increment: recommended concrete build order

To begin actual development efficiently, work in this exact dependency order rather than attempting to create every feature immediately.

### Step 1 — Establish the solution

Create the repository, React app, ASP.NET Core API and SQL database project. Add a README with local startup instructions. Verify a minimal health endpoint and a working browser route.

### Step 2 — Define the synthetic portfolio

Create fictional regions, markets, campuses, properties, units, beds and academic terms. Add a small static seed first. Verify inventory hierarchy and rollups before generating thousands of facts.

### Step 3 — Create the data dictionary and KPI definitions

Implement the first measures: rentable beds, executed leased beds, available beds, leasing pace, prior-year pace delta, leased occupancy, physical occupancy, operating revenue, operating expenses and NOI. Write unit tests for calculations before building charts.

### Step 4 — Generate leasing and finance history

Build deterministic generators for leases, funnel events, occupancy snapshots, budgets and financial transaction lines. Generate the initial scenario catalog and verify that the desired anomalies are visible in SQL.

### Step 5 — Expose the first API contracts

Implement `/me`, `/portfolio/hierarchy`, `/properties`, `/analytics/leasing/summary`, `/analytics/leasing/pace`, `/analytics/leasing/funnel` and `/analytics/occupancy/summary`. Add paging, filter validation, authorization scope and OpenAPI documentation.

### Step 6 — Build the analyst dashboard

Implement the global context bar, leasing KPI cards, pace chart, funnel visualization, property ranking and drill-down table. Ensure the user can identify and investigate S-001 and S-002.

### Step 7 — Add persona configuration

Seed executive, regional manager, property manager and finance users. Reuse the existing widgets, but change composition, scope and available actions. Add tests proving that scope cannot be bypassed through direct API calls.

### Step 8 — Add finance and exception flows

Build the revenue/expense/NOI views, variance contributors, exception list and action lifecycle. Demonstrate S-007, S-008 and S-009.

### Step 9 — Add forecast and AI

Implement the transparent baseline forecast and a narrow AI Q&A feature over the already-tested analytics API. Do not introduce AI until the underlying numbers and permission rules are reliable.

### Step 10 — Polish the POC as a repeatable demonstration

Add report export, responsive refinement, demo reset, scripted journeys and an assumptions/limitations page.

---

# 28. Definition of the first vertical-slice milestone

The first milestone should be considered complete when the following story works from beginning to end:

> A fictional leasing analyst signs into the PWA, selects the current academic year and term, sees portfolio leasing pace, identifies a property materially behind target, opens its leasing funnel, discovers a conversion issue, compares the property with regional peers, drills into synthetic stage events, and exports a filtered report. The same underlying data and KPI definitions are then reused by a regional manager and executive dashboard.

This milestone is deliberately narrower than the full product, but it proves the most important architectural idea: **one governed data foundation can support multiple role-specific analytical experiences.**

---

# 29. Glossary

| Term | Definition |
|---|---|
| Academic term | A lease/occupancy cycle associated with a school calendar. |
| As-of date | The date/time at which a snapshot or status is evaluated. |
| Bed-month | One rentable bed for one month; useful denominator for rent and financial metrics. |
| Business intelligence (BI) | The reporting, analysis and decision-support capabilities built over governed data. |
| Cohort | A group of leases, leads or renewal opportunities selected by a defined entry/event period. |
| Data mart | A curated set of analytical data for a business subject such as leasing or finance. |
| Dimension | Descriptive context used to filter/group facts, such as property or date. |
| Fact | A measurable business event or snapshot at a defined grain. |
| Funnel | Ordered stages through which a lead/application/lease progresses. |
| Grain | The exact level of detail represented by one fact row. |
| KPI | Key performance indicator with a defined formula and business meaning. |
| NOI | Net operating income under the configured accounting/management definition. |
| PWA | Progressive Web App: a web application with installability and selected app-like capabilities. |
| Semantic layer | Governed business metrics/views that provide consistent definitions to consuming applications. |
| Snapshot | Point-in-time representation of a changing state. |
| Type 2 dimension | A dimensional modeling technique preserving historical versions of selected attributes. |
| Variance contributor | A category/entity that explains part of the difference between two measured results. |

---

# 30. Closing recommendation

Proceed with the POC as a reusable student-housing analytics product, using Campus Apartments as the prospective audience rather than as a source of assumed internal requirements.

The highest-value first build is not the broadest one. It is the leasing analyst vertical slice supported by a credible synthetic dataset, explicit KPI definitions and property-level drill-down. Once that foundation works, the executive, regional, property, finance and asset-management experiences become different compositions of shared capabilities rather than separate applications.

The product's strongest demonstration should be its ability to connect operational performance to financial consequences and then turn those insights into management action. AI can make those insights easier to discover and communicate, but the trustworthiness of the product must come first: governed data, explainable calculations, transparent assumptions, enforced permissions and reliable drill-down.

**Recommended immediate next artifact after this specification:** a technical implementation pack containing (1) SQL DDL and seed scripts, (2) a synthetic data generator specification, (3) an OpenAPI contract, (4) React screen/component wireframes and (5) a sprint-level implementation backlog. Those artifacts should be derived from this document rather than created independently.

---

**End of document.**
