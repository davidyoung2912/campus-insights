# Campus Apartments Enterprise PWA
## Canonical Synthetic Enterprise & Scenario Catalogue

**Document ID:** CA-EIP-SYN-001  
**Version:** 1.0 — Fictional development dataset baseline  
**Prepared:** December 6, 2026  
**Status:** Synthetic only; not a representation of Campus Apartments' properties, employees, financials or operating performance  
**Companions:** CA-EIP-BIM-001 (Business Information Model & Analytical Specification); CA-EIP-KPI-001 (KPI & Financial Calculation Dictionary)

---

## Purpose and critical disclaimer

This document defines one coherent fictional student-housing enterprise to serve as the canonical data model and demonstration environment for the proposed PWA. It supplies fictional regions, markets, university names, properties, rentable bed counts, ownership/management patterns, academic calendars, financial assumptions, historical data volumes, engineered anomalies and demonstration storylines.

The synthetic company, all property/campus/vendor/person references, all counts and all financial values in this document are invented for software development. They are not Campus Apartments data, do not describe its portfolio and must not be used as market benchmarks, valuation assumptions or business claims. The product may be demonstrated as a **student-housing operating-intelligence concept** to a prospective audience, but the synthetic company must remain clearly labeled as fictional.

No real resident, applicant, employee, vendor or investor personal data should be used. Synthetic identities must be opaque and generated. Avoid generating realistic sensitive attributes or storing personally identifying data where the application only needs aggregated metrics.

---

# 1. Synthetic company profile

## 1.1 Fictional organization

**Company name:** Northstar Student Living (NSL)  
**Industry:** Student housing ownership, development and property operations  
**Corporate model:** Fictional vertically integrated operator with a mix of managed assets, JV/ownership interests, university partnerships, third-party management assignments and development projects.  
**Portfolio:** 16 properties across four operating regions and nine fictional universities/campuses.  
**Rentable inventory:** 11,000 beds at the baseline portfolio snapshot.  
**Data currency:** USD for the initial synthetic environment.  
**Baseline model date:** December 1, 2026.  
**Historical horizon:** Academic years 2023–24, 2024–25 and 2025–26, plus partial/current 2026–27 and forward 2027–28 leasing / forecast views.  
**Primary product use:** Exercise the full 16-persona product vision using coherent leasing, inventory, finance and operations data.

## 1.2 Portfolio design objectives

The data must be sufficiently varied to test:

- Bed-by-bed and whole-unit leasing.
- Garden-style, mid-rise, high-rise, mixed-use, university partnership and scattered-site archetypes.
- Stabilized, lease-up, renovation and development-phase properties.
- Different ownership, legal entity and management relationships.
- More than one academic-calendar pattern.
- Regional and market comparisons without assuming properties are identical.
- Leasing and renewal seasonality.
- Financial performance where high occupancy does not necessarily mean strong NOI.
- Property operations, work-order and turn readiness relationships.
- External partner reporting with restricted KPI scope.
- Forecast versions, budgets and underwriting assumptions.
- Data quality conditions such as stale, late, incomplete, unmapped and conflicting source records.

## 1.3 Synthetic organization model

Recommended fictional corporate/operating hierarchy:

```text
Northstar Student Living (fictional parent)
  ├── Corporate Operations
  ├── Corporate Finance & FP&A
  ├── Leasing & Marketing
  ├── Asset / Investment Management
  ├── Development & Capital Projects
  ├── Facilities & Procurement
  ├── University Partnerships
  ├── Data & Technology
  └── Regional Operations
        ├── East Region
        ├── Central Region
        ├── South Region
        └── West Region
```

This is a demo organization only. It is designed to exercise persona and scope controls, not to imitate any real company's organization chart.

---

# 2. Canonical portfolio and property inventory

## 2.1 Portfolio summary

| Region | Properties | Rentable beds | Fictional market theme |
|---|---:|---:|---|
| East | 4 | 2,760 | Mature university towns and an urban campus market |
| Central | 4 | 2,820 | Large research campuses and a P3 housing cluster |
| South | 4 | 2,460 | Warm-weather markets with summer demand variation |
| West | 4 | 2,960 | Larger public universities and mixed growth / new-supply conditions |
| **Total** | **16** | **11,000** | Four operating regions |

## 2.2 Fictional universities and campuses

| University ID | Fictional university | Campus / market | Region | Calendar profile |
|---|---|---|---|---|
| UNI-E01 | Eastbridge University | Eastbridge Main Campus | East | Fall/Spring with summer term |
| UNI-E02 | River City Institute of Technology | River City Campus | East | Fall/Spring, early August move-in |
| UNI-C01 | North Valley University | North Valley Main | Central | Fall/Spring, standard semester |
| UNI-C02 | Redwood College | Cedar Ridge Campus | Central | Fall/Spring with January winter intake |
| UNI-C03 | Lakeview Polytechnic | Lakeview Campus | Central | Quarter system, staggered lease cycle |
| UNI-S01 | Metro State University | Central City Campus | South | Fall/Spring with summer school demand |
| UNI-S02 | Coastal Polytechnic | Bayport Campus | South | Fall/Spring, coastal seasonal demand |
| UNI-W01 | Western Plains University | Grand Mesa Main | West | Fall/Spring, early move-in |
| UNI-W02 | Grand Mesa University | Westbridge Campus | West | Quarter system / rolling program dates |

The baseline deliberately defines nine fictional university identities/campuses to exercise multi-campus relationships. If a smaller demo dataset is preferred, UNI-C03 can be represented as an additional campus under UNI-C01 without altering property records.

## 2.3 Property catalogue

All properties and campuses are fictional. Bed counts sum to exactly 11,000.

| Property ID | Fictional property | Region | Market / campus served | Beds | Archetype | Operating profile | Ownership / management pattern |
|---|---|---|---|---:|---|---|---|
| E-001 | Harborstone Flats | East | Eastbridge / Eastbridge Main | 720 | Mid-rise, mixed-use | Stabilized | NSL-managed, single-asset LLC |
| E-002 | Maple Row | East | Eastbridge / Eastbridge Main | 640 | Garden-style, bed leases | Stabilized | Third-party ownership, NSL management |
| E-003 | Cedar Commons | East | River City / River City Institute | 580 | University-adjacent, mixed lease types | Stabilized, partnership reporting | University-related JV, NSL management |
| E-004 | Foundry Lofts | East | River City / River City Institute | 820 | Urban high-rise | Recent delivery / lease-up transition | NSL investment vehicle, dedicated property entity |
| C-001 | Juniper Hall | Central | North Valley / North Valley Main | 510 | On-campus residence | Stabilized P3 | P3 partnership asset, restricted partner reporting |
| C-002 | Northgate Residences | Central | North Valley / North Valley Main | 760 | Garden / mid-rise mix | Stabilized | Third-party ownership, NSL management |
| C-003 | Riverbend Student Village | Central | Cedar Ridge / Redwood College | 900 | Multi-building student village | Stabilized, significant maintenance volume | Joint venture / third-party management agreement |
| C-004 | Summit Commons | Central | Lakeview / Lakeview Polytechnic | 650 | Mid-rise, phased expansion | New phase in lease-up | Development affiliate transitioning to operations |
| S-001 | Parkline at Central | South | Metro State / Central City | 480 | Urban mid-rise | Stabilized | NSL-owned operating entity |
| S-002 | Pioneer Court | South | Metro State / Central City | 690 | Garden-style, bed leases | Stabilized, renewal challenge | Third-party owner, NSL management |
| S-003 | Lakeside Exchange | South | Bayport / Coastal Polytechnic | 730 | Mixed-use, waterfront market | Stabilized, high seasonal utility exposure | JV ownership, NSL management |
| S-004 | Copperfield House | South | Bayport / Coastal Polytechnic | 560 | Mid-rise | Phased renovation | NSL-owned, renovation project active |
| W-001 | Oak Terrace | West | Grand Mesa / Western Plains | 610 | Garden-style | Stabilized | NSL-managed, single-asset LLC |
| W-002 | Union Yard | West | Westbridge / Grand Mesa University | 850 | Mixed-use, urban | Stabilized, expense pressure | Fund-owned asset, NSL management |
| W-003 | Southbank Landing | West | Grand Mesa / Western Plains | 740 | New mixed-use development | Lease-up / stabilization | Development JV / university coordination |
| W-004 | Westfield Commons | West | Grand Mesa / Western Plains | 760 | Garden / mid-rise mix | Stabilized, leasing conversion issue | Third-party ownership, NSL management |
| **Total** |  |  |  | **11,000** |  |  |  |

## 2.4 Property archetype distribution

The synthetic generator should vary:

- Bed-by-bed leases vs whole-unit / multi-bed leases.
- Single-building vs multi-building layouts.
- Shared/common-area costs vs separately metered utilities.
- Properties with and without a university partnership.
- Stabilized vs lease-up vs renovation / offline inventory.
- Properties with a primary campus and multiple secondary demand sources.
- Property age / renovation status and resulting maintenance profiles.
- Lease lengths, academic term structures and move-in windows.

## 2.5 Inventory composition

Baseline inventory is 11,000 beds. An illustrative distribution for generation:

| Property inventory category | Beds | Share |
|---|---:|---:|
| Bed-by-bed rentable inventory | 7,150 | 65.0% |
| Unit-leased / allocated inventory expressed in bed-equivalent capacity | 2,750 | 25.0% |
| Mixed or flex inventory requiring allocation rules | 1,100 | 10.0% |
| **Total bed-equivalent capacity** | **11,000** | **100.0%** |

This is an analytical modeling split, not a claim that 10% of real assets have a particular lease type. A unit-level lease remains one agreement even if bed-equivalent capacity is used for occupancy and rent allocation.

### 2.5.1 Unit and bed generation rules

- Each property contains one or more buildings; building count depends on archetype.
- Each building contains units; each unit references a floor plan.
- Each unit has a capacity / bed count.
- Individual bed records are created only where independent allocation is useful or supported.
- Some studio / one-bedroom units may have one rentable allocation; multi-bedroom suites may have two to four.
- Total unit capacity / bed-equivalent capacity must reconcile to property bed capacity.
- Offline / model / staff / non-rentable units are explicitly identified and excluded from rentable inventory under the selected policy.

---

# 3. Academic calendar and temporal assumptions

## 3.1 Academic cycle profiles

Generate at least three calendar profiles:

| Profile | Pattern | Use |
|---|---|---|
| A — Standard semester | Fall term begins mid/late August; spring begins January; summer term optional | Main leasing pace and renewal cohort testing |
| B — Early move-in | Fall move-in / classes begin earlier than standard calendar | Test property-specific local dates and pace matching |
| C — Quarter / rolling | Multiple quarter starts or program-specific rolling cohorts | Test multiple term starts, non-uniform availability and reporting |

Actual dates should be fictional and versioned. Each campus may have its own calendar. Do not hard-code “one academic year = August to May” across the enterprise.

## 3.2 Synthetic academic calendar coverage

Create calendar data for:

- AY 2023–24: historical baseline.
- AY 2024–25: historical comparison.
- AY 2025–26: most recent complete historical cycle.
- AY 2026–27: current / partial cycle as of December 1, 2026.
- AY 2027–28: future leasing, renewal and forecast horizon.

Each academic term includes start/end dates, move-in/move-out dates, class dates (if used), renewal milestones, leasing pace milestones and the campus calendar version.

## 3.3 Standard pace-day snapshots

Create derived pace-day keys at a minimum of:

- 365 days before term start.
- 270 days before term start.
- 180 days before term start.
- 120 days before term start.
- 90 days before term start.
- 60 days before term start.
- 30 days before term start.
- 14 days before term start.
- Term start.

Also retain weekly / daily underlying snapshots where generated. If a campus term does not have a data point at a standard milestone, interpolate only if clearly marked as interpolation; otherwise return missing / N/A.

---

# 4. Synthetic operating and financial assumptions

## 4.1 Portfolio-level illustrative baseline

The following figures are intentionally fictional and exist to support coherent demos and test cases.

| Measure | Illustrative value | Basis / note |
|---|---:|---|
| Rentable bed-equivalent inventory | 11,000 | Synthetic baseline |
| Current physical occupancy | 94.2% | Snapshot example, not a forecast |
| Current physically occupied beds (equivalent) | 10,362 | 11,000 × 94.2%, rounded to whole bed-equivalents for demo |
| Future fall-term preleasing at selected early milestone | 38.0% | 2027–28 illustrative snapshot; compare at same pace-day |
| Average monthly contractual rent / bed | $1,020 | Synthetic blended assumption; actual rents vary by property and term |
| Average lease term used for simple annualized example | 10 months | Lease-term mix varies; do not assume every lease is ten months |
| Gross scheduled rent for example annual cohort | $112.2M | 11,000 × $1,020 × 10; simple illustrative gross schedule before concessions/adjustments |
| Scheduled concessions | $2.4M | Synthetic example |
| Other operating revenue | $4.8M | Synthetic example |
| Management-basis operating revenue | $114.6M | $112.2M - $2.4M + $4.8M; illustrative bridge only |
| Operating expenses | $68.4M | Synthetic example, subject to account mapping |
| Illustrative NOI | $46.2M | $114.6M - $68.4M; not a GAAP / company-approved NOI definition |
| Budget operating revenue | $115.8M | Synthetic approved budget version |
| Budget operating expenses | $67.8M | Synthetic approved budget version |
| Budget NOI | $48.0M | Synthetic budget basis |
| Actual NOI variance to budget | -$1.8M | Illustrative unfavorable variance |

The above totals are intentionally simple and should be treated as a seed scenario, not as a statement of accounting practice. The synthetic financial generator should calculate detail from transactions and map those transactions to the above control totals. If the generated transactions do not reconcile, the dataset should fail validation rather than adjusting displayed summary figures independently.

## 4.2 Property-level variation

Each property should have independent assumptions for:

- Rent by floor plan / bed / term and concession structure.
- Rentable inventory and offline inventory.
- Market demand and seasonality.
- Lead source mix and conversion rates.
- Leasing target and pace curve.
- Renewal eligibility and retention.
- Move-in / move-out profile.
- Operating revenue mix.
- Expense mix: payroll, repairs, utilities, insurance, taxes, contracts, marketing, management fees and other categories.
- Maintenance volume and response profile.
- Unit turn cost / duration.
- Capital project spend and milestones.
- Ownership share and management relationship.

Values should not be identical across properties. Variation is essential for peer benchmarking and meaningful diagnosis.

## 4.3 Financial scenario versions

Generate distinct versions:

- **FY2025 Actual (closed):** historical financial baseline.
- **FY2026 Budget v1 (approved):** original approved budget.
- **FY2026 Forecast v1:** early-year forecast.
- **FY2026 Forecast v2:** mid-year reforecast.
- **FY2026 Actual (provisional / closed by dataset scenario):** actual transaction set.
- **FY2027 Budget v1 (approved):** next-year budget.
- **FY2027 Forecast v1:** initial forward forecast.
- **Downside / Base / Upside Scenarios:** hypothetical assumptions with immutable scenario identifiers.

Never overwrite a forecast version. A later forecast may supersede an earlier one, but both remain available for forecast-accuracy evaluation.

---

# 5. Deterministic data-generation specification

## 5.1 General principles

- Fixed random seed and explicit generator version.
- Deterministic IDs or stable synthetic key generation.
- Reference data generated before facts.
- Facts generated in dependency order.
- All source-style records carry source system, source record ID, ingestion batch ID and source event timestamp.
- Synthetic data includes both positive and negative cases.
- Re-running the same generator version, seed and parameters produces identical business facts.
- Changing generator version or seed is recorded in metadata and does not silently alter an existing demo dataset.

## 5.2 Suggested synthetic source feeds

| Synthetic source label | Intended data domains | Purpose |
|---|---|---|
| `SYN-PMS` | Property, unit, bed, inventory status, move-in/out, work-order links | Simulate property management source |
| `SYN-CRM` | Leads, tours, applications, funnel stages, campaign attribution | Simulate leasing CRM |
| `SYN-LEASE` | Lease agreement, lease allocation, rent schedule, concessions, renewal | Simulate lease administration source |
| `SYN-GL` | Account, financial transaction, account balance, period close | Simulate accounting/GL |
| `SYN-PLAN` | Budget and forecast versions / lines | Simulate FP&A planning |
| `SYN-MAINT` | Work orders, turns, inspections, preventive maintenance | Simulate facilities system |
| `SYN-AP` | Vendors, purchase orders, invoices, commitments | Simulate procurement/AP |
| `SYN-MKT` | Campaign, channel, spend, source attribution | Simulate marketing platforms |
| `SYN-PROJECT` | Development project, milestone, capex, change order | Simulate project management |
| `SYN-PARTNER` | University agreements, obligations, partner reporting | Simulate P3/partner records |
| `SYN-MARKET` | Public / licensed-style market indicators | Simulate external market feed; clearly synthetic |

These labels must not be mistaken for actual vendor products.

## 5.3 Suggested dataset volumes

Volumes below are recommended development targets, not mandatory minimums. They should be adjusted to performance-test needs.

| Dataset | Suggested volume / grain | Coverage |
|---|---|---|
| Properties | 16 properties | Full synthetic portfolio |
| Buildings | 35–55 | Varies by archetype |
| Units | 4,000–5,500 | Multi-bedroom / studio mix |
| Bed-equivalent inventory | 11,000 | Reconciles to portfolio baseline |
| Academic terms | 5 academic years × 2–4 terms | Historical and forward |
| Prospects | 30,000–45,000 pseudonymous identities | Multiple properties / channels / terms |
| Lead events | 65,000–90,000 | Repeat engagement and deduplication tests |
| Tour events | 15,000–25,000 | Completed, no-show, cancelled and virtual |
| Applications | 14,000–22,000 | Multiple stages and outcomes |
| Lease agreements | 20,000–30,000 over historical horizon | Includes renewal / transfer / cancellation |
| Lease-bed allocations | 30,000–45,000 intervals | Supports bed-level leasing and multi-bed lease agreement tests |
| Inventory snapshots | Weekly by inventory item plus selected daily periods | Historical pace and availability |
| Occupancy events | 25,000–40,000 | Move-ins, move-outs and corrections |
| GL transaction lines | 150,000–300,000 | 3+ years, multiple accounts and properties |
| Budget / forecast lines | 25,000–60,000 | Monthly, property/account and versions |
| Work-order events | 40,000–80,000 | Multiple categories, priorities, lifecycle transitions |
| Unit turns | 8,000–15,000 | Normal and extended turns |
| Vendor / PO / invoice lines | 5,000–15,000 | Spend control / matching |
| Marketing spend lines | 1,500–4,000 | Campaign/channel/property/month |
| Project milestones / capex lines | 500–2,000 | Development and capital exercises |
| Exceptions / actions | 2,000–5,000 | Generated from data and scripted scenarios |

## 5.4 Reference / dimension generation order

1. Currency and calendar reference.
2. Corporate organizations and organization units.
3. Regions, markets, universities and campuses.
4. Portfolios, ownership entities, ownership vehicles, legal entities and management organizations.
5. Properties and effective-dated relationships.
6. Buildings, floor plans, units, rooms and beds.
7. Academic calendars, years, terms and milestones.
8. Accounts, revenue/expense categories and mapping versions.
9. Vendors, marketing channels, lease types, status definitions and project categories.
10. Synthetic user, role and scope assignments.

## 5.5 Fact generation order

1. Inventory baseline and status history.
2. Campaigns, lead sources, prospect identities and lead events.
3. Tours and application-stage events.
4. Lease agreements, lease-bed allocations, lease events and charges/concessions.
5. Renewal cohorts, offers and outcomes.
6. Move-in/move-out and occupancy events / snapshots.
7. Work orders, inspections, turns and utility consumption.
8. GL transactions, AR snapshots, cash applications and account allocations.
9. Budget and forecast versions/lines.
10. Vendors, purchase orders, invoice and commitment facts.
11. Capital/development projects, milestones and spend.
12. University partnership agreements, obligations and partner reports.
13. Market indicators.
14. KPI snapshots, exceptions, actions and scenario annotations.

---

# 6. Scenario catalogue: required business stories

The product should not demonstrate only a uniformly healthy portfolio. A credible operating-intelligence platform must identify different types of problems, expose the drivers and show a path to a responsible action. Every scenario must have a known expected result and regression test.

## SCN-001 — Strong demand, weak application conversion

- **Property:** W-004 Westfield Commons.
- **Pattern:** Lead volume is materially above its matched historical pace, but submitted application and executed lease conversion decline.
- **Synthetic cause:** Slow response time and a growing application-stage backlog.
- **Metrics affected:** LEA-001, LEA-002, LEA-004, LEA-005, LEA-014, LEA-019, LEA-020.
- **Expected insight:** Demand generation is not the issue; funnel handling / stage progression requires investigation.
- **Persona journey:** Leasing Analyst → Leasing Manager → Regional Manager → Property Manager.
- **Action:** Assign a review of lead response coverage and application backlog; due date and outcome tracked.
- **Regression tests:** Lead count rises while conversion falls; system must not recommend simply increasing marketing spend as the only response.

## SCN-002 — High occupancy, deteriorating NOI

- **Property:** W-002 Union Yard.
- **Pattern:** Physical and leased occupancy remain high, but NOI underperforms budget.
- **Synthetic cause:** Utilities, contract services and repairs increase faster than revenue.
- **Metrics:** OCC-005, FIN-003, FIN-004, FIN-006, FIN-007, EXP-006, EXP-008.
- **Expected insight:** Occupancy alone is not a sufficient property success measure; expense drivers erode margin.
- **Persona journey:** Executive → Asset Manager → Finance → Procurement / Facilities.
- **Action:** Create an expense review action with categories, owner and financial exposure.
- **Regression tests:** Occupancy can be green while NOI is red; executive dashboard must show both.

## SCN-003 — Renewal retention deterioration

- **Property:** S-002 Pioneer Court.
- **Pattern:** Renewal-eligible population is normal, offers are sent on time, acceptance and executed renewal rates decline.
- **Synthetic cause:** Renewal rent increases are above the property's own recent historical range; service response issues also increased.
- **Metrics:** REN-001 through REN-009, LEA-016, LEA-017, MNT-010.
- **Expected insight:** Separate offer coverage from acceptance and execution; identify rent and service variables for human review.
- **Persona journey:** Leasing Analyst → Property Manager → Regional Manager → Asset Manager.
- **Action:** Review renewal pricing and resident service themes. Do not have AI automatically set rent or decide resident eligibility.
- **Regression tests:** Pending offers remain pending and do not count as declined.

## SCN-004 — Delayed unit turns create future availability risk

- **Property:** C-003 Riverbend Student Village.
- **Pattern:** A high number of expected move-outs coincide with work-order backlog and longer-than-normal turn cycle times.
- **Synthetic cause:** Parts delays and vendor capacity constraints.
- **Metrics:** OCC-008 through OCC-012, MNT-001 through MNT-008, EXP-001, EXP-010.
- **Expected insight:** A vacancy forecast must incorporate both lease events and readiness; the system should identify beds unlikely to be ready by expected move-in.
- **Persona journey:** Property Manager → Facilities Lead → Regional Manager → COO.
- **Action:** Prioritize critical turns, assign owner and track ready-by-date risk.
- **Regression tests:** Inventory with signed future lease but not-ready status must not be labeled move-in ready.

## SCN-005 — Leasing pace below target due to new competing supply

- **Property:** E-004 Foundry Lofts.
- **Pattern:** Leasing pace lags target and prior-year pace; market rent growth is weak and new competing supply increased.
- **Synthetic cause:** New nearby deliveries and rent positioning that is high relative to comparable assets.
- **Metrics:** LEA-010 to LEA-018, MKT-007, MKT-008, OCC-006.
- **Expected insight:** Compare property-specific leasing, rent, concessions and market context; avoid applying a national average as a target.
- **Persona journey:** Leasing Manager → Marketing Analyst → Asset Manager → Executive.
- **Action:** Develop a scenario comparing rent/concession alternatives; human approval remains required.
- **Regression tests:** Market indicator source date and confidence are visible; scenario values are not displayed as actual results.

## SCN-006 — Utility expense anomaly

- **Property:** S-003 Lakeside Exchange.
- **Pattern:** Utility expense per rentable bed and consumption per occupied bed-day exceed expected seasonal range.
- **Synthetic cause:** Equipment malfunction / abnormal meter consumption combined with a hot-weather period.
- **Metrics:** FIN-002, FIN-006, EXP-006, EXP-007, MNT-001.
- **Expected insight:** Separate price, consumption and occupancy effects where data permit; flag estimated meter reads.
- **Persona journey:** Finance Analyst → Facilities Leader → Property Manager → Asset Manager.
- **Action:** Investigate meter / equipment and track estimated savings after remediation.
- **Regression tests:** Cost anomaly is not described as usage anomaly if only invoice cost is available.

## SCN-007 — P3 obligation approaching due date

- **Property:** C-001 Juniper Hall.
- **Pattern:** A partner reporting obligation and capital milestone are due within 30 days; supporting evidence is incomplete.
- **Synthetic cause:** A milestone owner has not uploaded completion evidence; project schedule variance is increasing.
- **Metrics:** P3-001, P3-002, DEV-001, DEV-002.
- **Expected insight:** Show contractual obligation, due date, accountable internal owner, evidence status and authorized report recipient.
- **Persona journey:** University Partnership Manager → Development → Finance → Legal/Risk.
- **Action:** Assign evidence collection and internal approval; do not expose confidential terms to unauthorized users.
- **Regression tests:** Internal obligation view and external partner report use separate permission scopes.

## SCN-008 — Capital project cost and schedule overrun

- **Property:** C-004 Summit Commons.
- **Pattern:** Forecast-at-completion exceeds approved project budget and a critical milestone slips.
- **Synthetic cause:** Approved and pending change orders plus contractor delay.
- **Metrics:** DEV-001 through DEV-004, EXP-001, EXP-002, AST-003.
- **Expected insight:** Separate approved baseline, approved change, pending change, committed amount, posted spend and forecast-at-completion.
- **Persona journey:** Development Lead → Finance → Procurement → COO / Executive.
- **Action:** Prepare options and decision record; approval is not performed automatically.
- **Regression tests:** Pending change orders do not silently increase approved budget.

## SCN-009 — High cancellation rate after execution

- **Property:** E-002 Maple Row.
- **Pattern:** Executed leasing volume appears strong but a mature cohort has a high cancellation rate before move-in.
- **Synthetic cause:** Lease timing mismatch / incomplete follow-up and a subset of unit/bed assignments later changed.
- **Metrics:** LEA-006 to LEA-009, LEA-015, OCC-006.
- **Expected insight:** Gross executed leases and net leased beds diverge; cancellations are visible by cohort and time-to-cancel.
- **Persona journey:** Leasing Analyst → Leasing Manager → Property Manager.
- **Action:** Review cancellation reasons at aggregate category level, not resident identity.
- **Regression tests:** Cancellation event does not subtract beds more than once.

## SCN-010 — Data freshness / partial feed failure

- **Property:** E-003 Cedar Commons (or selected test property).
- **Pattern:** Lease feed refresh succeeds but inventory feed is stale; dashboard metrics that require both are incomplete.
- **Synthetic cause:** Simulated pipeline delay / missing reference mapping.
- **Metrics:** DAT-001 through DAT-003 and dependent occupancy/leasing metrics.
- **Expected insight:** Show Stale or Partial status; identify last successful refresh and affected metrics; do not present numbers as current/certified.
- **Persona journey:** Property Manager → Analyst → Data Administrator.
- **Action:** Create a data issue with source owner, severity and remediation status.
- **Regression tests:** Missing records are not defaulted to zero and do not create false available beds.

## SCN-011 — Successful renewal intervention

- **Property:** E-001 Harborstone Flats.
- **Pattern:** Renewal conversion improves relative to matched prior-year cohort without unacceptable effective-rent erosion.
- **Synthetic cause:** Earlier renewal outreach and service issue resolution.
- **Metrics:** REN-005, REN-007, REN-008, LEA-017, MNT-010.
- **Expected insight:** Show retention improvement and rent trade-off, while avoiding causal claims unsupported by experiment.
- **Persona journey:** Property Manager → Leasing Manager → Regional Manager → Asset Manager.
- **Action:** Record intervention and review future cohorts.
- **Regression tests:** Improvement is measured against comparable cohorts and marked descriptive unless causal test exists.

## SCN-012 — Property is stable but market context worsens

- **Property:** W-001 Oak Terrace.
- **Pattern:** Current occupancy and NOI are stable, but university enrollment / market demand and competing supply indicators suggest future risk.
- **Synthetic cause:** Market indicator trends deteriorate with a lag before property metrics respond.
- **Metrics:** MKT-008, LEA-010, OCC-006, AST-001.
- **Expected insight:** Surface strategic context without declaring a deterministic property forecast; present source date and confidence.
- **Persona journey:** Market Analyst → Asset Manager → Executive.
- **Action:** Create a watch item / scenario rather than a mandatory corrective task.
- **Regression tests:** External market data are labeled sourced/synthetic and never treated as internal fact.

## SCN-013 — Shared-cost allocation reconciliation

- **Scope:** Corporate / regional service-cost allocation across multiple properties.
- **Pattern:** Source GL total reconciles but allocation percentages do not sum to 100% for one cost pool.
- **Synthetic cause:** One property assignment missing from the allocation bridge.
- **Metrics:** FIN-002, FIN-006, DAT-002, DAT-003.
- **Expected insight:** Property cost view is Partial / Uncertified; source total remains visible and allocation error is actionable.
- **Persona journey:** Controller → Data Steward → Regional / Asset Manager.
- **Regression tests:** No duplicated / lost cost amount; unallocated balance is visible.

## SCN-014 — High marketing spend, low incremental outcome

- **Property:** S-001 Parkline at Central.
- **Pattern:** Campaign spend rises, lead count increases, but qualified applications and executed leases do not improve proportionally.
- **Synthetic cause:** Paid channel lead quality deteriorates.
- **Metrics:** MKT-001 through MKT-006, LEA-004, LEA-005.
- **Expected insight:** Show channel funnel and cost, identify attribution limitations, and avoid claiming causal ROI without a controlled experiment.
- **Persona journey:** Marketing Analyst → Leasing Manager → Finance.
- **Action:** Reallocate test budget only through authorized approval process.
- **Regression tests:** Cost-per-lead may fall while cost-per-lease rises.

## SCN-015 — Lease-up asset should not be benchmarked against stabilized peers

- **Property:** W-003 Southbank Landing.
- **Pattern:** Lower occupancy / NOI during initial stabilization is expected, but milestone and lease-up trajectory matter.
- **Synthetic cause:** New development delivery and staged inventory release.
- **Metrics:** OCC-004/006, LEA-010, DEV-002/003, AST-002.
- **Expected insight:** Peer comparison cohort distinguishes lease-up from stabilized assets; portfolio summary labels stage.
- **Persona journey:** Development → Asset Management → Regional / Executive.
- **Regression tests:** Stabilized-property rank excludes or separately classifies lease-up property by default.

---

# 7. Demo user, role and data-scope matrix

Create entirely fictional demo users. A user may hold multiple personas. The role does not automatically grant all data scope.

| Demo identity | Personas | Scope | Example capabilities |
|---|---|---|---|
| `demo.ceo` | P01 | Portfolio-wide aggregate; restricted deal detail | Executive dashboard, approved forecast and exceptions |
| `demo.coo` | P02 | All operating properties | Operations review, property ranking and action escalation |
| `demo.cfo` | P03 | Finance entities / properties | P&L, budget, forecast, GL drill-down and certified reports |
| `demo.asset.east` | P04 | East region / assigned ownership vehicles | Asset plans, NOI, underwriting comparison and capex |
| `demo.regional.east` | P05 | East region | Regional performance and property actions |
| `demo.pm.e001` | P06 | E-001 only | Property cockpit and operational queues |
| `demo.leasing.manager` | P07 | Assigned properties / regions | Leasing funnel, rent, concessions, renewal and team metrics |
| `demo.analyst` | P08 | Approved synthetic enterprise facts | Data exploration, metric definitions and report creation |
| `demo.marketing` | P09 | Campaign / market / property aggregates | Channel spend and funnel analysis |
| `demo.partner` | P10 | Selected partnership agreements | Obligation tracker and approved partner reports |
| `demo.facilities` | P11 | Assigned properties / work orders | Backlog, readiness, turns and maintenance cost |
| `demo.procurement` | P12 | Vendor / PO / invoice scope | Spend, commitments and supplier analysis |
| `demo.development` | P13 | Assigned projects / properties | Milestones, costs, commitments and risks |
| `demo.investor` | P14 | One synthetic ownership vehicle and allowed reports | Restricted investor report pack only |
| `demo.dataadmin` | P15 | Data operations and metadata; no automatic finance approval | Refresh, lineage, quality, role configuration |
| `demo.legal` | P16 | Agreement / obligation / audit metadata | Restricted contract obligations and audit evidence |

Security test requirement: for every user, demonstrate both allowed and denied access to properties, regions, ownership vehicles, partner agreements and exports. Hiding a menu item is not authorization.

---

# 8. Synthetic reporting calendar and operating cadence

| Activity | Synthetic cadence | Primary users | Expected platform experience |
|---|---|---|---|
| Daily property review | Weekday start-of-day; critical exceptions at any time | Property, regional, facilities | Mobile-first priorities and issue queue |
| Leasing pace review | Weekly, more frequent at key milestones | Leasing, analysts, regional, property | Academic-term matched pace and funnel trends |
| Renewal review | Weekly during renewal campaign | Leasing, property, regional | Cohort maturity, offer coverage and conversion |
| Finance flash | Weekly / period-to-date provisional | Finance, asset, executive (aggregate) | Data freshness and provisional status clearly shown |
| Month-end close | Monthly | Controller, FP&A, asset, executive | Reconciled P&L, variance bridge and signoff |
| Regional business review | Monthly | Regional, COO, Finance | Property comparison, actions and business commentary |
| Asset review | Monthly / quarterly | Asset, investment, finance | NOI, underwriting, capex and asset-plan performance |
| University partner report | Monthly / quarterly as agreement-specific | Partnership, Finance, Legal | Approved KPI pack and approval workflow |
| Annual budget | Annual with periodic reforecast | Finance, property, regional, asset, development | Versioned assumptions and bottom-up planning |
| Development review | Monthly / milestone-based | Development, Finance, COO, asset | Schedule / cost variance and change control |

All cadences are fictional. Production frequency must be validated against existing management routines and source availability.

---

# 9. Canonical synthetic data dictionary (minimum generated attributes)

The data generator should include at least the fields below or logical equivalents. Physical names are implementation choices.

## 9.1 Common metadata for generated records

- `SyntheticRecordFlag` (always true for this dataset).
- `SourceSystemCode` (e.g. SYN-PMS).
- `SourceRecordId` (stable generated ID).
- `LoadBatchId`.
- `GeneratedAtUtc`.
- `SourceEventAtUtc` / local business date where applicable.
- `EffectiveStartAt` / `EffectiveEndAt` where applicable.
- `RecordVersion` / `IsCurrent` where applicable.
- `DataQualityStatus` and optional `QualityIssueCode`.

## 9.2 Property

- PropertyId, PropertyName, RegionId, MarketId, PrimaryCampusId.
- PropertyType, Archetype, OperatingStage, OpenedDate, StabilizedDate.
- TotalUnitCount, TotalBedCapacity, RentableBedCount, OfflineBedCount.
- OwnershipEntityId / OwnershipVehicleId (via effective relationship, not one hard-coded column only).
- ManagementOrganizationId and agreement reference.
- PropertyTimeZone, CurrencyCode, FiscalCalendarId.

## 9.3 Inventory

- InventoryItemId, PropertyId, BuildingId, UnitId, RoomId, BedId (nullable where not applicable).
- InventoryGrainType (Unit / Room / Bed / BedEquivalent).
- CapacityQuantity, RentableFlag, OfflineReasonCode.
- FloorPlanId, UnitType, BedroomCount, BathroomCount.
- Effective status dates and current status code.

## 9.4 Leasing / renewal

- ProspectKey (opaque), LeadEventId, CampaignId, LeadSourceId.
- ApplicationId, ApplicationStageEventId, StageCode, StageEnteredAt, StageExitedAt.
- LeaseId, LeaseVersion, LeaseTypeId, AcademicTermId, ExecutionDate, LeaseStartDate, LeaseEndDate, LeaseStatus.
- LeaseSpaceAllocationId, InventoryItemId, AllocationQuantity, AllocationStartDate, AllocationEndDate.
- ContractualRent, ScheduledRentAmount, ConcessionAmount, ChargePeriod, RenewalFlag.
- RenewalCohortId, EligibilityRuleVersion, OfferStatus, RenewalOutcomeDate.

## 9.5 Financial

- FinancialTransactionId, LegalEntityId, PropertyId, AccountId, AccountingPeriodId.
- PostingDate, AccountingDate, TransactionType, RawAmount, NormalizedAmount, CurrencyCode.
- SourceDocumentId, VendorId, ProjectId, CostCenterId, CloseStatus.
- BudgetVersionId / ForecastVersionId / ScenarioId as appropriate.
- AllocationMethod, AllocationPercent, AllocatedAmount where relevant.

## 9.6 Maintenance / projects

- WorkOrderId, PropertyId, UnitId/BedId, CategoryId, Priority, OpenedAt, CompletedAt, CurrentStatus.
- WorkOrderEventId, EventType, EventAt, ResponsibleVendorId.
- TurnId, TurnStartAt, ReadyAt, TurnCost, ReasonCode.
- ProjectId, PhaseId, MilestoneId, BaselineDate, ForecastDate, ActualDate.
- ApprovedBudget, ApprovedChange, PendingChange, CommittedAmount, ActualSpend, ForecastAtCompletion.

---

# 10. Synthetic data validation and reconciliation suite

## 10.1 Structural reconciliation

- Property bed totals equal 11,000.
- Region totals equal 2,760 East, 2,820 Central, 2,460 South and 2,960 West.
- Sum of unit capacities / bed-equivalent capacities reconciles to property capacity.
- Number of active rentable beds plus approved offline/non-rentable categories reconcile to physical capacity.
- Every unit references a property; every bed references an existing unit/room where modeled.
- Property-to-region, property-to-campus and ownership relationships are valid for their effective dates.

## 10.2 Leasing reconciliation

- Lease allocation totals do not exceed inventory capacity for exclusive bed allocation.
- Executed agreements and bed allocation quantities are separate counts.
- Cancelled allocations are linked to a prior qualifying executed allocation.
- Renewal results reference a valid eligible cohort and offer.
- Application funnel events have valid from/to stages and chronological timestamps except explicit corrections.
- No future lease is counted as current physical occupancy before move-in.

## 10.3 Financial reconciliation

- Every transaction maps to a valid account and legal entity.
- Source control totals reconcile to loaded transaction amounts by period/entity/currency.
- Transaction allocation percentages sum to 100% where full allocation is required.
- Unallocated costs remain visible and block certification where material.
- Management revenue and expense summaries reconcile to transaction detail.
- NOI equals approved illustrative revenue less approved illustrative operating expenses.
- Actual, budget and forecast versions remain separate and immutable.
- No cross-currency totals are produced without conversion metadata.

## 10.4 Snapshot and temporal reconciliation

- Snapshot values match event state at the selected snapshot instant.
- Historical snapshots can be regenerated or retained under versioned rules.
- Property-local dates are consistent with configured time zones.
- Academic pace-day comparisons align term-start offsets.
- Effective-dated property/ownership/region assignments do not overlap where exclusive.

## 10.5 Scenario validation

- Each scenario triggers expected KPI pattern / exception.
- Scenario-specific facts are reproducible using fixed seed and generator version.
- Dashboard, API, report and AI outputs agree on certified metrics.
- Data quality failure produces Stale / Partial / Failed state, not false zero.
- Restricted users cannot access out-of-scope property, finance or partner information.

---

# 11. Recommended first synthetic release profile

To avoid building the entire enterprise dataset before the first vertical slice, generate an initial core profile and later enable extended domains.

## 11.1 Core release datasets

- 16 properties / 4 regions / 9 fictional university-campuses.
- 11,000 bed-equivalent inventory with unit/building hierarchy.
- Five academic years including current and forward year.
- Three complete historical leasing cycles and current/future snapshots.
- Leads, applications, lease agreements, bed allocations, renewals, cancellations and occupancy.
- GL transactions, account mapping, actual/budget/forecast lines and simplified management P&L.
- Basic work-order and turn records.
- 6–8 demonstration scenarios from Section 6.
- Six core demo personas: analyst, property manager, regional manager, finance, asset manager and executive.

## 11.2 Extended datasets

Add marketing channel spend, vendor/PO/invoice, utility consumption, capital projects, P3 obligations, investor views, market supply indicators, legal obligations and extended persona access.

## 11.3 Expansion must not break core IDs

Property IDs, campus IDs, academic term IDs, accounts, lease business IDs and stable dimension keys must remain consistent when extended datasets are added. If a property, account or hierarchy changes, use effective dating and mapping version rather than recreating historical facts with unrelated IDs.

---

# 12. Demo storyline sequence

Recommended guided demonstration:

1. **Executive view:** portfolio appears broadly stable, but exceptions show a few assets at risk.
2. **Regional view:** identify Westfield Commons' demand/conversion gap and Union Yard's expense-driven NOI problem.
3. **Leasing analyst:** examine matched pace curves, stage aging, cancellation and channel conversion.
4. **Property manager mobile:** open the daily queue and take ownership of a turn/readiness issue.
5. **Finance:** inspect actual vs budget and bridge a revenue/expense variance to NOI.
6. **Facilities:** inspect work-order backlog and days-to-ready contributing to future availability.
7. **Asset manager:** compare operating performance to business plan and create a scenario.
8. **University partnership:** demonstrate restricted P3 obligation tracking and approved report generation.
9. **AI assistant:** ask for a summary of an already calculated, permission-filtered property issue and inspect supporting evidence.
10. **Data administrator:** demonstrate stale-feed warning, reconciliation failure and recovery state.

The story should make clear that the same business information and KPI definitions power every persona. Avoid implying synthetic recommendations or fictional values represent a real company's actual problems.

---

# 13. Readiness checklist for technical design

The synthetic enterprise model is ready for physical design when:

- Property / region / campus / market / ownership references are fixed and stable.
- Bed/unit inventory relationship reconciles exactly.
- Academic calendars and terms are versioned.
- Prospect/application/lease/renewal event lifecycles are defined.
- Contractual lease data and accounting transactions remain separate.
- Budget, forecast and scenario versions are immutable.
- Every KPI used in the initial demo has a deterministic synthetic fixture.
- The selected demonstration scenarios produce expected outcomes.
- User/role/scope matrix demonstrates permission boundaries.
- All data is synthetic and reproducible.
- A full load can run repeatedly without duplicate records or changing results unexpectedly.

---

## Document control

| Attribute | Value |
|---|---|
| Document ID | CA-EIP-SYN-001 |
| Version | 1.0 |
| Status | Fictional development data baseline |
| Owner | Product / Data Architecture (proposed) |
| Fixed seed | To be set in generator configuration and recorded in each batch |
| Currency | USD for first synthetic release; model supports additional currencies |
| Baseline snapshot | 2026-12-01 (fictional data context) |
| Companion | CA-EIP-BIM-001 and CA-EIP-KPI-001 |

