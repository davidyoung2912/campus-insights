# Campus Insights
## Enterprise KPI & Financial Calculation Dictionary

**Document ID:** CI-KPI-001  
**Version:** 1.0 — Proposed semantic baseline  
**Prepared:** December 6, 2026  
**Status:** Assumption-based; not approved or certified by a real company  
**Companion:** CI-BIM-001 (Business Information Model & Analytical Specification); CI-SYN-001 (Canonical Synthetic Enterprise & Scenario Catalogue)

---

## Purpose

This dictionary establishes a common language and calculation contract for the proposed Student Housing Enterprise Operating Intelligence Platform. It defines what each measure means, what records it uses, how it aggregates, which date basis applies, and how it should be validated.

It is designed to prevent a common enterprise analytics failure: different departments calculating similarly named metrics in different spreadsheets, then debating the number rather than the business issue.

**Important:** These are proposed product definitions. They are not claims about a real company's current KPI definitions. Before production certification, Finance, Leasing, Property Operations, Asset Management, Marketing or another accountable business owner must approve the relevant definition, mapping and test results.

## 1. Metric governance standard

### 1.1 Metric status

| Status | Meaning |
|---|---|
| Draft | Proposed definition; not yet reviewed by owner |
| Provisional | Used for synthetic data or pilot analysis; caveats visible |
| Certified | Business owner approved definition, mapping, tests and lineage |
| Retired | No longer used for new reporting; historical versions remain traceable |

### 1.2 Priority and implementation horizon

- **Must / P0:** Foundational metric needed for core business interpretation, reconciled reporting or safe operation.
- **Should / P1:** Important management capability after source quality and ownership are established.
- **Bonus / P2:** Advanced or differentiated metric; implement only when source data and decision value justify it.

Priority is separate from release timing. A Must may not be production-ready until the necessary source feed or policy definition exists.

### 1.3 Required metadata for every metric

Each production metric must store or resolve:

1. Stable metric ID and key.
2. Display label and concise description.
3. Business definition and intended decisions.
4. Accountable owner and steward.
5. Fact grain and eligible population.
6. Numerator and denominator, where applicable.
7. Formula and version/effective date.
8. Inclusion/exclusion rules and status mapping.
9. Date basis, time zone and reporting period.
10. Currency, units and rounding/display precision.
11. Aggregation rule and weighting basis.
12. Zero denominator, missing, late or stale data behavior.
13. Comparison basis and cohort maturity rules.
14. Source datasets, lineage and quality status.
15. Permission / disclosure classification.
16. Deterministic test fixtures and reconciliation evidence.

### 1.4 Universal conventions

**Percentages:** store a decimal ratio (e.g. 0.925) and display as 92.5%. Percentage-point deltas are shown as pp; relative percent change is a different measure.

**Currency:** store decimal amounts with ISO currency code. Do not sum unlike currencies without an explicitly selected reporting currency and conversion-rate method.

**Dates:** distinguish event date, effective date, posting/accounting date, snapshot date and as-of date. Property operational dates use the property's configured time zone. Financial period dates follow the approved fiscal calendar.

**Counts:** distinguish unique prospects, inquiry events, applications, lease agreements, leased beds, occupied beds, units and work orders. Never label one count simply “leases” without clarifying its grain.

**Ratios:** calculate ratio-of-sums at higher aggregation levels unless the business definition explicitly requires a weighted or unweighted average. Never average property percentages to derive a portfolio percentage by default.

**Snapshots:** occupancy, inventory, AR and backlog are semi-additive. Select a date, period end or approved average; do not sum the same balance across dates.

**Comparison:** clearly label actual vs budget, actual vs forecast, current vs prior year, pace vs same academic milestone, actual vs underwriting or scenario vs baseline.

**Unknown is not zero:** missing, stale, failed, not applicable and true zero are different states.

**Financial signs:** the semantic layer should normalize amount signs for reporting, while retaining source debit/credit and raw signed values for reconciliation.

---

# 2. Leasing and demand KPIs

These measures support leasing operations, analysts, regional/property managers, marketing, finance and executives. The exact funnel stages and attribution policy require validation.

## LEA-001 — Unique Prospects

- **Priority:** Must / P0
- **Owner:** Leasing Operations; Marketing steward for source mapping (proposed)
- **Definition:** Count of distinct prospect identities with at least one qualifying inquiry / engagement during the selected period and scope.
- **Formula:** `COUNT(DISTINCT ProspectKey)` over qualifying lead/inquiry cohort.
- **Grain:** Prospect × property/term cohort, with deduplication rules.
- **Date basis:** First qualifying inquiry date for acquisition cohort; activity date for engagement volume.
- **Aggregation:** Count distinct at the selected scope. Avoid adding counts from properties where the same prospect can inquire at multiple properties unless the reporting question is explicitly property inquiries.
- **Caveats:** Raw inquiry events are not unique prospects. Cross-property and cross-channel identity resolution must be approved.
- **Validation:** Duplicate inquiry events for one prospect count once in unique prospects but multiple times in event volume.

## LEA-002 — Inquiry / Lead Events

- **Priority:** Must / P0
- **Owner:** Leasing Operations
- **Definition:** Number of qualifying inquiry events received during the selected period.
- **Formula:** `COUNT(LeadEventKey)` where event type is in the approved inquiry set.
- **Grain:** One event.
- **Date basis:** Event timestamp localized to property / business reporting context.
- **Aggregation:** Additive across event records if each event has one primary property attribution.
- **Caveats:** Exclude test, spam and duplicate technical events under a governed rule; do not silently merge repeat prospect engagement.
- **Validation:** Three separate calls/emails from one prospect count as three lead events and one unique prospect.

## LEA-003 — Tours Completed

- **Priority:** Should / P1
- **Owner:** Leasing Operations
- **Definition:** Count of completed tours, in-person or virtual, under an approved tour taxonomy.
- **Formula:** Count completed tour events.
- **Grain:** One tour event.
- **Date basis:** Tour completion date.
- **Caveats:** No-show, cancelled and scheduled tours must be distinct.
- **Validation:** A tour rescheduled twice and completed once counts as one completed tour and three lifecycle events if the source records them.

## LEA-004 — Lead-to-Application Conversion

- **Priority:** Must / P0
- **Owner:** Leasing Operations / Marketing
- **Definition:** Share of eligible prospect cohort members who submit a qualifying application within a defined conversion window.
- **Formula:** `Distinct prospects with qualifying application / Distinct eligible prospects in cohort`.
- **Grain:** Prospect acquisition cohort × property/term/source.
- **Date basis:** Cohort entry date with fixed conversion window (configurable; e.g. 30 or 60 days for synthetic tests).
- **Aggregation:** Ratio of summed converted prospects to summed eligible prospects; not mean of property percentages.
- **Caveats:** Attribution window, property transfer and multi-property application rules require approval.
- **Validation:** 100 eligible prospects, 22 qualifying applications = 22.0% conversion.

## LEA-005 — Application-to-Executed-Lease Conversion

- **Priority:** Must / P0
- **Owner:** Leasing Operations
- **Definition:** Share of eligible submitted applications that result in an executed lease within the defined cohort window.
- **Formula:** `Applications with at least one qualifying executed lease / Eligible submitted application cohort`.
- **Grain:** Application cohort; count applications, not beds.
- **Date basis:** Application submitted date and lease execution window.
- **Caveats:** Joint applicants, duplicate applications and applications resulting in multiple bed allocations need explicit attribution.
- **Validation:** 80 eligible applications, 44 result in executed lease = 55.0%.

## LEA-006 — Executed Lease Agreements

- **Priority:** Must / P0
- **Owner:** Leasing Operations
- **Definition:** Count of distinct lease agreements executed during the period.
- **Formula:** `COUNT(DISTINCT LeaseBusinessId + qualifying version/event)`.
- **Grain:** Lease agreement, not bed allocation.
- **Date basis:** Execution timestamp/date.
- **Caveats:** A lease covering four beds is one lease agreement. Amendments must not count as new leases unless a documented business rule says otherwise.
- **Validation:** One four-bed lease and four one-bed leases = five agreements and eight leased beds.

## LEA-007 — Gross Executed Leased Beds

- **Priority:** Must / P0
- **Owner:** Leasing Operations
- **Definition:** Number of distinct rentable beds newly covered by qualifying executed leases in the selected period/cohort.
- **Formula:** Count distinct `BedKey` allocations associated with qualifying executed lease events.
- **Grain:** Lease-to-bed allocation interval / event.
- **Date basis:** Lease execution date for leasing production; lease effective date for future term commitment.
- **Caveats:** Do not count repeated amendments or transfers as new demand unless the business rule requires it.
- **Validation:** A lease covering three beds contributes three executed leased beds, regardless of agreement count.

## LEA-008 — Cancelled Leased Beds

- **Priority:** Must / P0
- **Owner:** Leasing Operations
- **Definition:** Beds from qualifying executed lease cohort records subsequently cancelled / reversed under the approved lifecycle policy.
- **Formula:** Count distinct affected bed allocations whose qualifying cancellation event falls in the cohort/outcome window.
- **Date basis:** Cancellation event date, with original lease execution cohort retained.
- **Caveats:** Distinguish cancellation before execution, after execution, transfer, unit/bed reassignment and duplicate cancellation events.

## LEA-009 — Net Leased Beds

- **Priority:** Must / P0
- **Owner:** Leasing Operations
- **Definition:** Gross qualifying executed leased beds less beds removed by qualifying cancellation/reversal events for the selected cohort.
- **Formula:** `Gross Executed Leased Beds - Cancelled/Reversed Leased Beds`.
- **Caveats:** Do not subtract cancellation events twice; cohort definition must be stated.
- **Validation:** 500 gross bed leases, 25 cancelled = 475 net leased beds.

## LEA-010 — Leasing Pace

- **Priority:** Must / P0
- **Owner:** Leasing Operations
- **Definition:** Progress of executed leased-bed commitments for a selected academic term at a defined snapshot date.
- **Formula:** `Qualifying net leased beds as of snapshot / Term rentable bed target or inventory basis`.
- **Grain:** Property × academic term × snapshot date.
- **Date basis:** Snapshot date and academic-term reference.
- **Aggregation:** Ratio of summed bed counts for the selected scope; only combine properties with compatible term and inventory basis.
- **Caveats:** Some businesses define pace against total rentable beds; others use budgeted leasing target. Expose denominator basis explicitly.
- **Validation:** 720 net leased beds / 800 term rentable beds = 90.0% pace.

## LEA-011 — Leasing Target Attainment

- **Priority:** Must / P0
- **Owner:** Leasing Operations / FP&A (target governance)
- **Definition:** Current qualifying leased-bed result compared with the approved leasing target at the same scope/date.
- **Formula:** `Actual qualifying leased beds / Target leased beds`.
- **Caveats:** This is not the same as leasing pace if target differs from total rentable inventory.
- **Validation:** 680 leased beds / 700 target beds = 97.14% target attainment.

## LEA-012 — Prior-Year Leasing Pace Delta

- **Priority:** Must / P0
- **Owner:** Leasing Analytics
- **Definition:** Difference in current and prior-year leasing pace at a matched academic milestone.
- **Formula:** `Current Pace % - Prior-Year Pace %`.
- **Unit:** Percentage points (pp).
- **Caveats:** Align academic term type, inventory scope, property cohort and pace-day. If prior-year data is unavailable, return N/A.
- **Validation:** 88% current vs 84% prior year = +4.0 pp, not +4.76%.

## LEA-013 — Average Days in Funnel Stage

- **Priority:** Should / P1
- **Owner:** Leasing Operations
- **Definition:** Average elapsed days from entry into a funnel stage until the next stage transition or defined terminal event.
- **Formula:** `AVG(NextStageTimestamp - StageEntryTimestamp)` for completed eligible transitions.
- **Caveats:** Report median and 75th/90th percentile alongside average where distribution is skewed. Open stages need an age measure, not an elapsed-completion average.

## LEA-014 — Open Application Age

- **Priority:** Should / P1
- **Owner:** Leasing Operations
- **Definition:** Age in days of an application still in a non-terminal stage as of the selected timestamp.
- **Formula:** `AsOfTimestamp - CurrentStageEntryTimestamp`.
- **Caveats:** Business-day and calendar-day variants should be distinct; exclude paused/awaiting-applicant intervals only if a policy exists.

## LEA-015 — Lease Cancellation Rate

- **Priority:** Must / P0
- **Owner:** Leasing Operations
- **Definition:** Share of executed lease cohort members cancelled within the specified maturity window.
- **Formula:** `Cancelled executed lease agreements in cohort / Executed lease agreements in cohort`.
- **Grain:** Lease agreement cohort; an optional bed cancellation rate must be a separate metric.
- **Caveats:** Incomplete cohorts are provisional. State the follow-up window (e.g. cancellation within 30 days of execution).
- **Validation:** 20 cancellations from a mature cohort of 400 executed agreements = 5.0%.

## LEA-016 — Average Contractual Monthly Rent per Leased Bed

- **Priority:** Must / P0
- **Owner:** Leasing / Finance (definition steward)
- **Definition:** Weighted average monthly contractual rent for selected lease-bed allocations.
- **Formula:** `Sum of monthly contractual rent attributable to included leased beds / Count of included leased beds`.
- **Caveats:** Unit-based leases require an approved allocation method. Distinguish per-bed from per-unit rents and lease term lengths.

## LEA-017 — Effective Rent per Bed-Month

- **Priority:** Must / P0
- **Owner:** Finance / Leasing
- **Definition:** Scheduled rent less defined concessions, divided by lease bed-months over the relevant lease period.
- **Formula:** `(Scheduled Rent - Included Concessions) / Lease Bed-Months`.
- **Caveats:** Define whether utilities, fees, one-time credits and non-rent incentives are included. Keep separate from recognized revenue.

## LEA-018 — Concession Rate

- **Priority:** Should / P1
- **Owner:** Leasing / Finance
- **Definition:** Value of defined leasing concessions relative to scheduled rent for the same cohort.
- **Formula:** `Included Concession Amount / Scheduled Contractual Rent`.
- **Caveats:** State whether one-time credits are amortized across lease term or measured in their scheduled period.

## LEA-019 — Lead Response Time

- **Priority:** Should / P1
- **Owner:** Leasing Operations
- **Definition:** Elapsed time from qualifying lead receipt to first qualifying human or approved automated response.
- **Formula:** `First Response Timestamp - Lead Received Timestamp`.
- **Display:** Median and percentile distribution; show business-hours and calendar-hours variants separately.
- **Caveats:** Channel ingestion delay, after-hours treatment and automated response policy require validation.

## LEA-020 — Lead-to-Lease Conversion

- **Priority:** Should / P1
- **Owner:** Leasing / Marketing
- **Definition:** Share of eligible lead cohort prospects that execute a lease within the cohort window.
- **Formula:** `Distinct eligible prospects with executed lease / Distinct eligible prospects in cohort`.
- **Caveats:** This is an end-to-end cohort metric; it is not the product of separately averaged stage conversion rates.

---

# 3. Inventory, occupancy and readiness KPIs

## OCC-001 — Total Physical Inventory

- **Priority:** Must / P0
- **Owner:** Property Operations
- **Definition:** Count of physical beds / units under the selected inventory basis, whether currently rentable or offline.
- **Formula:** Count distinct valid inventory items at the selected effective date.
- **Caveats:** Unit and bed counts must not be added together. Report inventory basis clearly.

## OCC-002 — Rentable Beds

- **Priority:** Must / P0
- **Owner:** Property Operations / Leasing
- **Definition:** Beds considered rentable under the approved inventory policy at the snapshot date.
- **Formula:** Count distinct beds with `RentableFlag = true` and effective status allowed in denominator.
- **Caveats:** “Offline”, “held”, “model”, “employee”, “renovation” and “temporarily unavailable” treatments require explicit rules.

## OCC-003 — Offline Beds

- **Priority:** Must / P0
- **Owner:** Property Operations
- **Definition:** Beds excluded from rentable inventory for an approved reason during the period.
- **Formula:** Count distinct beds with qualifying offline status at the snapshot date.
- **Caveats:** Offline beds should be shown as an inventory bridge and not double-counted in rentable denominator.

## OCC-004 — Leased Occupancy

- **Priority:** Must / P0
- **Owner:** Leasing Operations
- **Definition:** Share of rentable inventory covered by qualifying lease commitments for the selected effective date / academic term.
- **Formula:** `Beds covered by qualifying leases / Rentable beds`.
- **Caveats:** Distinguish current date leased occupancy from future-term preleasing.

## OCC-005 — Physical Occupancy

- **Priority:** Must / P0
- **Owner:** Property Operations
- **Definition:** Share of rentable inventory physically occupied as of the snapshot date.
- **Formula:** `Occupied rentable beds / Rentable beds`.
- **Caveats:** Requires a valid physical occupancy source. Executed lease does not equal move-in.
- **Validation:** 740 physically occupied beds / 800 rentable beds = 92.5%.

## OCC-006 — Preleasing Percentage

- **Priority:** Must / P0
- **Owner:** Leasing Operations
- **Definition:** Share of future-term rentable inventory covered by qualifying executed leases, as of a specified snapshot date.
- **Formula:** `Executed leased beds for future academic term / Future-term rentable beds`.
- **Caveats:** Always display academic term and snapshot date; not a current physical occupancy metric.

## OCC-007 — Available Beds

- **Priority:** Must / P0
- **Owner:** Property Operations / Leasing
- **Definition:** Rentable beds not committed under qualifying lease allocation for the selected term/effective date, subject to policy on held inventory.
- **Formula:** `Rentable Beds - Qualifying Leased Beds - Other Approved Reserved/Held Beds`.
- **Caveats:** Publish bridge components; do not subtract held beds twice.

## OCC-008 — Notice / Expected Vacancy Beds

- **Priority:** Should / P1
- **Owner:** Property Operations
- **Definition:** Beds expected to become physically vacant based on valid notice / contract end / move-out information.
- **Formula:** Count distinct beds with an expected vacancy event in the selected future window.
- **Caveats:** Separate confirmed notice from projected lease expiration and predicted move-out.

## OCC-009 — Vacancy Days

- **Priority:** Should / P1
- **Owner:** Property Operations / Asset Management
- **Definition:** Days a rentable inventory item is vacant between a qualifying move-out and next qualifying occupancy, excluding approved offline intervals if policy requires.
- **Formula:** `Next Move-In Date - Prior Move-Out Date`, with status interval handling.
- **Caveats:** Define whether make-ready / maintenance days are included; show gross and controllable vacancy days separately if needed.

## OCC-010 — Unit / Bed Readiness Rate

- **Priority:** Must / P0
- **Owner:** Property Operations / Facilities
- **Definition:** Share of inventory requiring readiness work that is marked ready by the required date.
- **Formula:** `Units/beds ready by required date / Units/beds due to be ready`.
- **Caveats:** Denominator is scheduled readiness population, not all property inventory.

## OCC-011 — Average Days to Ready

- **Priority:** Should / P1
- **Owner:** Facilities / Property Operations
- **Definition:** Average elapsed calendar days from physical move-out or approved turn start to verified ready status.
- **Formula:** `AVG(ReadyTimestamp - TurnStartTimestamp)` for completed turns.
- **Caveats:** Report median and percentile; exclude/identify owner-approved renovation or long-lead exceptions.

## OCC-012 — Future Availability Exposure

- **Priority:** Should / P1
- **Owner:** Leasing / Property Operations
- **Definition:** Forecasted rentable inventory expected to be available on or after a future date, adjusted for known lease commitments and readiness status.
- **Formula:** Count inventory items forecast as available by date using current lease and turn events.
- **Caveats:** This is a forecast; display confidence and known missing source data.

## OCC-013 — Inventory Utilization

- **Priority:** Bonus / P2
- **Owner:** Asset Management / Property Operations
- **Definition:** Share of configured physical inventory used for its intended rentable purpose over a period.
- **Formula:** Occupied bed-days / Rentable bed-days in period.
- **Caveats:** Bed-days measure utilization over time and differ from end-of-period occupancy.

---

# 4. Renewal and retention KPIs

## REN-001 — Renewal-Eligible Beds

- **Priority:** Must / P0
- **Owner:** Leasing Operations
- **Definition:** Beds associated with expiring agreements that meet approved eligibility rules for the selected renewal cohort.
- **Formula:** Count distinct eligible bed allocations at cohort snapshot.
- **Caveats:** Exclusions (non-renewable agreements, property disposition, resident transfers, special programs) must be versioned.

## REN-002 — Renewal Offers Issued

- **Priority:** Must / P0
- **Owner:** Leasing Operations
- **Definition:** Count eligible lease/bed cohort members with a qualifying renewal offer sent.
- **Formula:** Count distinct renewal offer records, or beds covered, with metric grain stated.

## REN-003 — Renewal Accepted Beds

- **Priority:** Must / P0
- **Owner:** Leasing Operations
- **Definition:** Eligible beds with a renewal offer accepted within the renewal cohort window.
- **Formula:** Count distinct eligible beds with accepted outcome.
- **Caveats:** Accepted is not necessarily executed.

## REN-004 — Executed Renewal Beds

- **Priority:** Must / P0
- **Owner:** Leasing Operations
- **Definition:** Eligible beds covered by a new executed renewal agreement.
- **Formula:** Count distinct eligible bed allocations linked to qualifying executed renewal leases.

## REN-005 — Renewal Conversion Rate

- **Priority:** Must / P0
- **Owner:** Leasing Operations
- **Definition:** Share of eligible bed cohort converted to executed renewal agreements by the maturity cutoff.
- **Formula:** `Executed Renewal Beds / Renewal-Eligible Beds`.
- **Caveats:** Use cohort snapshot and maturity date; pending outcomes remain pending, not declined.
- **Validation:** 560 executed renewals / 700 eligible beds = 80.0%.

## REN-006 — Renewal Offer Rate

- **Priority:** Should / P1
- **Owner:** Leasing Operations
- **Definition:** Share of eligible cohort members issued a renewal offer by the planned offer date.
- **Formula:** `Eligible beds offered / Eligible beds`.

## REN-007 — Renewal Rent Change

- **Priority:** Should / P1
- **Owner:** Leasing / Finance
- **Definition:** Change in contractual rent between expiring and renewed agreement for comparable allocation basis.
- **Formula:** `(New Contractual Rent - Prior Contractual Rent) / Prior Contractual Rent`.
- **Caveats:** Compare same per-bed / per-unit basis, term length, included services and concession treatment.

## REN-008 — Renewal Retention Rate

- **Priority:** Should / P1
- **Owner:** Leasing Operations
- **Definition:** Share of expiring occupied / eligible lease population retained under the defined company policy.
- **Formula:** Retained qualifying beds / eligible expiring beds.
- **Caveats:** May differ from renewal conversion if eligibility exclusions differ; document policy.

## REN-009 — Renewal Cohort Maturity

- **Priority:** Must / P0
- **Owner:** Leasing Analytics
- **Definition:** Indicates whether the selected renewal cohort has passed the defined outcome window.
- **Formula:** Cohort end date compared with as-of date / maturity rule.
- **Use:** Drives whether conversion is certified, provisional or incomplete.

---

# 5. Revenue, receivables and collection KPIs

## REV-001 — Contractual Scheduled Rent

- **Priority:** Must / P0
- **Owner:** Leasing / Finance
- **Definition:** Rent amount due under executed lease schedules for the defined service period before concessions unless the measure is explicitly net.
- **Formula:** Sum scheduled rent charge components for period and scope.
- **Caveats:** Not recognized revenue and not cash collected.

## REV-002 — Scheduled Concessions

- **Priority:** Must / P0
- **Owner:** Finance / Leasing
- **Definition:** Qualifying incentive value scheduled under executed leases for the selected period / cohort.
- **Formula:** Sum concession components under approved classification.
- **Caveats:** Distinguish free rent, one-time credit, gift card, waived fee and non-cash incentive.

## REV-003 — Effective Contractual Rent

- **Priority:** Must / P0
- **Owner:** Finance / Leasing
- **Definition:** Scheduled rent less included concessions, expressed per bed-month or unit-month.
- **Formula:** `(Scheduled Rent - Included Concessions) / Lease Months or Bed-Months`.
- **Caveats:** State amortization convention and included concession types.

## REV-004 — Recognized Rental Revenue

- **Priority:** Must / P0
- **Owner:** Controller / Finance
- **Definition:** Rental revenue recognized in the accounting period under approved accounting rules and account mapping.
- **Formula:** Sum certified mapped revenue transaction lines for period.
- **Caveats:** Only certified once GL mapping / close status is approved. Never infer from lease schedule alone.

## REV-005 — Other Operating Revenue

- **Priority:** Should / P1
- **Owner:** Controller / Finance
- **Definition:** Other operating income categories included in the approved property operating revenue basis.
- **Formula:** Sum approved account mappings.
- **Caveats:** Fees, utilities reimbursements, parking, storage, late fees and other items may be classified differently.

## REV-006 — Net Operating Revenue

- **Priority:** Must / P0
- **Owner:** Controller / Finance
- **Definition:** Operating revenue after the approved rental credits, concessions, vacancy/bad-debt adjustments and other contra-revenue treatment.
- **Formula:** Approved P&L bridge; not assumed universally as gross rent less all deductions.
- **Caveats:** The exact bridge is a Finance decision.

## REV-007 — Accounts Receivable Balance

- **Priority:** Must / P0
- **Owner:** Controller / Property Operations
- **Definition:** Open receivable balance at a selected snapshot date under the source accounting basis.
- **Formula:** Sum of open receivable balances as of snapshot.
- **Caveats:** Balance snapshot is semi-additive over time; reconcile to AR source/control total.

## REV-008 — Aged Receivables

- **Priority:** Must / P0
- **Owner:** Finance
- **Definition:** Open AR grouped by age bucket calculated from approved due date or invoice date basis.
- **Formula:** Sum open balance by `AsOfDate - DueDate` age band.
- **Caveats:** State bucket boundaries and whether disputed/credit balances are netted.

## REV-009 — Collection Rate

- **Priority:** Should / P1
- **Owner:** Finance / Property Operations
- **Definition:** Share of amounts due in a defined cohort collected / applied within the specified window.
- **Formula:** `Cash applied to due cohort within window / Amount due for cohort`.
- **Caveats:** Do not divide all current-period cash receipts by current-period rent charges without cohort alignment. Handle deposits, credits, unapplied cash and prior-period balances separately.

## REV-010 — Delinquent Balance Rate

- **Priority:** Should / P1
- **Owner:** Finance
- **Definition:** Delinquent receivables above selected aging threshold relative to relevant amount due or AR balance.
- **Formula:** `AR past threshold / Defined AR denominator`.
- **Caveats:** Denominator must be displayed and may be AR or rent billed; do not use generic label without basis.

## REV-011 — Bad Debt / Write-Off Amount

- **Priority:** Should / P1
- **Owner:** Controller
- **Definition:** Amount mapped to approved bad debt / write-off accounts for the period.
- **Formula:** Sum mapped expense/contra-revenue items under Finance-approved basis.
- **Caveats:** Accounting classification can vary. Distinguish provision, charge-off, recovery and write-off.

## REV-012 — Rent Realization Ratio

- **Priority:** Bonus / P2
- **Owner:** Finance / Asset Management
- **Definition:** Recognized or collected rent relative to a defined scheduled contractual rent basis.
- **Formula:** Numerator and denominator must be selected explicitly: recognized revenue / scheduled rent, or cash collected / billed rent.
- **Caveats:** Never use one ambiguous “rent realization” metric for both accounting and cash collection.

## REV-013 — Gross Potential Rent

- **Priority:** Should / P1
- **Owner:** Finance / Leasing
- **Definition:** The rent the rentable beds would bring in a month if every one were let at the rate-card rate.
- **Formula:** `Rentable beds at the month end x Rate-card monthly rate per bed`. The property's rate is the rate of each floor plan weighted by its rentable beds, for the academic year the month falls in.
- **Grain:** Property and month. A position, so it is added across properties and never across months.
- **Source:** `dw.FactPropertyOperatingSnapshot` (rentable beds), `dw.DimUnit` (rentable beds by floor plan), `dw.FactRateCard` (latest row in force at the month end). Synthetic.
- **Caveats:** Not scheduled rent (REV-001), recognized revenue (REV-004) or cash. The floor plan mix is today's, applied to every month. A property-month without a rate for every floor plan has no value, and neither does a group that holds one. The rate card here is derived from the leases, so it is illustrative.
- **Validation:** 10 rentable beds at 900 and 30 at 700 give 750 a bed; 40 rentable beds at the month end = 30,000.

---

# 6. Financial performance and NOI KPIs

## FIN-001 — Operating Revenue

- **Priority:** Must / P0
- **Owner:** Controller
- **Definition:** Sum of approved operating revenue accounts for a defined property/entity and accounting period.
- **Formula:** `SUM(NormalizedAmount)` where AccountMapping.InOperatingRevenue = true.
- **Date basis:** Accounting period / posted accounting date.
- **Caveats:** Certified only after approved account mapping, period close and reconciliation.

## FIN-002 — Operating Expenses

- **Priority:** Must / P0
- **Owner:** Controller
- **Definition:** Sum of approved property operating expense accounts for a defined period and scope.
- **Formula:** `SUM(NormalizedAmount)` where AccountMapping.InOperatingExpense = true.
- **Caveats:** Separate capital expenditure, corporate overhead, financing and non-operating items unless approved NOI basis includes them.

## FIN-003 — Net Operating Income (NOI)

- **Priority:** Must / P0
- **Owner:** CFO / Controller; Asset Management steward
- **Definition:** Approved management / investment measure of property operating revenue less approved operating expenses.
- **Formula:** `Certified Operating Revenue - Certified Operating Expenses`.
- **Caveats:** Included/excluded accounts, management fees, taxes, insurance, corporate allocations, one-time items and accounting basis require formal Finance approval. POC values remain illustrative.

## FIN-004 — NOI Margin

- **Priority:** Must / P0
- **Owner:** Controller / Asset Management
- **Formula:** `NOI / Operating Revenue` when revenue is non-zero.
- **Aggregation:** At portfolio level, total NOI / total operating revenue, not mean of property margins.
- **Caveats:** State the approved NOI definition.

## FIN-005 — Revenue Budget Variance

- **Priority:** Must / P0
- **Owner:** FP&A
- **Formula:** `Actual Operating Revenue - Approved Budget Revenue`.
- **Favorability:** Positive is generally favorable for revenue, subject to the business definition.
- **Caveats:** Match entity/property, fiscal period, currency and budget version.

## FIN-006 — Expense Budget Variance

- **Priority:** Must / P0
- **Owner:** FP&A / Controller
- **Formula:** `Actual Operating Expenses - Approved Budget Expenses`.
- **Favorability:** Positive is generally unfavorable for expenses.
- **Caveats:** Favorability depends on category and whether the account is revenue offset / contra-expense.

## FIN-007 — NOI Budget Variance

- **Priority:** Must / P0
- **Owner:** FP&A / Asset Management
- **Formula:** `Actual NOI - Budget NOI`.
- **Favorability:** Positive is generally favorable, if same basis and period.

## FIN-008 — Budget Variance Percentage

- **Priority:** Should / P1
- **Formula:** `(Actual - Budget) / ABS(Budget)` when budget is non-zero.
- **Caveats:** Zero-budget case returns N/A and amount variance; favorable sign is category-specific. Do not show misleading infinity or divide-by-zero.

## FIN-009 — Forecast Variance

- **Priority:** Must / P0
- **Owner:** FP&A
- **Formula:** `Latest Approved Forecast - Approved Budget` or `Actual - Forecast` as explicitly selected.
- **Caveats:** Name the exact comparison. Forecast version and as-of date required.

## FIN-010 — Revenue per Rentable Bed

- **Priority:** Should / P1
- **Formula:** `Operating Revenue / Average Rentable Beds for Period`.
- **Caveats:** Period normalization required when comparing months of different length or partial periods.

## FIN-011 — Expense per Rentable Bed

- **Priority:** Should / P1
- **Formula:** `Operating Expenses / Average Rentable Beds for Period`.
- **Caveats:** Distinguish controllable and total operating expenses; do not mix capex.

## FIN-012 — NOI per Rentable Bed

- **Priority:** Should / P1
- **Formula:** `NOI / Average Rentable Beds for Period`.
- **Caveats:** Must use same NOI basis and period length across comparison set.

## FIN-013 — Controllable Expense per Bed

- **Priority:** Should / P1
- **Definition:** Expense per bed for accounts categorized as controllable under Finance-approved taxonomy.
- **Formula:** `Controllable Operating Expenses / Average Rentable Beds`.
- **Caveats:** Controllability is a policy classification, not an intrinsic property of every account.

## FIN-014 — Expense Run Rate

- **Priority:** Should / P1
- **Definition:** Current-period or recent-period expense pace projected over a defined future horizon.
- **Formula:** Configured run-rate method (e.g. last 3 complete months average × remaining months) with seasonality adjustment where validated.
- **Caveats:** A simple annualization should not be used for highly seasonal utilities, payroll, turns or academic-cycle costs without clear warning.
- **As built:** last 3 months ending at the period end, averaged, times the months left in the calendar year; no seasonality adjustment, and the response says so. No value when a month is missing.

## FIN-015 — Operating Cash Flow

- **Priority:** Bonus / P2
- **Definition:** Cash receipts less cash operating disbursements on an approved cash basis.
- **Formula:** Approved cash flow statement mapping.
- **Caveats:** Requires cash application, AP payment and entity-level cash scope; not equivalent to NOI.

## FIN-016 — Forecast Accuracy (WAPE)

- **Priority:** Should / P1
- **Definition:** Weighted absolute forecast error across periods/entities for a defined measure.
- **Formula:** `SUM(ABS(Actual - Forecast)) / SUM(ABS(Actual))` where aggregate actual is non-zero.
- **Caveats:** State whether forecast snapshot was created at 30/60/90 days or another fixed horizon before period end. WAPE is not suitable when denominator is zero.
- **As built:** NOI, property by month, closed or restated months only, against the latest forecast version (no frozen horizon, so it flatters the forecast; the response says so).

## FIN-017 — Forecast Bias

- **Priority:** Should / P1
- **Formula:** `SUM(Forecast - Actual) / SUM(ABS(Actual))` or another approved sign convention.
- **Caveats:** Define positive/negative interpretation and compare consistent forecast horizons.

## FIN-018 — Actualized Forecast Share

- **Priority:** Should / P1
- **Definition:** Portion of a forecast period already supported by closed actual data.
- **Formula:** Actualized periods / total forecast horizon, or actualized amount / full-period forecast where explicitly appropriate.
- **Caveats:** Use status metadata rather than assuming elapsed days equals actual availability.
- **As built:** months in the period with a forecast whose period is closed or restated, over months with a forecast.

---

# 7. Expense, procurement and vendor KPIs

## EXP-001 — Purchase Commitments

- **Priority:** Should / P1
- **Owner:** Procurement / Finance
- **Definition:** Approved open PO / contract commitments not yet represented as posted actual expense, under the selected basis.
- **Formula:** Sum remaining approved commitment amount.
- **Caveats:** Avoid double-counting invoiced amounts already consumed against a PO.

## EXP-002 — Actual Plus Remaining Commitment

- **Priority:** Should / P1
- **Definition:** Estimated total spend exposure combining posted actuals and remaining commitments.
- **Formula:** `Posted Actuals + Remaining Open Commitments`.
- **Caveats:** Exclude accruals or invoices already included in actuals; define period and commitment treatment.

## EXP-003 — Vendor Spend Concentration

- **Priority:** Should / P1
- **Definition:** Share of spend attributable to a vendor or vendor group.
- **Formula:** `Vendor Spend / Total In-Scope Spend`.
- **Caveats:** Consolidate legal vendor entities only under an approved parent mapping.

## EXP-004 — Contract Renewal Exposure

- **Priority:** Should / P1
- **Definition:** Contract count/value due to expire or renew in a future window.
- **Formula:** Count or sum contract value by expiry date window.
- **Caveats:** Renewal date, notice window and termination clause need validated contract data.

## EXP-005 — Invoice Approval Cycle Time

- **Priority:** Bonus / P2
- **Definition:** Elapsed time between invoice receipt and approved/posted state.
- **Formula:** Approval timestamp - receipt timestamp.
- **Caveats:** Report median/percentile and distinguish vendor delay, internal queue and exception hold.

## EXP-006 — Utility Cost per Rentable Bed

- **Priority:** Should / P1
- **Definition:** Utility expense / average rentable beds for the period.
- **Formula:** `Mapped Utility Cost / Average Rentable Beds`.
- **Caveats:** Consider weather, meter coverage, occupancy, common-area allocation and estimated readings.

## EXP-007 — Utility Consumption per Occupied Bed-Day

- **Priority:** Bonus / P2
- **Definition:** Utility consumption normalized by occupied bed-days.
- **Formula:** `Utility Units Consumed / Occupied Bed-Days`.
- **Caveats:** Requires meter scope alignment and reliable occupancy days; utility type units are not interchangeable.

## EXP-008 — Controllable Expense Variance

- **Priority:** Should / P1
- **Formula:** Actual controllable expense - budget controllable expense.
- **Caveats:** Depends on governed controllability mapping and approved budget version.

## EXP-009 — Purchase Price Variance

- **Priority:** Bonus / P2
- **Definition:** Difference between contracted/standard price and actual invoiced price for comparable items/services.
- **Formula:** `(Actual Unit Price - Reference Unit Price) × Quantity`.
- **Caveats:** Compare like-for-like quality, scope, timing, taxes, freight and contract tier.

## EXP-010 — Vendor SLA Compliance

- **Priority:** Should / P1
- **Definition:** Share of eligible vendor service events meeting the contractually defined service level.
- **Formula:** On-time compliant events / eligible events.
- **Caveats:** SLA clock, paused intervals, severity and contract definition require validation.

---

# 8. Facilities, maintenance and property-readiness KPIs

## MNT-001 — Open Work Orders

- **Priority:** Must / P0
- **Definition:** Count of unique work orders in an open / non-terminal status at selected snapshot.
- **Formula:** Count distinct work order keys in configured open states.
- **Caveats:** A work order with multiple status events is still one open work order.

## MNT-002 — Work Order Backlog Age

- **Priority:** Must / P0
- **Definition:** Age of open work orders from opened timestamp to as-of timestamp.
- **Formula:** `AsOf - OpenedAt`; show median and aging buckets.
- **Caveats:** Business hours vs calendar hours and paused statuses are separate rules.

## MNT-003 — Work Order SLA Compliance

- **Priority:** Should / P1
- **Definition:** Share of eligible work orders completed within configured target time by priority/category.
- **Formula:** On-time completed work orders / completed eligible work orders.
- **Caveats:** Include separate view for overdue open work orders; do not remove open overdue work from risk reporting.

## MNT-004 — Average Work Order Resolution Time

- **Priority:** Should / P1
- **Formula:** Completed timestamp - opened timestamp for completed work orders.
- **Caveats:** Median and percentile preferred; reopened work orders require defined treatment.

## MNT-005 — Preventive Maintenance Compliance

- **Priority:** Should / P1
- **Definition:** Share of due preventive-maintenance tasks completed within the approved window.
- **Formula:** Completed on-time scheduled tasks / due scheduled tasks.
- **Caveats:** Requires schedule version, evidence and task criticality.

## MNT-006 — Turn Cycle Time

- **Priority:** Must / P0
- **Definition:** Time between qualifying turn start and verified ready-to-rent status.
- **Formula:** Ready timestamp - turn start timestamp.
- **Caveats:** Distinguish normal turn from capital renovation or scope expansion.

## MNT-007 — Turn Cost per Unit / Bed

- **Priority:** Should / P1
- **Definition:** Directly attributed turn cost normalized by the appropriate turn inventory grain.
- **Formula:** Attributed turn cost / units or beds turned.
- **Caveats:** State allocation method and whether labor/vendor/parts/overhead are included.

## MNT-008 — Ready-by-Date Rate

- **Priority:** Must / P0
- **Definition:** Share of scheduled arrivals / leasing inventory ready by required date.
- **Formula:** Inventory items verified ready by required date / inventory items with readiness due date.
- **Caveats:** Do not use total units as denominator.

## MNT-009 — Repeat Work Order Rate

- **Priority:** Bonus / P2
- **Definition:** Share of work orders for same asset/category that recur within a defined interval after completion.
- **Formula:** Repeat qualifying work orders / completed eligible work orders.
- **Caveats:** Asset identifiers and repeat window must be governed; correlation does not prove poor workmanship.

## MNT-010 — Service Request Resolution Rate

- **Priority:** Should / P1
- **Definition:** Share of service cases closed within defined target and not reopened in the selected observation window.
- **Formula:** Qualifying resolved cases / eligible closed cases.
- **Caveats:** Service case and work order may be one-to-many; avoid double counts.

---

# 9. Marketing and market KPIs

## MKT-001 — Marketing Spend

- **Priority:** Must / P0
- **Definition:** Approved campaign/channel spend recognized or committed in the selected period, with basis shown.
- **Formula:** Sum mapped marketing spend transactions.
- **Caveats:** Separate actual posted spend from commitment and allocated shared campaigns.

## MKT-002 — Cost per Lead

- **Priority:** Must / P0
- **Formula:** `In-scope marketing spend / Attributed qualifying lead events or unique prospects`.
- **Caveats:** The denominator choice must be explicit. Display both cost per event and cost per unique prospect if needed.

## MKT-003 — Cost per Application

- **Priority:** Should / P1
- **Formula:** `Attributed marketing spend / Attributed qualifying submitted applications`.
- **Caveats:** Attribution window, cross-channel touch model and shared costs must be specified.

## MKT-004 — Cost per Executed Lease

- **Priority:** Must / P0
- **Formula:** `Attributed marketing spend / Attributed executed lease agreements` or `attributed leased beds`; these are separate metrics.
- **Caveats:** Avoid dividing by lease agreements while labeling result “per bed.”

## MKT-005 — Channel Lead-to-Lease Conversion

- **Priority:** Should / P1
- **Formula:** Executed prospect cohort / eligible attributed prospect cohort.
- **Caveats:** Attribution is a model choice; show first-touch, last-touch or multi-touch explicitly.

## MKT-006 — Marketing Return on Spend

- **Priority:** Bonus / P2
- **Definition:** Incremental financial benefit attributed to marketing relative to spend.
- **Formula:** Requires a defensible incremental revenue/margin attribution model; simple lease counts are not ROI.
- **Caveats:** Do not claim causal ROI from descriptive attribution alone. Label as attributed contribution unless causal experiment exists.

## MKT-007 — Market Rent Position

- **Priority:** Should / P1
- **Definition:** Property asking/contractual/effective rent compared with a selected comparable market benchmark.
- **Formula:** `(Property Comparable Rent - Market Comparable Rent) / Market Comparable Rent`.
- **Caveats:** Comparable property type, bed/unit, amenities, lease term, date and source methodology must match.

## MKT-008 — New Supply Exposure

- **Priority:** Bonus / P2
- **Definition:** Announced / under-construction / delivered competing beds in a defined market and time horizon relative to subject property's supply base.
- **Formula:** Supply count / selected market denominator.
- **Caveats:** Coverage and project status confidence must be shown; data source rights apply.

---

# 10. Asset, investment, development and partnership KPIs

## AST-001 — NOI Growth

- **Priority:** Must / P0
- **Formula:** `(Current Period NOI - Comparable Prior Period NOI) / ABS(Comparable Prior Period NOI)` when denominator valid.
- **Caveats:** Same-store cohort, accounting basis, ownership share and period normalization required.
- **As built:** same-store cohort of properties with NOI in both periods against the same months a year earlier; not adjusted for ownership share or acquisitions. Shown on the asset dashboard.

## AST-002 — Underwriting NOI Variance

- **Priority:** Must / P0
- **Formula:** Actual / forecast NOI - selected underwriting NOI for matching period and basis.
- **Caveats:** Preserve original underwriting version and mark reforecast/restated assumptions separately.
- **As built (synthetic data):** sum of actual NOI less sum of the ORIGINAL underwriting NOI over closed property-months that have both; a reforecast version is stored apart and ignored.

## AST-003 — Asset Plan Milestone Completion

- **Priority:** Should / P1
- **Formula:** Completed milestones / milestones due or planned in period, with weight only if approved.
- **Caveats:** A milestone count is not equivalent to business benefit realization.
- **As built (synthetic data):** unweighted; milestones due in the period (and on or before the as-of date) completed on or before the as-of date.

## AST-004 — Return on Capital Improvement

- **Priority:** Bonus / P2
- **Definition:** Measured incremental benefit attributable to a completed capital project relative to project cost.
- **Formula:** Approved benefit/cost method (e.g. annualized incremental NOI / invested capital).
- **Caveats:** Requires pre-project baseline, benefit horizon, realized outcomes and confounder review; not automatically a causal return.
- **As built (synthetic data):** COMPLETE projects with a measured benefit: sum of (measured less baseline annual NOI) over the approved actual cost to the as-of date. Reached only through project grants.

## AST-005 — Implied Capitalization Rate

- **Priority:** Bonus / P2
- **Formula:** Approved forward / trailing NOI divided by an approved value estimate.
- **Caveats:** Use only authorized value basis; identify NOI period and valuation source. Not a formal appraisal.
- **As built (synthetic data):** trailing twelve closed months NOI over the latest INTERNAL_ESTIMATE value on or before the as-of date; a property needs both.

## AST-006 — Debt Service Coverage Ratio (DSCR)

- **Priority:** Bonus / P2
- **Formula:** Defined net operating cash flow / debt service for matching period.
- **Caveats:** Requires loan-level data and lender covenant definition; never infer from property NOI without confirming adjustments.
- **As built (synthetic data):** (NOI less the replacement reserve) over interest plus principal, for months with a debt row; a property with no debt has no ratio. The 1.25x flag is an untuned stand-in, not a covenant.

## DEV-001 — Project Cost Variance

- **Priority:** Must / P0
- **Formula:** Forecast-at-completion cost - approved baseline budget.
- **Caveats:** Compare scope and approved change-order version; committed vs paid vs forecast cost distinguished.

## DEV-002 — Project Schedule Variance

- **Priority:** Must / P0
- **Formula:** Current forecast milestone date - baseline milestone date.
- **Unit:** Calendar days (or approved business days).
- **Caveats:** State whether positive means delay; preserve baseline.

## DEV-003 — Cost per Delivered Bed

- **Priority:** Should / P1
- **Formula:** Approved project cost / delivered rentable beds.
- **Caveats:** Define total project cost scope and whether land, financing, contingency and soft costs are included.

## DEV-004 — Contingency Remaining

- **Priority:** Should / P1
- **Formula:** Approved contingency - approved change-order draws / committed contingency usage.
- **Caveats:** Follow project controls policy; do not count pending requests as approved commitments.

## P3-001 — Partnership Obligation Completion

- **Priority:** Must / P0 where agreement scope exists
- **Definition:** Share of obligations due in period completed and approved by authorized owner.
- **Formula:** Completed/accepted obligations due / all obligations due.
- **Caveats:** Contract-specific definition and evidence requirements govern.

## P3-002 — Partner Report On-Time Rate

- **Priority:** Should / P1
- **Formula:** Reports delivered and accepted by due date / reports due.
- **Caveats:** Delivery and acceptance are separate states; external audience permission required.

## INV-001 — Ownership Report Reconciliation Status

- **Priority:** Must / P0 for external reporting
- **Definition:** Indicates whether required financial/operational report totals reconcile to approved source/control totals.
- **Formula:** Status derived from all mandatory reconciliations for report version.
- **Caveats:** Not a percentage unless a specific reconciliation score has been approved.

## INV-002 — Capital Contributed Share

- **Priority:** Should / P1 (built in the synthetic demonstration)
- **Definition:** Share of the committed capital that has been contributed, from the latest commitment snapshot on or before the as-of date.
- **Formula:** Contributed capital / Committed capital (ratio of sums over vehicles with a snapshot, one currency only).
- **Caveats:** A vehicle with no snapshot has no value (never 0). Currencies are never added together. Read only through an ownership-vehicle grant.

## INV-003 — Distributions to Paid-In Capital

- **Priority:** Should / P1 (built in the synthetic demonstration)
- **Definition:** Distributions (income and return of capital) dated on or before the as-of date, as a share of the contributed capital.
- **Formula:** Distributions to date / Contributed capital (ratio of sums).
- **Caveats:** Realised only: it says nothing of the value still held, so it is not a total-return measure. A vehicle with no snapshot has no value.

## LEG-001 — Legal Obligation Completion

- **Priority:** Should / P1 (built in the synthetic demonstration)
- **Definition:** Share of the register obligations due on or before the as-of date that are complete: both the work and its evidence are complete or accepted.
- **Formula:** Complete obligations due to date / All obligations due to date (ratio of sums).
- **Caveats:** The register holds dates, owners and statuses only, never document content or legal interpretation, and is not legal advice. None due means no value.

---

# 11. Cross-domain and management measures

## ENT-001 — Exception Exposure

- **Priority:** Must / P0
- **Definition:** Aggregate potential business exposure associated with currently open exceptions.
- **Formula:** Sum of approved, non-overlapping estimated exposure amounts; if no credible dollar estimate exists, report count/severity separately.
- **Caveats:** Avoid summing multiple exceptions representing the same underlying financial exposure.

## ENT-002 — Action Overdue Rate

- **Priority:** Should / P1
- **Formula:** Open actions past due date / all open actions with due dates.
- **Caveats:** Exclude paused/cancelled statuses only under approved rule; show count and rate.

## ENT-003 — Time to Acknowledge Exception

- **Priority:** Should / P1
- **Formula:** Acknowledged timestamp - exception created timestamp.
- **Caveats:** Distinguish business hours and calendar elapsed time.

## ENT-004 — Time to Resolve Exception

- **Priority:** Should / P1
- **Formula:** Resolved timestamp - created timestamp.
- **Caveats:** Median/percentiles; reopened exception handling.

## DAT-001 — Data Freshness Age

- **Priority:** Must / P0
- **Formula:** `CurrentTimestamp - LastSuccessfulRefreshTimestamp` for the specific dataset / metric dependency.
- **Unit:** Minutes/hours; property-local display optional.
- **Caveats:** Must be compared with dataset SLA; fresh load does not guarantee good quality.

## DAT-002 — Data Quality Pass Rate

- **Priority:** Must / P0
- **Formula:** Passed applicable checks / total applicable checks, with severity shown separately.
- **Caveats:** A high pass rate can conceal one critical failed check; never replace severity / critical-blocker state with a single percentage.

## DAT-003 — Source Reconciliation Difference

- **Priority:** Must / P0
- **Formula:** Curated aggregate - source control total on matching scope/date/basis.
- **Caveats:** Define tolerance and rounding; zero difference is not expected for all operational extracts.

## AI-001 — AI Answer Grounding Coverage

- **Priority:** Should / P1
- **Definition:** Share of quantitative claims in an AI answer linked to a retrieved governed metric/result or source reference.
- **Formula:** Grounded quantitative claims / all quantitative claims identified in evaluation.
- **Caveats:** Evaluation metric, not a business KPI; sampled tests and human review required.

## AI-002 — AI Cost per Successful Task

- **Priority:** Should / P1
- **Definition:** Average model/tool cost for a user task completed to evaluation standard.
- **Formula:** Total model and tool cost / accepted completed tasks.
- **Caveats:** Include failed/retried requests in operational cost; track per persona/task and model tier.

## FCT-001 — Leasing Pace Forecast

- **Priority:** Should / P1
- **Definition:** Forecast net leased beds at term start for the next term that has a pace snapshot.
- **Formula:** Current net leased beds x (sum of earlier terms' beds at term start / sum of earlier terms' beds at the same milestone). Range: lowest to highest of the earlier terms' implied results.
- **Caveats:** Matched at exactly the same days before term start (the nearest milestone is never substituted). A baseline until a version is published; it assumes this term behaves like the earlier ones. Needs two earlier terms for a range.

## FCT-002 — Occupancy Forecast

- **Priority:** Should / P1
- **Definition:** Forecast physical occupancy of rentable beds for each of the coming months.
- **Formula:** Occupancy(month - 12) + (Occupancy(latest) - Occupancy(latest - 12)), held between 0% and 100%; occupancy is the sum of occupied beds over the sum of rentable beds. Range: largest past miss of the same method at that horizon.
- **Caveats:** Needs the same month a year earlier; a month without it has no forecast (never 0). A baseline until a version is published.

## FCT-003 — Forecast Backtest Error (WAPE)

- **Priority:** Should / P1
- **Definition:** How far a baseline would have missed in the past, and, for published versions, how far it did miss once actuals exist.
- **Formula:** Sum of absolute differences between predicted and actual over the sum of actual. Bias is the signed sum over the same denominator.
- **Caveats:** Pace is backtested leave-one-term-out; occupancy from every past origin 1 to 6 months ahead. WAPE has no value when the actuals sum to 0.

## CRW-001 — Crew Job Acceptance Time

- **Priority:** Should / P1
- **Definition:** Average hours from a Campus Crew job being offered to the company accepting it, over accepted jobs.
- **Formula:** SUM(accepted at - offered at) in hours / Accepted jobs.
- **Caveats:** Window is the 90 days before the as-of date (untuned). UNAVAILABLE (no value, never 0) when no job was accepted. Describes what was recorded, not why it happened; a company with fewer than 5 jobs is shown with a small-sample note and never ranked. Calculated by `CrewPerformance`.

## CRW-002 — Crew Decline Rate

- **Priority:** Should / P1
- **Definition:** Share of Campus Crew offers the company answered that it declined.
- **Formula:** Declined offers / (Accepted offers + Declined offers).
- **Caveats:** Window is the 90 days before the as-of date (untuned). UNAVAILABLE (no value, never 0) when the denominator is 0. Describes what was recorded, not why it happened; a company with fewer than 5 jobs is shown with a small-sample note and never ranked. Calculated by `CrewPerformance`.

## CRW-003 — Crew First-Time Fix

- **Priority:** Should / P1
- **Definition:** Share of Campus Crew jobs the property has closed that were accepted without being sent back for rework.
- **Formula:** Accepted jobs with no rework round / Jobs closed (accepted or rejected).
- **Caveats:** Window is the 90 days before the as-of date (untuned). UNAVAILABLE (no value, never 0) when the denominator is 0. Describes what was recorded, not why it happened; a company with fewer than 5 jobs is shown with a small-sample note and never ranked. Calculated by `CrewPerformance`.

## CRW-004 — Crew Rework Rate

- **Priority:** Should / P1
- **Definition:** Share of Campus Crew jobs the property has reviewed that were sent back at least once.
- **Formula:** Jobs with at least one rework round / Jobs reviewed.
- **Caveats:** Window is the 90 days before the as-of date (untuned). UNAVAILABLE (no value, never 0) when the denominator is 0. Describes what was recorded, not why it happened; a company with fewer than 5 jobs is shown with a small-sample note and never ranked. Calculated by `CrewPerformance`.

## CRW-005 — Crew Late Finish Rate

- **Priority:** Should / P1
- **Definition:** Share of handed-over Campus Crew visits finished after the day they were booked for. The booked day is the window, not a contract term.
- **Formula:** Visits completed after the window date / Visits handed over.
- **Caveats:** Window is the 90 days before the as-of date (untuned). UNAVAILABLE (no value, never 0) when the denominator is 0. Describes what was recorded, not why it happened; a company with fewer than 5 jobs is shown with a small-sample note and never ranked. Calculated by `CrewPerformance`.

## CRW-006 — Crew Evidence Completeness

- **Priority:** Should / P1
- **Definition:** Share of handed-over Campus Crew visits with every checklist item ticked and at least one before and one after sample picture.
- **Formula:** Complete visits / Visits handed over.
- **Caveats:** Window is the 90 days before the as-of date (untuned). UNAVAILABLE (no value, never 0) when the denominator is 0. Describes what was recorded, not why it happened; a company with fewer than 5 jobs is shown with a small-sample note and never ranked. Calculated by `CrewPerformance`.

## CRW-007 — Crew Compliance Expiry

- **Priority:** Should / P1
- **Definition:** Share of Campus Crew company documents that have ended or end within 30 days (untuned).
- **Formula:** Documents ending within 30 days of the as-of date / Documents on file.
- **Caveats:** UNAVAILABLE (no value, never 0) when the denominator is 0. Describes what was recorded, not why it happened; a company with fewer than 5 jobs is shown with a small-sample note and never ranked. Calculated by `CrewPerformance`.

---

# 12. Detailed calculation and aggregation standards

## 12.1 Portfolio occupancy example

Property A: 740 occupied / 800 rentable = 92.5%.  
Property B: 90 occupied / 100 rentable = 90.0%.

Correct portfolio occupancy:

`(740 + 90) / (800 + 100) = 830 / 900 = 92.22%`.

Incorrect simple average:

`(92.5% + 90.0%) / 2 = 91.25%`.

The semantic layer must implement the first calculation.

## 12.2 Weighted rent example

Property A: 100 beds at $900/month. Property B: 300 beds at $800/month.

Correct weighted average:

`(100 × 900 + 300 × 800) / 400 = $825`.

Simple average ($850) is incorrect for the total-bed population.

## 12.3 NOI bridge example

Synthetic example only:

- Operating revenue: $10,000,000
- Approved operating expenses: $6,200,000
- Illustrative NOI: $3,800,000
- Budget NOI: $4,000,000
- NOI variance: -$200,000 (unfavorable)

The product should show the revenue and expense contributors rather than only the net variance. The included account mapping must be Finance-approved before the figure is labeled certified NOI.

## 12.4 Budget variance favorability

The raw variance is `Actual - Budget`. A separate favorability rule maps the sign based on metric/category:

- Revenue: positive generally favorable.
- Expense: negative generally favorable (actual below budget).
- NOI: positive generally favorable.
- Units / beds / availability / cycle time: favorability is context-specific.

Do not encode a universal “green if positive” rule.

## 12.5 Forecast comparison

Every forecast result must expose:

- Forecast version ID / created date.
- Actualization cutoff date.
- Forecast horizon.
- Assumptions and scenario.
- Confidence interval / quality label if statistically supported.
- Whether values include actuals, remaining forecast, commitments or accruals.

## 12.6 Cohort maturity

Funnel, cancellation and renewal rates should have a cohort end / maturity rule. A current cohort still accumulating outcomes should be marked Provisional. A matured cohort can be certified if source data and definitions pass quality checks.

---

# 13. Deterministic test fixture catalogue

The following small fixture is designed for unit and integration tests. All values are fictional.

## 13.1 Inventory / leasing fixture

| Property | Rentable beds | Offline beds | Gross executed beds | Cancelled beds | Net leased beds | Physically occupied beds |
|---|---:|---:|---:|---:|---:|---:|
| Test Property A | 800 | 20 (outside rentable) | 760 | 20 | 740 | 720 |
| Test Property B | 100 | 0 | 95 | 5 | 90 | 90 |
| **Total** | **900** | **20** | **855** | **25** | **830** | **810** |

Expected:

- Leased occupancy = 830 / 900 = 92.222...%.
- Physical occupancy = 810 / 900 = 90.0%.
- Available beds = 900 - 830 = 70, before separate held/reserved policy.
- Simple average of property leased occupancy is not the portfolio result.

## 13.2 Leasing funnel fixture

| Stage / outcome | Count |
|---|---:|
| Unique eligible prospects | 200 |
| Submitted applications | 100 |
| Applications with executed lease | 55 |
| Executed lease agreements | 55 |
| Leased bed allocations | 72 |
| Cancelled lease agreements in mature cohort | 5 |
| Cancelled bed allocations | 7 |

Expected:

- Lead-to-application conversion = 100 / 200 = 50.0%.
- Application-to-executed-lease conversion = 55 / 100 = 55.0%.
- Agreement cancellation rate = 5 / 55 = 9.09% if the denominator is the executed agreement cohort.
- Net leased beds = 72 - 7 = 65.
- Agreement count must not equal bed allocation count.

## 13.3 Renewal fixture

| Measure | Count |
|---|---:|
| Eligible renewal beds | 500 |
| Offers issued | 475 |
| Accepted | 390 |
| Executed renewals | 375 |
| Pending at as-of date | 25 |

Expected:

- Offer rate = 475 / 500 = 95.0%.
- Accepted rate = 390 / 500 = 78.0%.
- Executed conversion = 375 / 500 = 75.0%.
- Pending = 25 must not be treated as declined.

## 13.4 Financial fixture

| Financial line | Actual | Budget |
|---|---:|---:|
| Operating revenue | $10,000,000 | $10,200,000 |
| Operating expenses | $6,200,000 | $6,000,000 |
| NOI | $3,800,000 | $4,200,000 |

Expected:

- Revenue variance = -$200,000 (generally unfavorable).
- Expense variance = +$200,000 (generally unfavorable).
- NOI variance = -$400,000 (unfavorable).
- Actual NOI margin = 38.0%.
- Budget NOI margin = 41.176...%.

## 13.5 Aggregation fixture

- Property A: NOI $1,000,000; revenue $2,000,000; 500 beds.
- Property B: NOI $500,000; revenue $1,000,000; 100 beds.

Expected portfolio NOI margin = ($1.5M / $3.0M) = 50.0%, not average of 50% and 50% (same result here by coincidence). Include a second test with differing property margins to ensure weighted behavior.

## 13.6 Data quality / failure fixture

- Occupancy feed loaded successfully at 05:00; SLA threshold 4 hours; current time 11:00 → display Stale.
- Finance actuals loaded but period close remains open → display Provisional, not Certified.
- A critical property inventory reference fails referential integrity → affected property occupancy should be Partial/Unavailable, not silently calculated from incomplete data.
- Missing prior-year pace for one property → comparison N/A for that property; do not coerce to 0%.

---

# 14. Metric ownership and certification workflow

## 14.1 Proposed ownership roles

| Domain | Accountable metric owner (proposed) | Supporting steward |
|---|---|---|
| Inventory / occupancy | Property Operations | Leasing, data engineering |
| Leasing funnel / pace | Leasing Operations | Marketing, property, analytics |
| Renewals | Leasing Operations | Property / regional |
| Contractual rent / concessions | Finance + Leasing | Asset management |
| Recognized revenue / expense / NOI | Controller / Finance | FP&A, asset management |
| Budget / forecast | FP&A | Property, regional, asset, development |
| Maintenance / readiness | Facilities / Operations | Property management |
| Marketing attribution | Marketing | Leasing, Finance, data steward |
| Vendor / procurement | Procurement | Finance, property |
| Capital / development | Development / Asset Management | Finance, procurement |
| Partnership / P3 | Partnership owner | Legal, Finance, Development |
| Investor reporting | Finance / Investor Relations | Asset management, Legal |
| Data quality / freshness | Data platform owner | Source business owner |
| AI answer quality / cost | Product + AI platform owner | Metric owner, Security |

These are proposed accountability allocations only. Actual roles, approvals and segregation-of-duties policy require validation.

## 14.2 Certification steps

1. Metric requested and business question identified.
2. Candidate definition and intended grain documented.
3. Accountable owner and data steward assigned.
4. Source lineage / mappings confirmed.
5. Formula and aggregation rules reviewed.
6. Test fixtures created and passed.
7. Reconciliation to source totals or approved control established.
8. Permission and disclosure class approved.
9. Metric version published with effective date.
10. Changes versioned; prior published values remain reproducible or are clearly restated.

## 14.3 Change control

A change to numerator, denominator, inclusion rules, account mapping, date basis, cohort window or aggregation method is a semantic change. It requires a new metric version, owner approval, impact analysis and communication. Do not silently alter historical KPI meaning.

---

# 15. Metric API and AI consumption rules

## 15.1 API consumers

The same metric definitions should be served to:

- Persona dashboards.
- Property / region / portfolio drill-downs.
- Reports and exports.
- Scheduled management packs.
- Forecasting and scenario services.
- Exception rules.
- AI tools.

## 15.2 Required response metadata

Each metric response should include metric key/version, value, formatted value, unit/currency, scope, period, date basis, comparison basis, numerator/denominator when relevant, freshness, quality status, source lineage summary, permission-safe drill-down reference and calculation notes.

## 15.3 AI restrictions

- AI cannot independently recalculate certified financial metrics from raw tables.
- AI can select from approved metric keys and bounded filters exposed by APIs.
- AI responses must include the relevant property/region/term/period scope and data freshness.
- AI must distinguish calculated fact, observed correlation, plausible interpretation and recommendation.
- AI must cite the result/metric view used so a user can inspect the evidence.
- AI must not expose a restricted transaction or small cohort through summarization.
- Unsupported metrics, missing data or failed sources must result in an explicit inability to answer accurately.
- Cost and token use are tracked per task and user scope.

---

# 16. KPI dictionary completion criteria

This dictionary is ready for technical design when:

- Each priority metric has an approved business owner or an explicit unresolved-owner flag.
- Grain, date basis, aggregation and formula are unambiguous.
- Financial account mapping and NOI rules are approved by Finance for the intended reporting use.
- Leasing, bed, lease and renewal cohort semantics are approved by Leasing / Operations.
- Source data and quality requirements are mapped.
- Missing, stale, provisional and zero behavior is defined.
- Deterministic tests pass, including weighted aggregation and edge cases.
- Historical definition versioning is supported.
- All dashboards, exports and AI calls use the same semantic metric service.

---

## Change requests from implementation

Clarifications that building a metric forced. Each is a change request against the definitions above, not a silent edit; the metric entries keep their original wording.

### CR-001 (Phase 3a, 2026-12-06): occupancy metrics over the operating snapshot

| Metric | Clarification |
|---|---|
| OCC-001, OCC-002, OCC-003 | The inventory basis is **beds**, read from the property operating snapshot (`TotalBedCapacity`, `RentableBeds`, `OfflineBeds`). The bridge must reconcile on every snapshot: rentable + offline = total. Units are never added to beds. |
| OCC-004 | For 3a this is **current-date leased occupancy**: `LeasedBeds / RentableBeds` from the latest snapshot on or before the as-of date. Future-term coverage is OCC-006. |
| OCC-005 | Unchanged. Validation case reproduced by the fixture: 740 / 800 = 0.925. |
| OCC-006 | Numerator is **net** leased beds (gross executed less cancellations) from the latest leasing pace snapshot for the term on or before the as-of date; denominator is the rentable beds from the operating snapshot at the same as-of date. Asked for by academic year and term type, because a term row belongs to one campus. |
| OCC-007 | **Held and reserved beds are not modelled** in the source data, so held = 0 and available = rentable - leased. The stored `AvailableBeds` is reconciled against this definition, not used as a second one. When a held-bed source exists, held is subtracted once. |
| All | The as-of date selects the latest snapshot on or before it, per property. A property with no such snapshot is unknown, not zero: it is left out of the totals and the result is PARTIAL. A ratio whose denominator is 0 has no value (UNAVAILABLE). A snapshot more than 35 days older than the as-of date (untuned starting value) makes the result STALE. |

Evidence: the hand-calculated fixtures in `docs/kpi-fixtures.md`.

### CR-002 (Phase 3b, 2026-12-06): leasing metrics over the pace snapshot, the funnel facts and the lease cohort

| Metric | Clarification |
|---|---|
| LEA-003 | Built from `TOUR_COMPLETED` events dated in the period. A booking (`TOUR_BOOKED`) is never counted as a completed tour. |
| LEA-001, 002 | LEA-001 counts prospects whose first inquiry falls in the period (each prospect belongs to one property, so counts add). LEA-002 counts web and phone inquiry events by event date; follow-ups and tour bookings are not inquiries. |
| LEA-004, 005 | Conversion windows are fixed starting values (30 and 60 days, untuned). A cohort member is **eligible** only once its whole window has elapsed at the as-of date. Applications count, not beds. A lease means a stage event with outcome EXECUTED inside the window. |
| LEA-006..009 | Read from the leasing pace snapshot (latest on or before the as-of date). LEA-009 is gross less cancelled by definition; the stored net column is checked against it and a disagreement is reported as a warning. Executed lease agreements and leased beds are separate quantities. |
| LEA-010 | **Denominator basis is the property's target rentable beds for the term**, stated in every response (`paceBasis`). LEA-011 uses the leasing target, which is a different number. |
| LEA-012 | In **percentage points**. Matched at the same `DaysBeforeTermStart` exactly, same term type, previous academic year, **over the properties that have both snapshots**; the nearest milestone is never substituted. No matched property means N/A. |
| LEA-013 | Completed transitions only; the terminal stage has none. The ratio is summed days over transitions; the median and 90th percentile are reported alongside because the distribution is skewed. |
| LEA-015 | Counts **agreements** over the term's executed cohort with a 30-day window (untuned). A lease executed less than the window before the as-of date is not mature and is excluded from numerator and denominator; the result with immature leases is PROVISIONAL. |
| All | Pace snapshots come at milestones, not monthly, so their staleness limit is 100 days (untuned), not the 35 days of the occupancy snapshots. A ratio with no value is UNAVAILABLE (never 0). |

Evidence: the hand-calculated fixtures in `docs/kpi-fixtures.md` sections 6 to 12.

---

## Collaboration process measures (C1c)

Each is a ratio of sums over the caller's properties; without a denominator it is unavailable. They describe how work moves, never rank people and show no proven benefit in the demonstration. Fixtures: `kpi-fixtures.md` section 75.

| Code | Definition | Unit |
|---|---|---|
| OWNED_EXCEPTION_SHARE | Open exceptions with a current owner / open exceptions, now | ratio |
| ACK_WITHIN_TARGET_SHARE | Assignments acknowledged by their response time / assignments acknowledged or past it, made in the period | ratio |
| HOURS_TO_ACKNOWLEDGE | Clock hours from assignment to acknowledgement / acknowledged assignments | hours |
| NOTICES_PER_PERSON_DAY | In-app notices / (people told x days in the period) | count |
| ACTION_NOTICE_SHARE | Notices asking for action / in-app notices | ratio |
| QUESTIONS_ANSWERED_SHARE | Questions asked in the period with an answer / questions asked | ratio |

## Document control

| Attribute | Value |
|---|---|
| Document ID | CI-KPI-001 |
| Version | 1.0 |
| Status | Proposed / provisional |
| Owner | Product analytics / Finance and Operations metric owners (proposed) |
| Change control | New version for semantic changes |
| Companion | CI-BIM-001 and CI-SYN-001 |

