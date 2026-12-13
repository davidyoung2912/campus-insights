# Campus Insights: Entrata Integration Strategy and Long-Term Platform North Star

**Executive summary, technical API assessment, extraction architecture, and strategic replacement analysis**  
**Research date:** 11 December 2026  
**Prepared for:** Campus Insights / Campus Apartments opportunity  
**Scope:** U.S.-only Campus Apartments deployment and operations; public Entrata API and U.S. product documentation; publicly available integration references; Entrata Data Share and Data Direct; Snowflake change tracking; ingestion patterns; technical constraints; and a long-term Campus-owned platform strategy. All production hosting, processing, development/support access and operational use contemplated here are assumed to be U.S.-based.

> **Important scope note:** This report assumes the product will be developed, hosted, supported and used exclusively in the United States. The statement that Campus Apartments uses Entrata as its system of record and has a Director responsible for its integration was provided by the project sponsor; it has not been independently verified from public sources and is treated as a working premise. Entrata's public documentation does not expose Campus Apartments' executed agreement, enabled endpoint permissions, actual rate-limit headers, Data Share/Data Direct entitlement, webhook subscriptions, table schema, data-retention settings or the integration decisions made by its team. Those items require confirmation from Campus Apartments and Entrata.

---

## 1. Executive summary

### 1.1 The recommendation

**Do not position Campus Insights as an Entrata replacement in the short term. Position it as a Campus-owned intelligence, data and decision layer that makes Entrata more valuable, while deliberately preserving the option to own selected operating capabilities later.**

The newly learned Entrata relationship changes the business case in a material way. Campus Apartments has apparently invested in Entrata as its system of record and has assigned senior responsibility to its integration. That means a replacement proposal would compete not only with Entrata's software, but with an established operating model, an integration programme, staff expertise, configuration, data migration, training, reporting, controls and the accumulated confidence of the business.

Campus Insights has a much clearer near-term opportunity:

1. Extract the data that Campus Apartments already owns and maintains in Entrata.
2. Land it in a Campus-controlled data environment using an ingestion method that is not constrained by repeated interactive API queries wherever possible.
3. Build a stable, student-housing-specific canonical model that combines Entrata records with finance, asset, property, university/P3, market, project and other approved datasets.
4. Use deterministic calculations, monitoring rules and predictive models to find exceptions and opportunities.
5. Deliver role-specific insight and recommended actions through the Campus Insights PWA, with Mycroft detecting and interpreting changes and Winston explaining findings and helping people act.
6. Where safe and approved, write approved actions back to Entrata through supported interfaces. Entrata remains the transaction system of record for those workflows.

This can create meaningful operational advantage without duplicating the core functionality Campus Apartments has already paid Entrata to provide.

### 1.2 The first technical priority: compare Data Share and Data Direct before committing to API polling

Entrata's U.S. product terms list both **Data Share** and **Data Direct** as potential extraction products. U.S. Data Share terms describe sharing data from Entrata to a preferred BI tool or data warehouse; the product is available to Entrata Core customers and requires consulting and/or implementation fees. The U.S. terms also make clear that API calls, data queries, ETL, data-row volumes and scheduled reporting can be limited, throttled or charged. Separately, the U.S. Data Direct terms describe a data-access solution for complex reporting and analytics and state that customers may select the frequency at which data is pushed. The two products should be assessed separately: Campus Apartments' entitlement, delivery mechanism, data scope, refresh behaviour, fees and permitted downstream uses must be confirmed from its actual Sales Order and agreement.

This should be the first commercial and technical conversation with Entrata: confirm which products Campus already owns, what each delivers, and whether the contractual terms support the intended analytics and agent use cases.

If Campus Apartments already licenses Data Share, or can add it economically, it may provide much broader extraction than repeated individual API calls and could provide a Snowflake-native path for change tracking, subject to Entrata's implementation and provider-side settings. Data Direct deserves equal discovery attention because its U.S. terms allow the customer to select the frequency at which data is pushed. Its destination, table coverage, delivery mechanics and contractual restrictions must be understood before choosing between them.

**Do not assume that Data Share is automatically real-time CDC.** Entrata's public product materials establish Snowflake-based external data access, but do not publish enough implementation detail to confirm the table list, refresh cadence, change-tracking configuration, delete semantics, retention window or customer-side stream availability for Campus Apartments.

### 1.3 The API is broad, but coverage must be assessed field-by-field

Entrata's public API documentation describes API service groups for properties, property units, leases, customers, leads, applications, financial information, AR codes, AR payments, AR transactions, maintenance, leasing-centre activity, pricing, vendors, communications and related services. It is an RPC-style API, not simply a set of conventional REST resource URLs. The public documentation describes POST service routes and API-key access, with property and user-level permissions.

However, **an endpoint existing does not mean that it exposes every field Campus Insights needs**. Public third-party connector documentation that maps Entrata records into a normalized data model identifies examples of Entrata-specific gaps: some property-level attributes are unpopulated; some unit fields such as market rent, floor or vacancy are null; some resident fields such as late balance and notes are absent from that mapping; lease rent requires AR-code access; and work-order date filtering can miss changes to fields that do not participate in its filter logic. These are connector-specific observations, not proof that Entrata's raw API never exposes those fields. They are nevertheless strong reasons to run a field-level proof of coverage against Campus Apartments' real payloads.

### 1.4 The API throttling concern is real, but the exact Campus limit is not publicly knowable

The current Entrata API documentation says that rate limits exist at the **minute, hour and day** levels, that each API service has its own limits and that the limit information is supplied in response headers. A public third-party integration guide describes these limits as per API and per credential set. Entrata's publicly posted App Developer Interface Agreement also states one call per client/property/web service per minute and a ceiling of 2,500 calls over 24 hours.

These statements may relate to different contractual arrangements or revisions. The App Developer Interface Agreement may not be the executed agreement used for Campus Apartments. The actual limits must be captured from Campus Apartments' API responses and confirmed with Entrata. I found no authoritative public statement of a weekly API quota in the current documentation reviewed. A weekly limit may exist in a Campus-specific agreement or commercial schedule, but it should not be assumed from the public API documentation.

### 1.5 The local SQL CDC pattern is valuable—but it is not upstream Entrata CDC

The proposed pattern—ingest Entrata into local SQL Server, upsert changed rows, then enable SQL Server CDC on the local tables—is technically sound as a way to decouple ingestion from downstream event processing.

But it captures **changes observed in the local mirror**. It cannot recover all intermediate changes that occurred in Entrata between API polls. If a lease status changes three times between two reads, the next API response may expose only the final state. SQL CDC will capture the local transition from the previously observed state to the newly observed state, not all three Entrata transitions.

This is a snapshot-delta architecture with local CDC, not a replica of Entrata's transaction log. It is still highly useful for Mycroft, but findings need source freshness and observation-time metadata.

### 1.6 The most significant long-term constraint may be contractual, not technical

Entrata's current API Partner Security Requirements explicitly define AI/ML use to include inferencing, classification and automated decisioning using Entrata-derived data. For third-party API partners covered by those requirements, that use must be disclosed and authorized under the applicable agreement; Entrata's published standard also calls for written approval in relevant circumstances. The requirements include security, data handling, retention, subprocessor and tiered-assurance obligations. Certain high-risk integrations may require a current SOC 2 Type II or equivalent independent attestation. Whether the partner standard governs an internal Campus-developed application must be confirmed against Campus Apartments' actual contract and integration route.

In addition, the publicly posted App Developer Interface Agreement contains a restriction against using Entrata APIs to build a product or service competitive with Entrata. That agreement may not govern a Campus-owned internal platform accessed under Campus Apartments' own Data Share or customer agreement. **The correct legal path is not obvious from the public documents and must be resolved against the actual executed contract.**

This is particularly important for a Campus Insights roadmap that includes Mycroft/Winston AI and a possible future move away from Entrata. Obtain written clarity before storing data at scale, using LLMs or predictive models against Entrata-derived data, engaging third-party developers or subprocessors with access to Entrata data, or building workflows that may overlap with Entrata functionality.

### 1.7 Long-term north star: a Campus-owned operating platform, not necessarily a full PMS replacement

A reasonable north star is a **Campus-owned enterprise operations platform** with:

- A canonical portfolio/property/bed/unit/lease/financial/maintenance model.
- An integration layer that initially treats Entrata as the primary source for transactional facts.
- Campus-owned decision logic, KPI definitions, forecasting, alerts, task orchestration, approvals and operational workflows.
- Mycroft as the event and monitoring service.
- Winston as the role-aware user and agent interface.
- An adapter boundary that makes Entrata replaceable, rather than embedding Entrata-specific identifiers and assumptions throughout the product.

Over time, Campus Apartments could take ownership of selected differentiated workflows or bounded capabilities. Full replacement of Entrata should be treated as a low-probability, high-cost strategic option—not the default destination.

### 1.8 Strategic likelihood assessment

These are judgmental planning ranges, not statistically derived probabilities. They are based on the known Entrata investment, the role of a dedicated integration owner, the complexity of a full property-management replacement and the potential value of a Campus-owned decision layer.

| 5–10 year outcome | Planning likelihood | Assessment |
|---|---:|---|
| Entrata remains the transaction system of record; Campus Insights becomes the intelligence, analytics and workflow overlay | **60–75%** | Most plausible. Leverages the existing investment while adding Campus-specific capabilities that generic PMS software may not deliver well. |
| Campus Insights owns selected workflow/product modules while Entrata remains the core PMS/financial record for some or most properties | **20–30%** | Credible longer-term path if Campus proves durable value and can support parallel operation and controlled migration. |
| Campus Insights replaces Entrata as the holistic operating/property-management system across the portfolio | **5–15%** | Possible, but a major strategic programme requiring sustained executive sponsorship, significant engineering/product investment, legal/compliance capability, migration capacity and strong evidence that Entrata is economically or strategically insufficient. |

These outcomes are simplified scenarios and may overlap during a transition. The probability of replacing **one discrete capability** is materially higher than the probability of replacing the entire Entrata platform.

---

## 2. What the new Entrata information changes

Previously, Campus Insights could be viewed as a potential new analytics platform designed around an industry problem. The new information changes the opportunity from “build a parallel operating system” toward “create leverage above an established operating system.”

### 2.1 The Director responsible for Entrata integration is an asset, not an obstacle

A person accountable for the Entrata integration likely has knowledge of:

- Which modules and properties are live.
- How the property portfolio is configured.
- Which records are mastered in Entrata versus other systems.
- How integrations, imports, exports and reporting work.
- Which operational teams rely on which records.
- Known data-quality problems and workarounds.
- What Entrata has enabled, disabled, customized or constrained.
- The contractual, operational and vendor relationship with Entrata.

This person should become a core discovery partner and technical stakeholder. The objective should not be to bypass or diminish that responsibility. Campus Insights should make their integration investment more valuable and provide a platform for the business to use the data more effectively.

### 2.2 Existing investment creates switching costs

Entrata is not simply a database. A mature property-management implementation can embed:

- Property, unit, bed and floor-plan configuration.
- Lease templates, renewals, screening, application and resident workflows.
- Rent schedules, charge codes, receivables, payment and ledger handling.
- Accounting, AP, GL and month-end processes.
- Maintenance work orders, vendors, inspections and facilities management.
- Resident and prospect portals, communications and document workflows.
- User roles, permissions, audit records and operational training.
- University, owner, lender, vendor and third-party integrations.
- Reports, data extracts and historical records.

A new PWA can make selected experiences better without having to own all of these capabilities. Replacing them would require a much larger programme than building analytics.

### 2.3 The strategic distinction

| Layer | Primary responsibility | Recommended owner in the near term |
|---|---|---|
| Transaction system of record | Maintain official leases, residents, units, charges, payments, work orders and financial postings | Entrata, with other source systems where applicable |
| Data acquisition and integration | Reliably extract, reconcile and version source data | Campus-owned integration layer, in partnership with the Entrata integration Director |
| Enterprise information model | Normalize Campus-specific concepts and relationships across sources | Campus Insights |
| Analytics and decision intelligence | KPIs, forecasts, risk signals, comparisons and explanations | Campus Insights |
| Agent orchestration | Detect conditions, investigate evidence and prepare work | Mycroft and governed specialist agents |
| User experience | Role-specific dashboards, workflows, approvals and assistant experience | Campus Insights / Winston |
| Selected differentiated workflows | Campus-specific processes that may not fit the PMS well | Potentially Campus Insights, phased and approved |

---

## 3. Entrata API: what the public documentation establishes

### 3.1 The documentation URL and API model

The URL supplied for this analysis is:

<https://docs.entrata.com/api/v1/documentation#/properties/properties>

The current public documentation is also discoverable at:

<https://docs.entrata.com/api/documentation>

The documentation describes Entrata APIs as **RPC-style services** using API-key authentication. The documentation lists POST service paths in the form `/{orgs}/v1/{service}`. For example, the properties service is exposed at `POST /{orgs}/v1/properties`. This is not the same design as a conventional REST API with independent GET requests to `/properties`, `/leases/{id}` and `/residents/{id}`. The specific operation/method is carried through Entrata's documented request protocol.

Entrata says an agreement is required to use the API and that access is explicitly provided to companies/users. The docs also state that, unless otherwise indicated, dates and times use Mountain Time (MST/MDT). An `Accept-Language` header can request supported locales where enabled. [Entrata API documentation](https://docs.entrata.com/api/documentation).

**Practical implication:** the integration worker needs an Entrata-specific adapter and contract tests. Do not assume standard REST conventions, UTC date filtering, generic pagination, update cursors or uniform permissions across service groups.

### 3.2 Publicly listed service groups

The public Entrata API documentation currently lists the following service groups. This is a list of API groupings, not a guarantee that each method or every data field is enabled for Campus Apartments.

| API service group | Likely data/business domain | Campus Insights relevance | Initial priority |
|---|---|---|---|
| `appinfo` | API/application metadata | Connector health, environment and access checks | High for integration operations |
| `status` | API health/status | Integration monitoring | High |
| `applications` | Rental/student applications | Funnel conversion, application status, leasing velocity | High |
| `arcodes` | AR charge codes | Normalize rent, fees, concessions and receivables | High |
| `arpayments` | AR payment-related operations | Collections and payment outcomes | High |
| `artransactions` | AR transactions and lease ledgers | Rent charges, credits, payments, write-offs and balance analysis | Very high |
| `communications` | Communications | Contact effectiveness and resident/prospect journeys, subject to permissions | Medium |
| `customers` | Customer/resident records | Resident/lease relationships, renewal and occupancy views | High |
| `financial` | Financial data | Financial performance, budgets and actuals; exact coverage must be confirmed | Very high |
| `leads` | Leads/prospects | Leasing funnel and demand conversion | Very high |
| `leases` | Leases and related information | Bed occupancy, rent roll, renewals and expirations | Very high |
| `leasingcenter` | Leasing-centre activity | Calls, conversion, follow-up and agent activity | Medium–high |
| `maintenance` | Maintenance/work orders and templates | Work-order aging, unit readiness and operating performance | Very high |
| `pricing` | Pricing/rent/availability functions | Pricing, inventory and leasing performance | High |
| `properties` | Property-level metadata | Portfolio hierarchy and master data | High |
| `propertyunits` | Property units/bed spaces | Inventory, occupancy and turn readiness | Very high |
| `queue` | Queued/async API operations | Batch processing and long-running requests, if used | Medium; investigate |
| `vendors` | Vendor records | Maintenance, procurement and AP analysis | Medium–high |

Source: [Entrata API documentation](https://docs.entrata.com/api/documentation).

### 3.3 Important representative methods and related data sets

The API's complete interactive operation schema, request parameters and response schema should be exported from Entrata's developer portal or requested from the Director. The following method names are identifiable in public Entrata integration references and connector documentation. Some are mapped by third-party connectors and should be treated as a starting inventory, not as a complete official endpoint catalogue.

| Entrata method / group | Likely payload coverage | Campus Insights uses | Important validation questions |
|---|---|---|---|
| `properties/getProperties` | Property identity, name, address, some property metadata | Portfolio hierarchy, asset and market dimensions | Does response include owner, manager, asset ID, operational status, beds, gross area, P3 attributes, property group and ownership percentage? |
| `propertyunits/getPropertyUnits` | Unit/space identity, property association, unit number/type, floor plan, selected physical attributes and availability | Unit/bed inventory, occupancy, turn readiness, rent roll and physical asset model | Is one rentable bedroom represented as one record or does one unit represent multiple rentable beds? Are bed-level assignments accessible? Are availability and vacancy distinct? |
| `leases/getLeases` | Lease identity, status, dates, residents, lease term/rent fields depending on setup | Leasing performance, occupancy, renewal, expirations, rent roll and move-ins/outs | Can we filter by modified timestamp? Is there a distinct lease status history? Can we obtain cancellation, transfer, renewal and amendment history? |
| `customers/getCustomers` | Customer/resident identity and profile details | Resident relationships, resident segmentation and lease joins | Which PII fields are exposed? Are guarantors, roommates, occupants and former residents distinguishable? Can records be updated and deleted? |
| `leads/getLeads` | Prospect/lead source, desired move-in, rent range, preferred unit or floor plan and associated information | Demand, lead conversion, marketing, source effectiveness and follow-up | Does it expose a stable creation/last-modified timestamp, lead status history, agent assignment, contact attempts and lead-to-lease linkage? |
| `applications` service | Application-related records | Application velocity, approval/denial, screening and conversion | Are screening results/decision reasons available? What PII/credit data is restricted? Can decisions be analyzed without sensitive data? |
| `artransactions/getLeaseArTransactions` | Lease-level AR transactions; public connector mappings identify charges/payments, transaction dates, amounts, charge codes and identifiers | Collections, resident balances, rent and fee analysis, payment performance and financial reconciliation | What time window does the API calculate balances over? Are reversals, chargebacks, write-offs, credits and unapplied cash fully represented? |
| `arcodes` service | AR/charge-code definitions | Distinguish rent from fees, deposits, concessions, utilities and other charges | Is the full code list accessible for all properties? How often do codes change? Are code hierarchies consistent across entities? |
| `maintenance/getWorkOrders` | Maintenance requests/work orders and selected dates, categories, descriptions, status/history depending on configuration | Work-order aging, recurring issues, unit turn readiness, maintenance costs and service levels | Which fields truly participate in incremental filtering? Is full status history available? Are priority, vendor assignment, completion details and property/unit keys exposed? |
| `leasingcenter/getCallLogs` | Leasing-centre call logs | Lead response, call handling, conversion and staff productivity | Are call recordings/transcripts excluded? Are call outcomes and lead linkage reliable? What consent/retention constraints apply? |
| `pricing` service | Unit pricing and availability-related functionality | Leasing pace, asking rent, price changes, concessions and market comparisons | Does it provide effective-dated rates, rent matrices, lease term alternatives and historical price changes? |
| `financial` service | Financial retrieval/send operations | Budget vs actual, account-level analysis, close reporting | Does this include GL detail, trial balance, journals, budgets, AP, job costing and capital expenditure—or only specific financial payloads? |
| `vendors` service | Vendor records | Vendor performance, maintenance and purchasing analytics | Are vendor work-order, invoice, purchase order and property relationships accessible? |
| `communications` service | Communication-related records | Resident/prospect contact effectiveness and service history | Can the data be extracted, or is access limited to operational write workflows? |

Sources include [Entrata API documentation](https://docs.entrata.com/api/documentation), [Propexo's Entrata API reference index](https://docs.propexo.com/api/reference/entrata/), and method mappings in its [lease](https://docs.propexo.com/api/reference/entrata/leases/get-all-leases/), [property](https://docs.propexo.com/api/reference/entrata/properties/get-all-properties/), [resident](https://docs.propexo.com/api/reference/entrata/residents/get-all-residents/), [unit](https://docs.propexo.com/api/reference/entrata/units/get-all-units/) and [service request](https://docs.propexo.com/api/reference/entrata/service-requests/get-all-service-requests/) documentation.

### 3.4 Entrata API access is explicitly permissioned

The public documentation says API use requires an agreement and that companies explicitly provide access per user. Third-party setup instructions show the common pattern: create a dedicated API/interface user, request that specific API methods be enabled, and assign the properties and permissions that user may access. A Resi integration guide, for example, lists separate required and optional methods and asks the customer to select property permissions. This is not proof of Campus Apartments' exact configuration, but it illustrates why an API catalogue is not the same as the enabled interface surface in a particular Entrata tenant.

Sources: [Entrata API documentation](https://docs.entrata.com/api/documentation); [Resi's Entrata access guide](https://docs.getresi.com/user-guides/how-tos/entrata-api-access).

### 3.5 What public connector references reveal about possible coverage gaps

A third-party connector is not the same thing as the raw Entrata API. Its normalized model may omit fields even when Entrata itself has the field. Nevertheless, the public Propexo Entrata reference is useful because it describes what that integration has actually been able to normalize from Entrata methods and identifies certain fields as null or not hydrated for Entrata.

Examples include:

- **Property data:** the connector documents some property fields such as number of units, building number, type and property square footage as null or not currently hydrated for Entrata.
- **Unit data:** its Entrata mapping identifies market rent, floor, vacancy and some pet-policy fields as null. It does map unit type, floor plan, available status, size, address and selected physical fields.
- **Lease data:** rent amount depends on access to `getArCodes`; resident/lease relationships and effective dates are represented, but certain notice-date, market-rent or term fields are null in that connector mapping.
- **Resident data:** some normalized attributes such as late balance and notes are null for Entrata in that integration.
- **AR data:** charge/payment methods may not be populated. The connector documentation warns that certain balances are calculated over the requested time window; it applies a window limit by default to manage extraction cost.
- **Maintenance:** the service-request documentation warns that date filtering is partially based on selected fields, and not all field updates are counted in those update filters. It also marks some fields such as priority, raw status or vendor notes as null in its Entrata mapping.

This should change the API discovery exercise. Do not simply ask, “Is there a getLeases endpoint?” Ask, “Can the enabled raw method return every field, history record and relationship required by a particular Campus Insights KPI and event rule?”

Sources: [Propexo property fields](https://docs.propexo.com/api/reference/entrata/properties/get-all-properties/), [unit fields](https://docs.propexo.com/api/reference/entrata/units/get-all-units/), [lease fields](https://docs.propexo.com/api/reference/entrata/leases/get-all-leases/), [resident fields](https://docs.propexo.com/api/reference/entrata/residents/get-all-residents/), [AR transaction fields](https://docs.propexo.com/api/reference/entrata/billing-and-payments/get-a-resident-payment-by-id/) and [service request filtering](https://docs.propexo.com/api/reference/entrata/service-requests/get-all-service-requests/).

**Interpretation:** treat these as concrete test cases for Campus Apartments' raw Entrata responses, not as proof of intrinsic Entrata limitations. Some gaps may be due to connector normalization, enabled-method permissions, property configuration, product modules or field-mapping choices.

### 3.6 A field-level coverage matrix is more important than a feature-level API checklist

For each source entity, create a matrix at the field and relationship level. Suggested initial coverage levels:

- **A — available and proven:** raw endpoint returns the field for multiple representative properties; stable IDs and data types verified.
- **B — available but conditional:** field depends on another endpoint, property configuration, product module, permission or mapping.
- **C — available but incomplete:** field is present, but historical changes, deletes, values or effective dates are incomplete.
- **D — not present in tested API:** requires Data Share, report/export, another system, manual entry or a new Entrata entitlement.
- **E — unknown:** not tested in Campus Apartments' tenant.

The matrix should identify, at minimum:

1. Entity and business definition.
2. Source API service and method.
3. Field name, type, nullability and code set.
4. Source-system primary identifier and parent/foreign identifiers.
5. Property scope and permissions required.
6. Historical depth available.
7. Created/modified timestamp semantics.
8. Query filters and sort order.
9. Pagination/page size/maximum response size.
10. Delete/tombstone behaviour.
11. Frequency and rate limit.
12. Known configuration dependencies.
13. Data classification and sensitivity.
14. Consuming KPI, dashboard, model or event rule.
15. Unit/integration test and reconciliation result.

---

## 4. Rate limits, query budgets and extraction feasibility

### 4.1 What the current documentation says

Entrata's public API documentation states:

- Limits are applied per minute, per hour and per day.
- Each API service has its own limits.
- The relevant limits are detailed in response headers.

Propexo's third-party integration guidance independently describes the three limits as per API and per credential set, with potentially different values for different customers and different Entrata services.

Entrata's publicly posted App Developer Interface Agreement contains an additional published restriction: one API call per client, per property, per minute, per web service, not to exceed 2,500 calls in a 24-hour period. It says the limits may change and exceeding the limit may result in temporary interruption or discontinuation of access.

**Do not combine these into a guessed Campus Apartments quota.** The documentation, the public standard developer agreement and the actual Campus contract may not be identical. The correct source of truth is the executed agreement plus live response headers for Campus Apartments' credentials.

Sources: [Entrata API docs](https://docs.entrata.com/api/documentation), [Propexo rate-limit note](https://docs.propexo.com/pms-guidance/entrata/important-notes), [Entrata App Developer Interface Agreement](https://commoncdn.entrata.com/legal/api/api_document_agreement.html).

### 4.2 Weekly limits

The Entrata public API documentation reviewed for this report describes minute, hour and day limits. I did not find a public statement of a standard weekly limit. A weekly ceiling may exist in a Campus-specific commercial agreement or operational policy; request it directly rather than planning around an assumed number.

### 4.3 Capture actual limits before designing the scheduler

For every enabled method, capture the actual response headers and record:

- Header name and returned value (do not assume one universal header naming convention).
- Current remaining calls, if exposed.
- Reset time/window, if exposed.
- Whether the count is per credential, per method, per service group, per property, per organization or global.
- Whether error responses consume budget.
- Whether pagination requests count independently.
- Whether throttling returns HTTP 429, another status or an Entrata-specific error body.
- Whether `Retry-After` is returned.
- Whether a throttle on one method affects other methods in the same service.

Persist this information with every API call. This becomes the evidence base for capacity planning.

### 4.4 Call-budget model

Use a simple initial model:

`DailyCalls = Properties × MethodsPerProperty × SweepsPerDay × PagesPerSweep × RetryFactor`

Where:

- `Properties` is the number of property scopes queried.
- `MethodsPerProperty` is the number of API methods that must be called for each property.
- `SweepsPerDay` is how often those methods run.
- `PagesPerSweep` accounts for methods that return more data than one page.
- `RetryFactor` allows for retries and transient failures.

This is a conservative planning model. Some API calls may return multiple properties or entities in one response; some methods may require one call per property. The exact API behaviour must be measured.

**Illustrative scenario, not a Campus limit:** 60 properties × 8 methods per property = 480 calls for one full sweep, before pagination. At a hypothetical total allowance of 2,500 calls/day, that is only about 5.2 full sweeps/day, or approximately one every 4.6 hours. If the eight methods each need two pages, the total falls to about 2.6 full sweeps/day. If the 2,500 figure is actually scoped per service or API method rather than globally, the available capacity will be different. The point of this example is to show why endpoint/property/page scope matters.

### 4.5 How to operate within constrained query limits

The integration should optimize around the smallest set of API calls that supports a defined business decision, not around making every API fresh as often as possible.

**Priority 1 — obtain a broad baseline once.** Use Data Share, a one-time data export, or an approved historical backfill to establish the property, unit, lease, resident, financial and maintenance baseline. Do not spend ongoing quota repeatedly rebuilding dimensions that rarely change.

**Priority 2 — classify endpoints by change velocity.** Static data such as property metadata, unit types, floor plans, chart-of-account/AR code dictionaries and vendor master records may be refreshed daily or weekly. Leads, work orders, lease status, new/renewal leases and payment activity may warrant shorter intervals, depending on the actual quota and supported filters.

**Priority 3 — prove server-side incremental filtering.** Ask whether each native Entrata method supports filtering by a reliable modified timestamp, created timestamp, effective date, status change date, transaction date or other incremental key. Do not infer this from the `updated_at_gte` filters in a third-party product's own API. Those can be timestamps created by the third-party connector, not native Entrata query parameters.

**Priority 4 — overlap the watermark.** If a method supports a source update timestamp, query from the last successful watermark minus a safety overlap (for example, 24–72 hours for initial testing). De-duplicate by source ID and version/timestamp. This protects against delayed updates and timestamp boundary issues, but still cannot guarantee full history if the source query does not reflect all modified columns.

**Priority 5 — use per-method schedules.** The scheduler should allocate a separate budget per API method/service, plus an overall daily ceiling. The maintenance service should not consume the leasing-service budget if the service limits are genuinely independent.

**Priority 6 — preserve an emergency reserve.** Hold back some quota for high-priority backfills, retries, failed runs and urgent operational queries. Do not allow a full historical backfill to exhaust the budget needed for daily business operations.

**Priority 7 — never let every user trigger a source query.** Campus Insights screens and Winston should query the Campus Insights data store and semantic model, not call Entrata directly. The integration service is the only component allowed to make Entrata API calls.

### 4.6 Recommended initial refresh policy

This is a *target scheduling hypothesis* to test after quotas and update semantics are measured—not a promised refresh cadence.

| Dataset | Initial target | Reason | Fallback if quota is tight |
|---|---|---|---|
| Properties, property hierarchy, unit types, floor plans, vendors, AR codes | Daily, with weekly full reconciliation | Low change frequency; critical dimensions | Daily for key dimensions, weekly for rarely used details |
| Unit/bed inventory and availability | Every 1–4 hours for active leasing assets; daily for the rest | Availability affects leasing and operational plans | Prioritize properties with active leasing/turn activity |
| Leads and applications | 15–60 minutes if webhooks/incremental filters support it; otherwise hourly or daily | Lead response and funnel decisions are time-sensitive | API only for incremental additions/updates; Data Share for bulk baseline |
| Leases and renewals | 30–120 minutes for incremental status/dates; daily full reconciliation | Occupancy, renewals and move-ins are core metrics | Short schedule only on supported incremental filter; daily all-record sweep |
| AR transactions/payments | Daily or more frequently where event/webhook support exists | Collections and balances are time-sensitive but high-volume | Daily/previous-day deltas and rolling reconciliation |
| Work orders and status/history | 30–120 minutes if incremental filtering is proven; otherwise daily with rolling overlap | Unit readiness and recurring maintenance | Focus on open work orders and work orders changed during recent windows |
| Financial/GL, invoices, budgets, job costing | Daily or month-end-close schedule | Most finance decisions do not require minute-by-minute source reads | Prefer Data Share or approved report/export over per-entity queries |
| Call logs and communications | Daily, unless a particular workflow needs faster | Useful for leasing conversion and service analysis | Extract only necessary metadata, not recordings/transcripts, unless separately approved |

Do not implement all target cadences before quota measurements. Start with a quota budget and rank each data product by the cost of staleness.

---

## 5. Preferred extraction options: ranked assessment

### Option A — Entrata Data Share through Snowflake

**Recommended first choice for broad ongoing extraction if Campus has the entitlement and the data scope is sufficient.**

Entrata's U.S. product terms for both legacy U.S. agreements and U.S. Master Services Agreements signed after January 2023 include Business Intelligence and Data Share. The terms, updated 10 June 2025, state that:

- Business Intelligence and Data Share are available only to Entrata Core customers.
- Implementation requires Entrata consulting hours and/or implementation fees.
- Data Share provides the ability to share Entrata data with a preferred BI tool or data warehouse.
- Reports, ETL, API calls, data queries, processed row volumes and scheduled-report frequency are subject to limits Entrata determines.
- Entrata may throttle or degrade performance and may charge additional fees when limits are exceeded.
- The customer is responsible for secure handling, storage and use of exported data and for compatibility with third-party tools.

Entrata's public product materials describe Snowflake as the technology used to make Data Share available externally. Entrata's standard professional-services assumptions say BI dashboards pull from populated Entrata system tables and update nightly. That statement concerns Entrata BI dashboards; it does **not** establish the refresh cadence of Data Share itself.

Sources: [Entrata BI and Data Share product page](https://www.entrata.com/products/business-intelligence), [U.S. Product Terms — MSA signed after January 2023](https://legal.entrata.com/product-terms-and-conditions/usa-2023), [U.S. Product Terms — agreements signed before January 2023](https://legal.entrata.com/product-terms-and-conditions/usa-before-2023), [Entrata Standard Professional Services Terms](https://legal.entrata.com/professional-services-terms-and-conditions-standard).

### Option B — Entrata Data Direct

**Investigate in parallel with Data Share; do not assume the products are interchangeable.**

Entrata's U.S. Product Terms include a separate Data Direct section, dated 17 March 2026. It describes Data Direct as a data-access solution designed for complex reporting and analytics and available to Entrata Core customers. Most importantly for the extraction design, the terms say the customer may select the frequency at which data is pushed from Data Direct. This could offer a more controlled delivery schedule than repeated API polling, but the public terms do not fully describe the destination, transport, schema, row/table coverage, incremental-change semantics or operational service levels for Campus Apartments.

The same Data Direct terms place responsibility for exported-data security and use on the customer, allow Entrata to impose reasonable technical limits, and include material use restrictions. In particular, they prohibit using Data Direct or exported data to reverse engineer, replicate or emulate a functionally equivalent Entrata database/platform/service, and prohibit using exported data **in combination with Entrata Confidential Information** to deploy, train or operate a machine-learning model or AI agent. The exact application of these clauses to Campus Apartments' own data, internal analytical models, Mycroft/Winston and future proprietary workflows requires contract-specific legal interpretation. Do not assume either that all AI analysis is prohibited or that an internal agent platform is automatically permitted.

This is a critical discovery item because Data Direct may be an attractive technical feed while its contractual restrictions could affect the future Campus Insights architecture. Ask Entrata to explain the distinction between Data Share and Data Direct, whether Campus is entitled to both, what each exports, and which permitted internal analytical/AI uses apply.

Source: [U.S. Product Terms — Data Direct (17 March 2026), MSA signed after January 2023](https://legal.entrata.com/product-terms-and-conditions/usa-2023) and [U.S. Product Terms — agreements signed before January 2023](https://legal.entrata.com/product-terms-and-conditions/usa-before-2023).

#### Questions to resolve with Entrata

1. Is Data Share currently licensed for Campus Apartments? For which properties, legal entities and modules?
2. Which schemas, tables, views and columns are included?
3. Are all historical transactions available, or only current-state/rolling data?
4. How frequently are underlying source tables replicated/refreshed?
5. Is the share updated incrementally or by scheduled full/partition refresh?
6. Are change tracking and retention enabled on the shared tables or secure views?
7. Can the Campus consumer Snowflake account create Streams on the shared tables/views?
8. Are deletes, hard deletes and soft deletes represented?
9. What history and retention period is available for changed rows?
10. What data/query/row processing caps and costs apply?
11. Can the customer choose selected tables/columns or does Entrata determine the share contents?
12. Can Campus Apartments create internal views and downstream copies for its own PWA and data warehouse?
13. Does use of Data Share for internal Campus Insights dashboards, agents and analytical models require separate authorization?
14. Which regions and cloud accounts are supported?
15. What happens if an Entrata table or schema changes?

#### Could Snowflake Streams provide CDC?

Potentially—but only if the actual Data Share implementation and provider settings permit it.

Snowflake documents that data consumers can create Streams on shared tables or secure views when the provider enables change tracking on the source objects and retains change metadata for the required period. Consumers cannot make that provider-side configuration change themselves. Snowflake also supports triggered tasks that run when a Stream has changes; the documentation lists Data Shares among supported trigger sources.

This can create a strong architecture:

`Entrata Data Share → Snowflake Secure Share / consumer Stream ─┐
Entrata Data Direct → configured push destination / ingestion ─┴→ Campus SQL Server canonical store → SQL Server CDC → Mycroft event processor`

The Snowflake Stream path applies to Data Share only if the shared objects and provider settings support it. Data Direct should be tested as its own scheduled-push ingestion route; do not assume it exposes Snowflake shares or consumer Streams. Either approach could be materially better than polling every API method, but neither should be assumed to provide row-level CDC. Entrata must confirm actual mechanics, refresh behaviour, history and delete semantics; otherwise use a scheduled snapshot/delta process.

Sources: [Snowflake Streams and shared objects](https://docs.snowflake.com/en/user-guide/data-sharing-provider), [Snowflake triggered tasks](https://docs.snowflake.com/en/user-guide/tasks-triggered), [Snowflake Secure Data Sharing](https://docs.snowflake.com/en/user-guide/data-sharing-intro).

### Option C — Entrata Webhooks

**Recommended for high-value event types if Entrata can enable them for Campus Apartments.**

Entrata's public partner page advertises API partners' access to developer tools, sandbox environments, documentation, “Try Yourself” systems, webhooks and support. This confirms that webhooks are part of the broader partner ecosystem. It does not publish a public event catalogue, guarantee that webhooks are enabled for every customer or identify the precise events available under Campus Apartments' agreement.

Sources: [Entrata Partner Ecosystem](https://www.entrata.com/partners), [Entrata API Security Requirements](https://legal.entrata.com/api-data-security).

Ask specifically about webhook coverage for:

- Lead created/updated/status changed.
- Application submitted/updated/approved/denied.
- Lease created/signed/activated/cancelled/renewed/modified.
- Move-in/move-out and resident profile changes.
- Unit availability/status change.
- AR transaction posted, payment posted/reversed, delinquency status changed.
- Work order created/assigned/status changed/completed.
- Vendor invoice/purchase-order events, if supported.

For each event ask for payload schema, property scoping, authentication/signature, retries, delivery SLA, ordering guarantees, duplicate behaviour, dead-letter/replay, versioning, sandbox testing, historical replay and whether webhooks use the same API permissions or a separate entitlement.

**Recommended design:** treat webhooks as fast notification signals, not necessarily as the complete source record. On receipt, validate the message, persist it to an inbox table, de-duplicate it, and then retrieve or reconcile the affected record using the relevant API method or Data Share. This protects against partial webhook payloads and missed/duplicate deliveries.

### Option D — API polling with local SQL CDC

**Recommended fallback and likely useful even if Data Share/webhooks are enabled.**

The API should be treated as a controlled extraction interface. It is well suited to targeted records and workflow-specific gaps, but rate limits, pagination, incremental filter support and method-specific permissioning may constrain its use as a broad warehouse replication strategy.

The right design is a scheduler that owns all source calls and writes normalized data to local staging. The PWA and agents do not call Entrata directly.

### Option D — Entrata reports, scheduled exports or custom extracts

Use these as a fallback for data that is available in Entrata reporting but not exposed conveniently through API methods. Entrata's published service terms mention scheduled reporting and report limits, so this option should also be scoped commercially and technically. It is particularly relevant for financial, GL, trial-balance, budget, AP and job-costing content where exact API coverage is not yet confirmed.

Do not assume that a report export is a substitute for a well-governed Data Share: define format, cadence, field descriptions, stable IDs, history, failure notifications and delivery ownership.

---

## 6. Correct use of SQL Server CDC with an Entrata-fed local mirror

### 6.1 The two-stage pattern is sound

Your proposed design is good as a separation-of-concerns architecture:

**Stage 1 — source acquisition**

- Pull source information from Entrata Data Share, APIs and/or webhooks.
- Handle authentication, quota, retries, pagination, schema evolution and extraction watermarks.
- Store raw source payloads and ingestion metadata.
- Normalize and upsert into Campus-owned staging/canonical tables.
- Update rows only where meaningful business values have changed.

**Stage 2 — local change processing**

- Enable SQL Server CDC on canonical staging tables or the tables that form the monitored data contract.
- Read CDC change tables using the captured LSN/watermark.
- Convert low-level row changes into business-level events.
- Feed those events into Mycroft's rule/agent pipeline.

This avoids placing polling logic inside the business-event engine. It also prevents each agent from inventing its own Entrata query schedule.

### 6.2 What local CDC captures—and what it does not

Suppose a lease moves through these states in Entrata:

- 10:00 — `Pending`
- 10:12 — `Approved`
- 10:24 — `Current`

If the API worker polls only at 09:55 and 10:30, it may observe `Pending` and then `Current`. Local SQL CDC records the local row update from the previously observed state to the newly observed state. It does not recreate the intermediate `Approved` state unless that history is exposed by a source history endpoint, webhook or Data Share change stream.

Therefore, distinguish:

- `SourceCreatedAt` — when the record was originally created in Entrata, if exposed.
- `SourceUpdatedAt` — Entrata's own last-updated timestamp, if reliable and exposed.
- `ObservedAt` — when Campus Insights first saw this version.
- `IngestedAt` — when the payload landed in the local store.
- `CDCCommitTime` — when the local transaction committed and SQL CDC recorded it.
- `SourceEventId` / `WebhookEventId` — if supplied by Entrata.

Do not label `ObservedAt` as the actual event time. Do not infer source sequence from the local CDC LSN.

### 6.3 Deletions need explicit handling

A row missing from a later API response does not automatically mean the source record was deleted. It may be missing because:

- The API query was filtered or paginated incorrectly.
- The property is no longer in the API user's scope.
- The API response omitted a record due to status or date filters.
- A transient source error caused an incomplete result.
- The source record was deleted, merged, archived or moved.

Use an explicit source deletion/tombstone field where available. Otherwise, a controlled reconciliation process can identify candidates only after a complete, successful extraction of the relevant scope and repeated absence. A common safe approach is to mark a record `PossiblyMissing`, then confirm absence in at least one or two later full reconciliations before creating a local tombstone. Never interpret a single incomplete extraction as a delete.

### 6.4 Hash-based no-op suppression

For each source record, calculate a deterministic hash over the business fields that matter. Exclude ingestion metadata such as `LastPulledAt` and `IngestedAt`. When the hash is unchanged, do not update the canonical row merely because it was re-fetched. This prevents false CDC noise.

Keep the raw payload separately. The raw layer is useful for auditing field mapping changes and replaying an ingestion transformation after the canonical model evolves.

### 6.5 Recommended SQL CDC boundaries

Enable CDC on the canonical tables whose changes should drive meaningful business events, for example:

- `Property`
- `Unit` / `BedSpace`
- `Lead`
- `Application`
- `Lease`
- `LeaseResident`
- `ARTransaction`
- `WorkOrder`
- `WorkOrderHistory`
- `Vendor`
- `Invoice` / `PurchaseOrder`, if accessible

Avoid enabling downstream business-event logic directly on raw JSON or every source table. Raw payload changes are too noisy and schema-coupled.

Then map local row-level CDC changes into higher-level business events, for example:

- `LeaseBecameCurrent`
- `LeaseCancelled`
- `RenewalOfferExpiring`
- `BedBecameAvailable`
- `MoveInReadinessAtRisk`
- `ResidentBalanceCrossedThreshold`
- `WorkOrderAgedBeyondSLA`
- `PropertyActualsDepartedFromForecast`

The business event should record its supporting source records, data freshness, rule version, property/portfolio context and any known limitations.

### 6.6 SQL CDC operation codes

SQL Server CDC uses operation codes to represent delete, insert, update-before and update-after rows. In a standard all-changes capture instance, the usual values are:

- `1` — delete
- `2` — insert
- `3` — update before image
- `4` — update after image

The exact CDC query function and capture configuration should be implemented and tested against the SQL Server version selected for deployment. CDC is not a substitute for source event history, and it needs a retention/cleanup policy and a monitored capture job.

---

## 7. Recommended target architecture

### 7.1 Architecture overview

```text
                         ENTRATA SYSTEM OF RECORD
                    ┌────────────────────────────────┐
                    │ Properties / Units / Beds      │
                    │ Leads / Applications / Leases  │
                    │ Residents / AR / Financials     │
                    │ Maintenance / Vendors / Pricing │
                    └───────────────┬────────────────┘
                                    │
            ┌───────────────────────┼─────────────────────────┐
            │                       │                         │
      Data Share /             API polling                Webhooks
      Snowflake                 (selective)                 (if enabled)
            │                       │                         │
            └───────────────────────┼─────────────────────────┘
                                    ▼
                         CAMPUS INGESTION SERVICE
                    ┌────────────────────────────────┐
                    │ Quota scheduler / per-method   │
                    │ Watermarks / pagination        │
                    │ Retries / idempotency          │
                    │ Raw payload store              │
                    │ Schema/version monitoring      │
                    └───────────────┬────────────────┘
                                    ▼
                      CAMPUS SQL SERVER DATA PLATFORM
                    ┌────────────────────────────────┐
                    │ Raw / Landing                  │
                    │ Staging / Canonical data       │
                    │ BIGINT internal PK/FK          │
                    │ GUID public references         │
                    │ Row hashes / source timestamps │
                    └───────────────┬────────────────┘
                                    ▼
                         SQL SERVER CHANGE DATA CAPTURE
                    ┌────────────────────────────────┐
                    │ Local observed row changes     │
                    │ LSN checkpoint / CDC retention │
                    └───────────────┬────────────────┘
                                    ▼
                         MYCROFT EVENT PROCESSOR
                    ┌────────────────────────────────┐
                    │ Event normalization            │
                    │ Deterministic conditions       │
                    │ Severity / dedupe / correlation│
                    │ Predictive models              │
                    │ Evidence & freshness            │
                    └───────────────┬────────────────┘
                                    ▼
                         CAMPUS INSIGHTS EXPERIENCE
                    ┌────────────────────────────────┐
                    │ Winston / dashboards / search  │
                    │ Specialist agents              │
                    │ Tasks / approvals / audit      │
                    │ Forecasts / decision support   │
                    └───────────────┬────────────────┘
                                    │
                    Approved writes through supported
                    Entrata API/workflow interfaces only
                                    ▼
                           ENTRATA / OTHER SYSTEMS
```

### 7.2 The integration service is a first-class product component

The API and data-share integration should be a durable subsystem, not temporary ETL scripts. It needs:

- A dedicated integration identity with least-privilege property and method access.
- Secrets held in a secure vault, never in React/PWA client code.
- A method catalogue and configuration registry.
- Separate quota budgets for each service/method where Entrata enforces them.
- A scheduler that can prioritize extraction jobs.
- Watermark storage per property/method/stream.
- Retry policy with exponential backoff and `Retry-After` support where returned.
- Idempotent writes and deterministic payload hashes.
- Raw payload retention with access controls.
- Schema drift detection and payload versioning.
- Dead-letter handling and operator alerts.
- Data freshness SLAs and last-successful-extraction monitoring.
- Reconciliation reports and source-to-target record counts.
- Test and production environments with distinct credentials.
- A controlled replay process for missed windows and mapping changes.

### 7.3 Source IDs, internal IDs and public IDs

The Campus Insights database should preserve each Entrata source ID as an integration key but avoid exposing source-specific or numeric database identifiers to the client.

For the established project design, use:

- `BIGINT` primary and foreign keys internally in SQL Server.
- Separate GUID references for APIs, routes and public/client-facing DTOs.
- A source identity tuple such as `(SourceSystem, EntrataOrganization, SourceEntityType, EntrataRecordId)` with a unique constraint.
- Explicit crosswalk tables where records from different systems refer to the same property, resident, lease, vendor or unit.

This lets Entrata be replaced or supplemented without changing every Campus Insights route or DTO.

### 7.4 Do not couple the PWA directly to Entrata

The React/TypeScript PWA should call Campus Insights C# REST APIs. Those APIs should read from the Campus data model and permission-aware semantic layer. The PWA should not receive Entrata API credentials and should not make a new Entrata request for each screen view, report filter or Winston question.

This is essential for rate control, consistent definitions, UX response time, auditability and the ability to swap the data source in the future.

---

## 8. Data products to prioritize for Campus Insights

The API should be evaluated by the business information it can support, not simply by the number of methods it exposes.

### 8.1 Portfolio and property foundation

**Required entities:** property, property ownership/management role, legal entity, university, P3 agreement, project, asset, market, building, unit type, floor plan, rentable unit, bed space, amenities, vendor and chart-of-account/AR-code dimensions.

**Potential Entrata coverage:** `getProperties`, `getPropertyUnits`, related unit-type/floor-plan/pricing methods, `vendors`, `arcodes`.

**Likely gap:** ownership share, investor, capital stack, P3 rights/obligations, development pipeline, asset-level return assumptions and investment underwriting are unlikely to be fully represented by ordinary PMS property/unit methods. These will likely need Campus-owned source data or other integrations.

### 8.2 Leasing and demand funnel

**Required entities:** lead, lead source, contact attempts, application, screening status, unit preference, lease offer, signed lease, renewal, cancellation, transfer, move-in and move-out.

**Potential Entrata coverage:** `leads`, `applications`, `leases`, `leasingcenter`, `communications`, `pricing`, `properties`, `propertyunits`.

**High-value analytics:** lead-to-tour conversion, tour-to-application conversion, application-to-lease conversion, source quality, response time, leasing pace, renewal conversion, lost demand, unit availability, rent/price realization and concessions.

**Important caution:** do not equate a current-state lead or lease record with a full lifecycle history. Ask for event or history data. Without it, conversion analysis can be biased by overwritten statuses and changed records.

### 8.3 Resident, lease and occupancy model

Student housing requires care about the difference between an apartment/unit and the individual rentable bed. A four-bedroom apartment may contain four separate bed contracts, roommates may have individual lease records, and one lease may associate multiple residents or guarantors. The business model must represent:

- Property → building → unit → rentable bed/space.
- Lease → resident(s), guarantor(s), roommates and occupants.
- Contracted occupancy versus physical occupancy.
- Scheduled move-in/out versus actual move-in/out.
- Vacant, available, leased, pending, notice, offline and down-unit states.
- Bed-level and unit-level availability.

Use the source identifiers but define Campus-owned normalized states. The definition of “occupied” must be a controlled KPI rule, not simply a string comparison on Entrata status.

### 8.4 Financial and collections data

This is likely the highest-value and one of the most important API coverage tests.

**Required financial data products:** AR charges, payments, adjustments, reversals, write-offs, resident balances, charge codes, deposits, concession treatment, scheduled rent, GL accounts, actuals, budgets, AP invoices, purchase orders, job costing and capital expenditures.

Entrata publicly lists AR code, AR payment, AR transaction and financial service groups. Third-party connector docs map `getLeaseArTransactions` to resident charges/payments and warn that some calculated balances depend on the period requested. Rent amounts in leases may depend on charge-code access. These details suggest that financial KPI calculations must be verified against Entrata-native reports and reconciled by a finance owner.

**Do not treat a lease rent field as the authoritative measure of revenue.** Distinguish contract rent, scheduled rent, billed charges, posted receipts, credits/concessions, delinquency, write-offs, cash receipts and recognized accounting revenue. Reconcile each measure to the relevant Entrata reports/ledger/GL.

### 8.5 Maintenance, turns and readiness

**Required records:** work order, work-order history, category, problem, priority, status, unit, vendor, assigned technician, scheduled/created/completed dates, parts/materials, invoice, inspection, make-ready checklist, turn status and lease move-in date.

**High-value outcomes:** prioritize open work orders by readiness risk, identify units likely to miss a move-in date, quantify days of make-ready delay, identify repeat failures, compare vendor response and cost, correlate maintenance with resident satisfaction and detect when a single problem has portfolio-level impact.

A work-order endpoint that only returns current state and weak update filters is not sufficient for reliable lifecycle monitoring. Ask for separate history endpoints, webhook coverage or a Data Share table that preserves changes.

### 8.6 Asset, development, P3 and investor data

Entrata may be a good source for property operations, but should not be assumed to be the authoritative source for:

- Ownership percentage and investment structure.
- Acquisition underwriting assumptions.
- Development budgets, construction draw schedules and project risk.
- P3 agreement obligations and university-specific service commitments.
- Debt covenants, capital stack, fund allocations and investor returns.
- Strategic expansion/market ranking and acquisition pipeline.

Those should be integrated as independent data products. Campus Insights' strategic value comes from linking property operations with capital, investment and institutional relationships—not from expecting Entrata to represent every business concept.

---

## 9. Mycroft: turning local row changes into actionable business events

### 9.1 The three-stage event model

Do not expose raw CDC rows directly to Winston. The process should be:

1. **Observed data change:** a source row changed between two Campus snapshots, a webhook arrived, or a Snowflake Stream showed a row change.
2. **Business event:** deterministic logic interprets the change in context (e.g., a lease moved to Current, a unit became unavailable, an invoice crossed an approval threshold).
3. **Actionable finding:** Mycroft evaluates relevance, materiality, urgency, confidence, user/role ownership and whether this is a new or ongoing issue.

The third layer should consolidate many row-level events into one finding. A single unit becoming unavailable may trigger one operations finding, not separate alerts to every person who can see the property.

### 9.2 Example event rules

| Business event | Source data | Trigger condition | Typical owner | Recommended handling |
|---|---|---|---|---|
| Leasing pace behind target | Leads, applications, leases, target | Signed bed count below target curve by configured threshold | Property/Regional Manager, Leasing | Forecast final occupancy and list required weekly leases |
| Lead response slipping | Leads/call logs | New lead has no qualifying contact after SLA window | Leasing Manager | Create follow-up task or notify responsible agent |
| Renewal risk concentration | Lease expirations, renewal offers and resident responses | Renewal conversion or accepted offers below expected band for a property/cohort | Regional Manager, Leasing | Segment by expiration week, floor plan, rent step and reason |
| Bed unavailable near move-in | Unit/bed status, work orders, scheduled move-in | Bed not ready by configured move-in buffer | Operations / Maintenance | Escalate blocker, vendor and owner; update readiness forecast |
| Work order aging | Work order and history | Open ticket exceeds category/priority-specific SLA | Maintenance Manager | Escalate, consolidate repeats and identify vendor backlog |
| Resident balance escalation | AR transactions, lease, resident | Past-due amount or age crosses an agreed threshold | Property Manager / Collections | Prepare prioritized review list; never autonomously apply legal action |
| Lease/AR mismatch | Lease schedule and AR transactions | Expected charges not posted or billing differs from approved lease terms | Property Accounting | Show discrepancy and prepare reconciliation case |
| Unusual concessions | Lease and pricing | Discount/concession exceeds policy or market band | Revenue Management / Regional | Explain comparable deals and quantify revenue impact |
| Vendor cost outlier | Work orders, invoices, vendor, property | Unit-cost or recurring repair cost exceeds comparable-property tolerance | Maintenance / Procurement | Identify repeated fault, vendor or asset issue |
| Forecast variance | Budget, actuals, contracts, pipeline | Actual-to-date or forecast deviates beyond threshold | Finance / Asset Manager | Explain drivers and produce action plan |

These are starting examples, not final thresholds. KPI owners must approve the definitions and tests.

### 9.3 Event metadata

Every actionable finding should store:

- `FindingId` (GUID public reference).
- `EventType`, `RuleId`, `RuleVersion`.
- Property, asset, unit/bed, lease and resident references as applicable.
- Source system, source IDs and integration run.
- Source timestamp and local observation timestamp.
- Data freshness / completeness status.
- Evidence facts and calculation components.
- Severity, confidence, materiality and urgency.
- Deduplication/correlation key.
- Responsible persona/role and escalation group.
- Recommended action, approval requirement and status.
- Outcome / resolution and any feedback.

This protects the credibility of Winston: it can explain why an alert exists and show the evidence, rather than inventing conclusions from the latest dashboard snapshot.

---

## 10. Security, AI permissioning, data rights and U.S. deployment

This is a major workstream, not a final checklist item.

### 10.1 Entrata's public API Partner Security Requirements

Entrata's published API Partner Security Requirements apply to third parties seeking to integrate through an Entrata API, webhook, data feed or related access mechanism. They call for an integration summary, description of data accessed/stored/transformed/cached/redistributed and retained/deleted, and declaration of planned AI/ML use.

They define AI/ML use broadly to include training, fine-tuning, model improvement, inferencing, classification, automated decisioning and similar capabilities. Entrata-derived data may not be used for AI/ML unless the use is clearly disclosed, contractually authorized and approved in writing. Unless expressly approved in writing, it may not be used to train, fine-tune, improve or validate generalized or public models.

For higher-risk third-party integrations the document identifies a tiered assurance model. Tier 3 triggers include sensitive PII, high-risk data writes, storage at scale, redistribution beyond the approved minimum and AI/ML use (subject to the standard's stated narrow-use conditions). The published standard calls for a current SOC 2 Type II or equivalent independent attestation for Tier 3. Campus should confirm the exact tier and evidence obligations with Entrata based on the actual data, access and deployment model.

Source: [Entrata API Partner Security Requirements](https://legal.entrata.com/api-data-security).

### 10.2 Implication for Winston, Mycroft and predictive analytics

If Campus Insights is an API partner or third-party service provider processing Entrata-derived data, even AI inference over the data may fall under Entrata's AI/ML use definition. It is not enough to promise that the LLM will not train on the data. The security document's definition includes inferencing, classification and automated decisioning.

Before a production AI feature uses Entrata-derived data, get written clarification/authorization for:

- LLM summarization and question answering over Campus records.
- Embedding generation and semantic/vector search.
- Classification and tagging.
- Predictive models, anomaly detection and forecasts.
- Agent reasoning and decision recommendations.
- Model training/fine tuning/evaluation (avoid unless expressly authorized).
- External model provider/subprocessor use, including the model provider, data flow, retention configuration and U.S. hosting arrangement.
- Retention of prompts, outputs, logs and cached source material.

A safe early architecture is to keep deterministic KPI calculations and rules in Campus-controlled code/SQL, with AI used to explain already approved findings. However, Entrata's definition includes inferencing on derived data, so this still requires contract interpretation and approval if the partner requirements govern the use.

### 10.3 Data minimization and PII

The security requirements state that data may only be used for the approved business purpose, collection and storage should be minimized, and data should not be sold, shared onward or combined with unrelated data for secondary use unless expressly authorized. They require least-privilege credentials, MFA for privileged access, encryption in transit and at rest, secure secrets, monitoring and incident response. A confirmed security incident must be reported to Entrata no later than 24 hours after confirmation under the published requirements.

For Campus Insights, the design should separate:

- Operational property/unit data that can often be used without resident PII.
- Resident-linked analytics requiring scoped access.
- Highly sensitive applicant/screening/financial details requiring stronger restrictions or exclusion.
- Aggregated KPI data that is still derived from Entrata data and may retain contractual restrictions.

Do not assume aggregated data is automatically unrestricted. The Entrata security document defines Entrata Data broadly enough to include derivatives that incorporate or could reasonably be used to rederive source data.

### 10.4 Data retention, termination and audit

The published partner security requirements say Entrata Data may be retained only as long as necessary for the approved service or documented legal obligations. On termination of the relationship for a Common Client, or on termination of the API Access Agreement/Entrata's written request, the partner must securely return or delete Entrata Data, including backup/archival lifecycle handling.

This matters for local CDC and event history. Retention periods for raw data, CDC change tables, audit events, vector stores, logs and derived datasets must be covered by the approved purpose and retention agreement.

### 10.5 U.S. Data Direct restrictions and the Campus Insights north star

The U.S. Product Terms contain a Data Direct section dated 17 March 2026. In addition to assigning the customer responsibility for exported-data security and allowing Entrata to impose technical limits, the section restricts use of Data Direct/exported data to replicate or emulate a functionally equivalent Entrata database, platform or service. It also restricts using exported data in combination with Entrata Confidential Information to deploy, train or operate a machine-learning model or AI agent.

These clauses are directly relevant to the proposed long-term Campus Insights direction. They do not, on their face, establish that Campus Apartments cannot build internal analytics, workflows or agents using its own business data. Equally, they should not be dismissed as boilerplate: the permitted boundary between customer-owned data, Entrata Confidential Information, internal analytics, AI agent operation and a functionally equivalent replacement platform needs to be interpreted against the actual MSA, product order and technical design.

Before selecting Data Direct as the main feed, obtain written guidance from Entrata and Campus counsel on at least four scenarios: (1) internal dashboards and KPI calculations; (2) AI inference and agents that use Campus records; (3) Campus-specific workflows that initiate approved actions in Entrata; and (4) a future Campus-owned module that could replace an Entrata capability. Keep the product architecture modular so the data-ingestion route can change if Data Direct terms are incompatible with a required use case.

Source: [U.S. Product Terms — Data Direct (17 March 2026)](https://legal.entrata.com/product-terms-and-conditions/usa-2023).

### 10.6 Developer agreement restrictions and long-term replacement risk

Entrata's publicly posted App Developer Interface Agreement is written for a third-party Developer building an Interfacing Application for Common Clients. It includes:

- API access limited to Common Clients.
- Restrictions on use of the API to build a product or service competitive with Entrata or the Interfacing Application.
- Limits on the number of calls.
- API access that can be changed or terminated under stated conditions.
- Entrata ownership of its APIs and derivatives/improvements.

This may not be the agreement under which Campus Apartments uses Entrata as a customer or Data Share licensee. It may not govern an internal Campus-developed PWA in the same way as a third-party commercial API integration. But if Campus Insights is developed by an outside party using API partner credentials, or becomes a product deployed for multiple Entrata common clients, this issue becomes critical.

**Required action:** obtain the executed Campus Apartments API access agreement, Data Share and/or Data Direct sales orders, Master Services Agreement and any partner/API amendments. Ask legal counsel to confirm the rights to extract, store, cache, transform, analyze, use in AI, maintain historical data and build new internal capabilities from Campus data. Obtain express written permission for future replacement use cases if needed.

Sources: [Entrata Developer Interface Agreement](https://commoncdn.entrata.com/legal/api/api_document_agreement.html), [Entrata API Partner Security Requirements](https://legal.entrata.com/api-data-security), [U.S. Product Terms — MSA signed after January 2023](https://legal.entrata.com/product-terms-and-conditions/usa-2023), [U.S. Product Terms — agreements signed before January 2023](https://legal.entrata.com/product-terms-and-conditions/usa-before-2023).

---

## 11. Long-term assessment: could Campus Insights replace Entrata?

### 11.1 Technically possible is not the same as commercially or operationally likely

A capable engineering team can build a property-management application. But a holistic replacement for a mature PMS has to be more than an attractive user interface and a set of analytics screens.

At minimum, a replacement would need to support or integrate reliably with:

- Property, building, unit, bed and rentable inventory management.
- Leasing CRM, prospect capture, communications, tours, applications, screening and leasing approvals.
- Lease generation, signatures, changes, renewals, cancellations, transfers, move-in and move-out.
- Resident, guarantor, roommate and occupant management.
- Rent schedules, charge codes, concessions, deposits, ledgers, AR, collections and payment processing.
- Accounting, general ledger, AP, invoice processing, budgeting, job costing, reporting and month-end close.
- Maintenance, service requests, inspections, vendors, parts, turns and facilities management.
- Resident/prospect portals, notifications, documents, communications and service history.
- Integration with payment processors, screening providers, banks, accounting, identity, access control, university systems and data partners.
- Audit trails, security permissions, data retention, and applicable U.S. federal, state and local regulatory and legal requirements.
- Migration, historical reconstruction, data reconciliation, operational continuity and customer support.

Entrata already has product capabilities across much of this landscape. Even if Campus Insights offers a better executive/operations experience, that alone does not justify recreating all underlying transaction and accounting capability.

### 11.2 What Campus Apartments may rationally want to own

There are business capabilities where Campus-specific ownership can be more valuable than generic PMS functionality:

- Cross-property student-housing operational model and KPIs.
- Bed-level performance and market-specific leasing intelligence.
- Campus, university and P3 obligations/relationships.
- Investment underwriting linked to operating actuals.
- Development and acquisition diligence.
- Portfolio-wide forecast and capital allocation.
- Cross-property staffing, unit-turn and maintenance optimization.
- Proprietary workflows that combine asset, operational and financial data.
- Mycroft monitoring and agent orchestration.
- Decision audit and organizational knowledge capture.

Those are good areas for Campus Insights to own regardless of whether Entrata remains the transaction system.

### 11.3 Why a complete replacement is unlikely in the near term

Factors that reduce the likelihood:

1. **Existing sunk investment:** Campus has invested in Entrata and has a dedicated integration leader.
2. **Switching cost:** operational retraining, parallel run, data migration, integrations and process changes would be substantial.
3. **Risk:** leasing, rent billing, collections, payments and accounting failures affect residents, property cash flows and compliance.
4. **Coverage:** a complete PMS contains a wide breadth of functions not yet in the Campus Insights product scope.
5. **Vendor integration:** Entrata already connects to ecosystem partners; replicating every integration is expensive.
6. **Maintenance burden:** the product must support constant product change, security updates, new integrations, legal changes and customer support.
7. **Focus:** Campus Insights can produce more measurable value with lower risk by improving decisions and operational execution first.
8. **API/data rights:** public partner terms may restrict building a competitive product from API access unless the appropriate customer/partner rights are negotiated.

Factors that could increase the likelihood:

1. Entrata cannot provide essential operational/financial data even through Data Share or a negotiated export arrangement.
2. API rate limits, contract pricing or vendor restrictions materially prevent Campus from getting the value it needs.
3. A material cost increase, service problem or strategic product limitation changes the economics.
4. Campus grows or changes its ownership/P3 model enough that a generic PMS becomes a strategic constraint.
5. Campus develops a dedicated product organization, sustained investment capacity and executive sponsorship.
6. The business proves that one or more differentiated workflow modules produce a measurable advantage and can be migrated with low risk.
7. Entrata itself supports a negotiated coexistence, carve-out or transition model.

### 11.4 Better north star: own the decision and operating layer first

The strongest target is not “replace Entrata with Campus Insights.” It is:

> **Campus Insights becomes the Campus-owned operating intelligence and workflow platform, with a vendor-neutral data model and the ability to integrate with Entrata or another system of record. Campus controls the strategic metrics, operational workflows, task orchestration, forecasting, agent behaviour and evidence trail. It can progressively internalize selected capabilities where Campus has a genuine differentiating advantage.**

This creates value now and strategic optionality later.

### 11.5 A phased path from overlay to selective system ownership

| Phase | Approximate horizon | Product role | Entrata role | Gate to advance |
|---|---|---|---|---|
| 0. Data access proof | 0–3 months | Prove extraction, canonical model and reconciliation | Full system of record | Data Share/API scope, contract approval, quotas and sample data proven |
| 1. Intelligence overlay | 3–9 months | Dashboards, KPIs, alerts, forecasting, Winston | Transaction and financial record | Business adoption; measured time savings and decision improvements |
| 2. Workflow and agent layer | 9–18 months | Case management, tasks, approvals, agent investigations and approved write-back | System of record; Campus orchestrates work | Audit, permissions, error handling, integration stability and positive ROI |
| 3. Campus-owned differentiated workflows | 18–36 months | Own selected cross-property/student-housing workflows and orchestration | Remains core transactional authority for overlapping data | A clear business case and bounded capability with low migration risk |
| 4. Selective module migration | 3–5 years | Parallel-run and potentially take over carefully chosen modules | Retained for core ledger/leases/critical transactions | Proven reliability, reconciled parallel operation, vendor/legal clearance and approved cutover |
| 5. Full PMS replacement assessment | 5–10 years | Evaluate full operating platform only if strategic economics justify it | May remain, be reduced or be replaced | Independent TCO case, deep product maturity, integration plan, compliance and executive mandate |

The horizons are indicative planning bands, not delivery commitments.

### 11.6 Which modules could be candidates for Campus ownership?

The selection test should be: **Is this a strategic capability unique to Campus Apartments, does Entrata fail to provide it adequately, can Campus build/support it at lower whole-life cost, and can it operate safely alongside the incumbent system?**

| Capability | Candidate level | Why |
|---|---|---|
| Portfolio KPI definitions and semantic layer | Very high | Differentiates Campus decision-making without duplicating transaction records |
| Asset/market/P3/investment data model | Very high | Likely extends beyond core PMS data model |
| Forecasting and cross-property optimization | Very high | Campus-specific advantage from proprietary data and operating knowledge |
| Mycroft event monitoring and workflow orchestration | High | Can sit above Entrata and other systems; central part of Campus Insights differentiation |
| Unit-turn readiness management | High | Cross-team task flow may be differentiated, but core work order remains in Entrata initially |
| Capital-project and acquisition workflows | High | Not necessarily core PMS functions; strategic portfolio-level process |
| Operational task/case management | Medium–high | Can be owned if it synchronizes reliably with Entrata and preserves audit |
| Leasing CRM / lead management | Medium | Core functionality is mature and Entrata may already cover it; only replace for clear differentiation |
| Work orders / maintenance system | Medium | Valuable operational capability, but requires strong mobile/vendor/asset workflow and history |
| Lease contract execution | Low initially | High legal/operational risk and deep integration with payments, accounting and resident portal |
| Resident ledger and payment processing | Very low initially | Mission-critical, compliance, payment provider and accounting dependencies |
| Full GL/AP/accounting | Very low initially | High financial-control and audit burden; better to integrate unless there is compelling reason |

---

## 12. Quantifying near-term value without overstating ROI

There is no internal baseline in the information provided. The value case should therefore be measured in a pilot rather than assumed.

### 12.1 Reporting and decision productivity

Potential measurements:

- Hours each analyst/manager spends downloading, combining, reconciling and formatting reports.
- Time from month-end close to trusted portfolio reporting.
- Number of different Excel reports and duplicate KPI definitions retired.
- Number of manual cross-checks needed to validate lease, bed, AR or work-order metrics.
- Time to answer an executive/property question.
- Number of decisions/actions produced per report cycle.

Illustrative annual capacity value:

| Users | Hours saved per week each | Loaded hourly cost | Annual capacity released |
|---:|---:|---:|---:|
| 15 | 1.0 | $50 | $39,000 |
| 25 | 1.5 | $60 | $117,000 |
| 40 | 2.0 | $70 | $291,200 |

Formula: `users × weekly hours saved × loaded hourly cost × 52`.

These are planning sensitivities only. Released capacity is not automatically cash savings; it may be reallocated to more valuable work. Actual values need to be measured with participating users.

### 12.2 Occupancy and leasing outcomes

A small improvement in bed occupancy or leasing pace may be economically important. But an occupancy uplift cannot be attributed to Campus Insights without a credible comparison and the relevant rent, billing and ownership data.

For illustration only, at a $928 monthly advertised rent per bed (market reference from the previous market research), across 20,000–25,000 beds, a 0.25 percentage-point improvement in occupied beds would represent 50–62.5 additional bed-equivalents. At 12 monthly periods, the gross scheduled-rent equivalent would be approximately $557,000–$696,000 annually. A 0.5-point improvement would be approximately $1.11M–$1.39M; a 1.0-point improvement approximately $2.23M–$2.78M.

This is not Campus Apartments revenue, incremental NOI, profit or guaranteed benefit. It assumes full-year billing at one marketwide advertised rent, and ignores rent differences, leases shorter than 12 months, concessions, collection, managed/owned distinctions, ownership percentages, timing, costs and attribution. Use Campus actual data to rebuild the model.

### 12.3 Turn readiness and maintenance value

Build a property-by-property model with:

`Avoided readiness loss = beds/units made ready earlier × daily net rent equivalent × days recovered`

Then subtract incremental labour, materials, vendor cost and any compensating operating costs. Report gross rent-at-risk avoided separately from NOI/cash impact. Measure actual days recovered in a pilot against a matched cohort or prior comparable season.

### 12.4 Financial reconciliation value

The financial opportunity is not just reducing report preparation. Campus Insights can potentially detect:

- Lease charge schedule differs from approved lease terms.
- Missing or duplicated charges.
- Unexpected concessions or fee waivers.
- Late/unapplied payments and reversals.
- AR code mapping changes.
- Financial actuals diverging from budget/forecast.
- Maintenance and capital costs exceeding assumptions.

Finance must own definitions and validation. Campus Insights should never become the source of truth for accounting balances unless it has been formally designated and audited for that role.

---

## 13. Recommended short-term implementation plan

### 13.1 First 30 days: data access and contract discovery

**Business/technical owner:** Entrata integration Director, supported by Finance, Operations, Leasing, IT/Security and Campus Insights.

Deliverables:

1. Obtain the Campus Apartments' executed Entrata MSA or legacy U.S. license agreement, API access agreement, Data Share/Data Direct sales orders, statements of work and amendments.
2. Confirm whether Data Share and/or Data Direct is licensed and for which properties/modules.
3. Obtain the complete Campus-specific API method/permission matrix.
4. Create a dedicated read-only interface user for proof-of-concept access, with a limited set of representative properties.
5. Capture sample payloads, all response headers and error/throttle behaviour for key methods.
6. Obtain the actual minute/hour/day/week (if any) quota schedule, scope and reset rules from Entrata.
7. Confirm webhooks and available event catalog.
8. Confirm AI/ML, data retention, U.S. hosting and subprocessor approvals.
9. Identify the finance-approved Entrata reports to reconcile against.
10. Create a field-by-field coverage and data-quality matrix.

**Go/no-go:** do not move to production-scale extraction until data rights, AI usage, access scope and rate limits have been clarified.

### 13.2 Days 30–60: extraction proof and model validation

Build a small C# ingestion service to extract the following priority datasets for 2–4 representative properties:

- Properties.
- Units/bed spaces and floor plans.
- Leads and applications.
- Leases and resident relationships.
- AR codes and lease-level AR transactions.
- Work orders and available history.

In parallel, test Data Share and Data Direct for financial, broad historical and incremental operational data.

Deliverables:

- Raw payload archive with extraction metadata.
- SQL Server staging schema.
- Row-hash upsert logic and source ID crosswalk.
- Endpoint-level scheduler and rate-limit monitor.
- Initial BIGINT/GUID data model.
- Source-to-target reconciliation report.
- Explicit list of fields unavailable, null, inconsistent or requiring Data Share/other systems.
- A small set of tested KPIs: prelease pace, beds available, signed leases, lease expirations, AR aging and open work-order aging.

**Go/no-go:** every KPI must reconcile within an agreed tolerance to Entrata or another approved finance/operations source.

### 13.3 Days 60–90: CDC and first Mycroft signals

Enable SQL Server CDC on the canonical tables needed for pilot events. Add webhook and/or Data Share/Data Direct change-feed handling if supported and contractually permitted. Build Mycroft rules for a small number of measurable events:

1. Leasing pace behind target.
2. Bed/unit not ready before scheduled move-in.
3. Work order beyond SLA.
4. Lease/AR mismatch.
5. Renewal offer approaching deadline without action.

Winston should display the evidence, definition, freshness, owner, impact estimate and recommended next step. Keep all Entrata writes disabled until an approved write workflow has been tested. Initially, actions can be created as Campus Insights tasks.

**Pilot success criteria:**

- Source extraction succeeds at the target cadence within actual rate limits.
- Required fields are materially complete for the pilot use cases.
- KPI reconciliation meets agreed tolerances.
- Stale data is surfaced clearly.
- Mycroft produces useful findings with low false-positive rates.
- Users act on the findings and record outcomes.
- Report preparation time and decision latency improve measurably.

### 13.4 First 90-day architecture decision

At the end of the pilot, choose the primary ingestion architecture:

- **Data Share or Data Direct first:** select the product that delivers the required coverage, cadence, permissions and cost under Campus Apartments' actual agreement.
- **Webhook + API hybrid:** if important event types have reliable event pushes and detail read APIs.
- **API polling first:** only if the endpoint coverage and quota measurements support the required freshness at acceptable operating cost.
- **Hybrid Data Share/Data Direct + API + other source systems:** likely the best long-term design, subject to the product-specific usage terms.

---

## 14. Entrata discovery questions: ready-to-use checklist

The following is intended to be used in a working session with the Entrata integration Director and Entrata account/API team.

### 14.1 Data Share and Data Direct

- Which agreement governs Campus Apartments: the U.S. Master Services Agreement or a legacy U.S. License Agreement, and when was it executed?
- Does Campus Apartments currently license Entrata Data Share?
- Does Campus Apartments currently license Entrata Data Direct?
- Are the applicable products licensed under Entrata Core, and which legal entities/properties are in scope?
- What is the price to enable or expand Data Share and Data Direct, including implementation, consulting, support and volume-based charges?
- For Data Direct, what push frequencies can Campus select, and what is the measured end-to-end latency from Entrata transaction to delivered data?
- What destination/transport is used by Data Direct, and can it deliver to a Campus-controlled U.S. data environment?
- Is the mechanism a Snowflake Secure Share, a scheduled replication into Campus Snowflake, a managed data pipeline or something else?
- Which schemas/tables/views are made available?
- Can the customer receive a data dictionary and lineage map?
- What is the source refresh cadence by table/domain?
- Are changes appended, merged or fully refreshed?
- Can Campus create Streams on shared objects?
- Is `CHANGE_TRACKING` enabled by Entrata on shared tables/views?
- What is the change-retention window?
- Are deletes and record removals available as change events?
- What history is available for leases, AR, work orders and resident records?
- What are the per-day query, compute, row and processing caps?
- What happens when a Data Share limit is reached?
- Can the data be copied into Campus-owned SQL Server or another warehouse for the approved internal purpose?
- Are there any limitations on AI/ML analysis, derived insights or retention?

### 14.2 API endpoints and throttling

- Please provide the full current OpenAPI specification/export for Campus Apartments' API tenant and the complete method list, not just the public documentation landing page.
- Which methods are enabled today, by API user and property?
- What methods can be enabled without additional licence or fees?
- Which methods are read-only; which permit writes?
- What are the actual minute, hour and day quotas for each method/service and credential?
- Is there any weekly or rolling 7-day cap?
- Are limits per endpoint, service, property, API user, organization or global?
- Are the limits visible in response headers? Please provide a sanitized example.
- What request/page sizes and pagination patterns apply?
- Does a multi-property request count as one call or multiple units of quota?
- Which methods support modified-since or other incremental date filters?
- Do those filters account for changes to every returned field?
- Which methods return source last-modified timestamps?
- Which endpoints return status history or change history?
- How are deletes, merges and inactive records represented?
- Are large historical exports available as a one-time backfill?
- Can Entrata raise quotas for a documented internal analytics workload?

### 14.3 Webhooks and events

- Which webhook types are available to Campus Apartments today?
- Which events cover leads, applications, leases, residents, move-ins/outs, pricing, AR transactions and maintenance?
- Are the event payloads snapshots, deltas or IDs requiring a follow-up API read?
- What are the delivery guarantees, retry rules and ordering guarantees?
- Is there a unique event ID and event timestamp?
- Can failed events be replayed?
- Can event subscriptions be scoped to particular properties and event types?
- Is the feature included in Campus' current agreement or separately priced?
- Are webhooks available in a sandbox/test tenant?

### 14.4 AI, data use and security

- Does Entrata treat Campus Insights as an internal customer application or an API Partner/third-party integration?
- Does the API Partner Security Requirements policy apply to the proposed architecture?
- Is AI summarization/inference over Campus Apartments' own Entrata data permitted under the existing agreement?
- What written approvals are required for LLM inference, embeddings, predictive analytics, AI agents and automated decisioning?
- Which model providers and U.S. cloud regions can be used for this internal application?
- Which third-party developers, support vendors and subprocessors may access Entrata data, and what notices, approvals or additional controls are required?
- What security assurance (SOC 2 Type II or equivalent) is required for this use?
- What are the retention/deletion rules for the local staging warehouse, CDC tables, model context, embeddings and logs?
- May Campus retain its own derived KPI history after termination of the Entrata integration?
- What are the restrictions on building Campus-owned workflows that could overlap with Entrata modules?

### 14.5 Long-term coexistence and data rights

- Does Entrata support a customer-owned workflow/analytics layer that reads Data Share and writes approved transactions through APIs?
- Can Campus maintain a vendor-neutral canonical data model and export its own data and derived metrics?
- What are the restrictions if Campus builds selected internal workflow modules that overlap with Entrata functionality?
- Is there a contract mechanism for a Campus-owned product to continue operating if Campus later replaces specific Entrata modules?
- What data can be exported upon termination, in what format and with what historical depth?
- What transition assistance and fees apply if Campus moves properties or modules away from Entrata?

---

## 15. Decision framework and recommended position

### 15.1 Immediate decision

Approve a time-boxed **Entrata Data Access and Integration Proof** with a clear goal:

> Determine whether Campus Apartments' existing Entrata investment can supply the operational and financial data required by Campus Insights at the right coverage, cadence, cost and contractual permission level.

This is a lower-risk decision than approving a full PWA or replacement programme immediately.

### 15.2 Recommended architectural principle

**Build Campus-owned intelligence on top of Entrata, but do not make Campus Insights dependent on Entrata as a permanent technology assumption.**

The data model, business definitions, event rules, APIs, roles, audit records and PWA experience should be vendor-neutral. Entrata should be one adapter. This is not an argument to replace Entrata now; it is a way to avoid having Campus Insights become an Entrata-specific reporting skin that cannot evolve.

### 15.3 Recommended product positioning

**Campus Insights is the Campus-owned operating intelligence and workflow platform for student housing. It unifies portfolio data, identifies business conditions, forecasts outcomes and helps teams coordinate action. It integrates with Entrata as the current system of record and supports future flexibility across systems and business models.**

### 15.4 Why this approach is commercially stronger

It avoids asking Campus leadership to write off an existing Entrata investment. It creates value around the existing investment, respects the Director's integration mandate, gives managers and executives a common information model, and produces measurable results earlier. At the same time, it builds Campus-owned IP and a vendor-independent platform that could support future expansion, selective module ownership or even a future system transition if the economics justify it.

### 15.5 Final assessment

The strongest near-term opportunity is not to extract every possible Entrata field at the highest possible frequency. It is to identify the **smallest trusted data products that unlock important decisions**, then acquire them through the most economical and permitted path.

The first Entrata conversation should therefore focus on Data Share versus Data Direct, event/webhook coverage, exact API quotas, data fields, update semantics, permissions and the contract governing AI, internal product development and any future module replacement.

Once those are clear, the technical solution is straightforward to phase: ingest, normalize, reconcile, capture local changes, derive business events, build Mycroft/Winston experiences and gradually add governed actions. That delivers a useful Campus Insights product without trying to replace a mature PMS before the company has a reason to do so.

---

## 16. Source register and research limitations

All sources below were accessed or reviewed on 11 December 2026 unless a page indicates otherwise. Vendor and connector documentation are useful but are not substitutes for Campus Apartments' executed agreements or raw tenant responses.

### Entrata official sources

1. [Entrata API documentation](https://docs.entrata.com/api/documentation) — public API overview, RPC service groups, API-key access, Mountain Time default and minute/hour/day throttling.
2. [Entrata API documentation URL supplied by the project sponsor](https://docs.entrata.com/api/v1/documentation#/properties/properties) — specific properties API documentation entry point.
3. [Entrata Business Intelligence and Data Share](https://www.entrata.com/products/business-intelligence) — Entrata BI and Data Share overview; public description of external BI/data-warehouse use.
4. [U.S. Product Terms — Master Services Agreements signed after January 2023](https://legal.entrata.com/product-terms-and-conditions/usa-2023) — current U.S. terms, including Data Share (updated 10 June 2025) and Data Direct (dated 17 March 2026), product availability, implementation, limits, export responsibilities and Data Direct use restrictions.
5. [U.S. Product Terms — agreements signed before January 2023](https://legal.entrata.com/product-terms-and-conditions/usa-before-2023) — legacy U.S. agreement terms, including Business Intelligence/Data Share and Data Direct; verify which agreement governs Campus Apartments.
6. [Entrata Standard Professional Services Terms](https://legal.entrata.com/professional-services-terms-and-conditions-standard) — BI/Data Share implementation assumptions and nightly BI dashboard update description.
7. [Entrata API Partner Security Requirements](https://legal.entrata.com/api-data-security) — third-party API partner obligations, AI/ML use, data handling, assurance tiers, incident notice, retention and subprocessor controls.
8. [Entrata App Developer Interface Agreement](https://commoncdn.entrata.com/legal/api/api_document_agreement.html) — public developer agreement template, call limits, API use restrictions, competitive-product restriction, termination and IP provisions. Verify against the actual Campus contract.
9. [Entrata Partner Ecosystem](https://www.entrata.com/partners) — partner programme, developer tools, sandbox, API documentation and webhooks.

### Independent connector/integration references

10. [Propexo Entrata API reference index](https://docs.propexo.com/api/reference/entrata/) — third-party normalized connector coverage across properties, units, leads, leases, residents, AR, maintenance, vendors and other records.
11. [Propexo Entrata rate-limit notes](https://docs.propexo.com/pms-guidance/entrata/important-notes) — per-API/per-credential minute, hour and day rate-limit observations. Not the Campus Apartments contract.
12. [Propexo properties](https://docs.propexo.com/api/reference/entrata/properties/get-all-properties/) — field mapping from `properties/getProperties` and Entrata-specific null/not-hydrated observations.
13. [Propexo units](https://docs.propexo.com/api/reference/entrata/units/get-all-units/) — field mapping from `propertyunits/getPropertyUnits` and unit attribute availability observations.
14. [Propexo leases](https://docs.propexo.com/api/reference/entrata/leases/get-all-leases/) — field mapping from `leases/getLeases`; notes on rent dependency on AR-code access and transaction-derived balances.
15. [Propexo residents](https://docs.propexo.com/api/reference/entrata/residents/get-all-residents/) — field mapping from `customers/getCustomers` and related resident information.
16. [Propexo service requests](https://docs.propexo.com/api/reference/entrata/service-requests/get-all-service-requests/) — `maintenance/getWorkOrders` fields and warning about partial update-date filtering.
17. [Propexo resident payment](https://docs.propexo.com/api/reference/entrata/billing-and-payments/get-a-resident-payment-by-id/) — `artransactions/getLeaseArTransactions` transaction field mapping.
18. [Resi Entrata API access guide](https://docs.getresi.com/user-guides/how-tos/entrata-api-access) — example of dedicated API user, property scope and per-method access enablement.

### Snowflake official sources

19. [Snowflake Secure Data Sharing](https://docs.snowflake.com/en/user-guide/data-sharing-intro) — provider/consumer model and read-only shared data.
20. [Snowflake Create and configure shares](https://docs.snowflake.com/en/user-guide/data-sharing-provider) — Streams on shared objects and provider-side change-tracking requirements.
21. [Snowflake triggered tasks](https://docs.snowflake.com/en/user-guide/tasks-triggered) — tasks triggered by stream changes and support for Data Shares.

### Limitations of this research

- The public Entrata API documentation is an interactive OpenAPI experience. The public source list exposes service groups and paths, but the full Campus Apartments tenant-specific method permissions, payloads, quotas and schemas are not public.
- The exact request and response schema for `properties/properties` should be exported from Entrata's current interactive documentation or developer portal by the Campus Apartments integration team. This report does not invent parameter names, pagination fields or payload shapes not established in public evidence.
- Public connector references describe the third party's normalized mapping of Entrata, not necessarily every field available in the raw Entrata API. Field gaps must be tested with Campus Apartments credentials.
- Entrata Data Share's exact implementation, tables, refresh cadence, change-tracking configuration and deletion semantics for Campus Apartments are unknown.
- The developer interface agreement and API Partner Security Requirements must be checked against the exact executed Campus customer/API/data-share documents. This report is technical/business research, not legal advice.
- The 5–10 year probability ranges are informed planning judgments, not externally validated forecasts.
- No internal Campus Apartments data, rate limits, contract values, system diagrams, KPI baselines or Entrata exports were available for this research.

---

## Appendix A — Suggested endpoint validation test plan

Run this test set against a small set of representative properties and a non-production credential where possible.

| Test ID | Service/method | Test | Expected evidence |
|---|---|---|---|
| API-001 | `status` | Confirm health endpoint and error semantics | Stable response, latency, service health/error behaviour |
| API-002 | `properties/getProperties` | Extract all permitted properties | Property IDs, counts, hierarchy, address/metadata, property scope |
| API-003 | `propertyunits/getPropertyUnits` | Extract all units/beds for 2–4 properties | Unit counts, identifiers, bed representation, physical fields, availability |
| API-004 | `leads/getLeads` | Create/update a test lead and query it | Create/update fields, source timestamps, pagination, update filters |
| API-005 | `applications` | Query application records and lifecycle data | Statuses, relationships, decision timestamps, PII restrictions |
| API-006 | `leases/getLeases` | Test pending/current/cancelled/renewed lease examples | Lease fields, linked residents, status changes, move-in/out, rent fields |
| API-007 | `customers/getCustomers` | Query resident, guarantor and former resident test cases | Identity joins, PII, statuses, deletion/merge behaviour |
| API-008 | `arcodes` | Get all AR codes for multiple properties | Code, description, property scope, effective dates, mapping |
| API-009 | `artransactions/getLeaseArTransactions` | Query a lease over known dates | Charges, payments, credits, reversals, balance-window semantics, history depth |
| API-010 | `maintenance/getWorkOrders` | Create/update/close a test work order | Fields, status history, updated-date filter reliability, linked vendor/unit |
| API-011 | `leasingcenter/getCallLogs` | Extract call logs for a known date period | Call IDs, time zones, outcomes, lead/agent association |
| API-012 | `financial` | Obtain the complete current financial method list and sample payloads | GL/AP/budget/job-costing/trial-balance coverage and reconciliation |
| API-013 | all sampled methods | Record response headers and deliberately approach test quota | Actual minute/hour/day limits and reset semantics; no production load test without approval |
| API-014 | all sampled methods | Page through a complete scope and compare totals | Page sizes, record count, duplicates, ordering, completeness |
| API-015 | selected methods | Update a record in Entrata and query incrementally | Which fields drive modified date filter; missed update detection |
| API-016 | selected methods | Deactivate/delete/merge a test record | Tombstone/delete semantics and full-reconciliation handling |
| API-017 | webhooks | Trigger enabled test events | Payload, auth, retry, ordering, replay, event IDs |
| API-018 | Data Share | Compare shared rows to Entrata reports/API | Table coverage, cadence, row-level changes, delete handling, reconciliation |
| API-019 | Data Share | Test consumer Stream and triggered task | Provider change tracking, Stream semantics, delivery latency |
| API-020 | AI/security | Review approved data flow and use cases | Written AI/ML approval, subprocessor and geography approval, retention rules |

### Minimum acceptance criteria for the extraction proof

- Every pilot business entity has a stable source key and property relationship.
- Every high-priority KPI has documented lineage to its raw data and approved definition.
- Repeated extraction does not create duplicate records or artificial updates.
- Incomplete/failed pages are detected and do not trigger false deletes.
- API quota use is visible and can be budgeted by service/method.
- Source freshness is measured separately from local processing time.
- Work-order and lease history gaps are explicitly documented.
- Financial measures reconcile to approved Entrata reports.
- PII access is restricted to approved roles and fields.
- AI/ML processing is disabled until appropriate written approval is received.

## Appendix B — Recommended data freshness labels in the PWA

Every chart, finding and conversational answer should show data freshness in a consistent way:

- **Live event:** received from an Entrata webhook or an enabled source event stream; still subject to source delivery latency.
- **Near-real-time observed:** record was newly observed in a frequent API poll; not proof of exact upstream change time.
- **Recently synchronized:** source data landed in a scheduled incremental or Data Share refresh.
- **Daily snapshot:** last successful broad daily refresh.
- **Stale:** age exceeds the agreed service-level expectation for that data product.
- **Unknown:** source does not expose reliable update metadata or the last extraction could not prove completeness.

Winston must not say “Entrata changed this at 10:02” when the only evidence is that Campus Insights observed a different value at 10:30. Use wording such as “Campus Insights detected this change in the 10:30 synchronization; the exact Entrata change time is not available.”

## Appendix C — Recommended strategic guardrails

1. Entrata is the system of record until Campus Apartments explicitly changes that decision.
2. Campus Insights owns definitions, analytics, findings, tasks, workflow orchestration and the semantic model.
3. All source access is centralized in the integration service.
4. Every source record has an auditable source identity and freshness state.
5. No PII is copied or exposed unless required for an approved business purpose.
6. No LLM, predictive model or agent processes Entrata-derived data until approved contractually and technically.
7. No autonomous write-back for leases, residents, money, legal status or other high-impact records.
8. All write-back actions are authorized, scoped, idempotent and audited.
9. Campus Insights remains source-system neutral and supports multiple adapters.
10. Full Entrata replacement requires a separate executive investment case; it is not an implied consequence of building the PWA.

---

*End of report.*
