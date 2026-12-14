import type { Capability } from './next'
import type { Point } from './content'
import type { DetailBlock, DetailTable, Tile } from './engines'

/**
 * The words of the About site's Entrata page, as data: how Campus Insights is planned to work alongside Entrata as a customer's system of record.
 * Source: docs/CampusInsights_Entrata_Integration_and_Long_Term_Platform_Strategy_US_Only.md, which cites Entrata's public documentation, product terms and
 * security requirements (read on 11 December 2026). Everything about Entrata is a statement from that public material; what a particular customer is entitled
 * to, has enabled or is limited by comes from their own agreement and is always something to confirm, never assumed. Nothing here is built against a real
 * system: the demonstration never connects to any company's system, and every Entrata step is labelled Proposed unless the receiving end already exists.
 * It never names a customer and never describes how any real company runs its operations. `src/gates/aboutEngines.test.ts` checks this file.
 */

export const POSITION: readonly Tile[] = [
  { title: 'Additive, never in the way', text: 'Entrata keeps doing what it does: leases, residents, charges, payments, work orders and the accounting. Campus Insights reads from it and helps people act on what it finds.' },
  { title: 'Entrata stays the system of record', text: 'Nothing in this plan changes that, and nothing in it depends on it changing. The numbers that matter are Entrata’s numbers, reconciled to Entrata’s own reports.' },
  { title: 'Every door the customer has', text: 'Reports and exports, the API, webhooks, Data Direct and Data Share on Snowflake. We plan to use each one wherever it is the best fit, and to commit to all the data sources the customer’s agreement makes available.' },
  { title: 'We ask first, and write it down', text: 'Before we store data at scale, or let any model near it, we get written clarity from Entrata and the customer. Entrata’s terms are the rule, and we design to them.' },
]

export const DIVISION: DetailTable = {
  caption: 'Who is responsible for what, in the near term',
  head: ['Layer', 'What it does', 'Who does it'],
  rows: [
    ['Transactions', 'Official leases, residents, units, charges, payments, work orders and financial postings.', 'Entrata'],
    ['Getting the data out', 'Reliable, polite extraction: quotas, schedules, retries, reconciliation.', 'Campus Insights’ integration service, with the customer’s Entrata integration owner'],
    ['A shared model', 'One set of definitions across Entrata and the other sources: capital, partnerships, ownership, projects.', 'Campus Insights'],
    ['Decision intelligence', 'Measures, forecasts, findings and explanations.', 'Campus Insights, with Mycroft and Winston'],
    ['Role-specific experience', 'Home, charts, tools, actions and approvals for each role.', 'Campus Insights'],
    ['Approved actions back', 'Work that must land in Entrata goes through its supported interfaces, after a person approves.', 'Entrata receives; a person approves'],
  ],
}

export interface Door { name: string; tag: string; text: string; use: string }

export const DOORS: readonly Door[] = [
  { name: 'Reports and scheduled exports', tag: 'Entrata reporting', text: 'The reports Entrata already produces, including scheduled exports and custom extracts, and the finance reports the business already trusts.', use: 'The reference we reconcile against, and the way in for anything the other doors do not carry.' },
  { name: 'The API', tag: 'Targeted reads and approved writes', text: 'Entrata’s documented services for properties, units, leases, customers, leads, applications, accounts receivable, maintenance, pricing, vendors and more.', use: 'Targeted records and gaps, and the only door for approved write-back.' },
  { name: 'Webhooks', tag: 'Events as they happen', text: 'Entrata’s partner ecosystem includes webhooks, so a change can announce itself.', use: 'A fast signal for the events that matter. Each signal is checked against the record before anyone is told.' },
  { name: 'Data Direct', tag: 'Scheduled data push', text: 'A data-access product for complex reporting and analytics, where the customer chooses how often data is pushed.', use: 'A scheduled bulk feed, if the customer holds it and its terms suit the use.' },
  { name: 'Data Share on Snowflake', tag: 'The broadest door', text: 'Entrata’s business intelligence and data sharing, delivered through Snowflake to the customer’s preferred BI tool or data warehouse.', use: 'Our first choice for the broad baseline and for ongoing bulk data, where the customer is entitled to it.' },
]

export const BENEFITS: readonly Point[] = [
  { icon: 'chart', title: 'More from the Entrata investment', text: 'The data the business already pays to keep in Entrata gets read every day, by every role, in a form built for the decision in front of them.' },
  { icon: 'flow', title: 'Problems caught early', text: 'Pace, readiness, collections and work-order ageing are watched continuously, so people hear about a slip when it starts.' },
  { icon: 'layers', title: 'Beyond what a property system holds', text: 'Entrata’s operations sit beside capital projects, university partnerships, ownership and legal dates, which no property system is meant to carry.' },
  { icon: 'badge', title: 'One set of numbers', text: 'A figure means the same thing on every screen and in every answer, and it reconciles to the source reports.' },
  { icon: 'data', title: 'A data-quality mirror', text: 'When a field is blank or inconsistent in the source, a finding says so, and the people who maintain it can fix it at the source.' },
  { icon: 'users', title: 'More people using the data', text: 'Sixteen role workspaces put the same facts in front of people who would never open a report builder.' },
]

export const CONDUCT: readonly string[] = [
  'Read first. The first version only reads, and the first actions are tasks inside Campus Insights.',
  'One integration service is the only thing that ever calls Entrata. No screen, and no question put to Winston, goes to Entrata directly.',
  'Least privilege: a dedicated, read-only interface user, limited to the properties and methods the customer’s integration owner enables.',
  'A call budget per service, an emergency reserve, backing off when asked to slow down, and no backfill that crowds out the daily work.',
  'Secrets stay in a vault, never in the browser or the repository.',
  'No resident personal data is copied or shown unless there is an approved purpose for it.',
  'No model reads Entrata-derived data until Entrata and the customer have approved that use in writing.',
  'No autonomous write-back to leases, residents, money or legal status. Every write is approved by a person, scoped, repeat-safe and audited.',
  'Retention and deletion follow the agreement, including the raw copies, change tables, logs and derived data.',
  'Hosting, processing and support stay in the United States.',
]

export const TODAY: readonly Tile[] = [
  { title: 'Staging and batches', text: 'Landing tables for inbound batches, records and rejects, so a bad record is counted and shown, never silently dropped.' },
  { title: 'Source contracts', text: 'An agreed shape for each feed (keys, required fields, delivery frequency, rejection rule), one of them for the property system.' },
  { title: 'Lineage and freshness', text: 'Every measure traces to its datasets and tables, and every dataset carries a refresh status and a freshness class.' },
  { title: 'Change capture', text: 'Mycroft reads changes from the database through one seam. The demonstration simulates SQL Server change data capture, and a provider for the real thing is written.' },
  { title: 'Identity rules', text: 'Internal keys never leave the server, public references are separate, and a source system’s own identifier can be kept beside them.' },
  { title: 'Findings and actions', text: 'Rules, evidence, audiences, actions, approvals and the audit trail already work, on synthetic data.' },
]

export const FLOW: readonly Tile[] = [
  { title: 'Entrata', text: 'The system of record, reached through the doors the customer has.' },
  { title: 'Integration service', text: 'Quotas, schedules, retries, raw copies and checks. The only caller.' },
  { title: 'Campus data platform', text: 'Raw, staging and a canonical model with its own keys and row hashes.' },
  { title: 'Change capture', text: 'SQL Server change data capture on the canonical tables.' },
  { title: 'Mycroft', text: 'Business events, deterministic rules, findings with evidence.' },
  { title: 'Winston and the screens', text: 'Role views, explanations, actions and approvals.' },
]

export const DOOR_TABLE: DetailTable = {
  caption: 'The five doors, and how we plan to use each',
  head: ['Door', 'What Entrata describes publicly', 'Where it is strongest', 'What we confirm first'],
  rows: [
    ['Reports, scheduled exports, custom extracts', 'Reporting and scheduled reports, with limits that Entrata sets.', 'Finance content such as ledger, trial balance, budgets and payables; the thing we reconcile to.', 'Format, stable identifiers, history, who owns delivery and failure notices.'],
    ['API', 'RPC-style services posted to a route per service, keyed access, permissions per user and property, limits by minute, hour and day, times in Mountain Time.', 'Targeted records, workflow-specific gaps and approved write-back.', 'Which methods are enabled, the real limits and headers, which fields each returns, which filters see every change.'],
    ['Webhooks', 'Part of the partner ecosystem, alongside sandboxes and documentation. No public event catalogue.', 'Speed: knowing something changed.', 'Which events exist for this customer, the payload, retries, ordering, replay and price.'],
    ['Data Direct', 'A data-access solution for complex reporting and analytics, with a customer-selected push frequency, for Core customers.', 'Scheduled bulk delivery with a chosen frequency.', 'Destination, tables, change semantics, fees, and how its use terms apply to the intended uses.'],
    ['Data Share on Snowflake', 'Business intelligence and data sharing to a preferred BI tool or warehouse, delivered through Snowflake, for Core customers, with consulting or implementation fees.', 'The broadest and cheapest door in call terms; a baseline and ongoing bulk data; possibly consumer-side change tracking.', 'Tables and columns shared, refresh cadence, history, deletes, whether change tracking is on, limits and costs.'],
  ],
}

export const SERVICES: DetailTable = {
  caption: 'The API’s public service groups, and what each gives us',
  head: ['Service', 'Domain', 'What we plan to do with it'],
  rows: [
    ['properties', 'Property metadata', 'The portfolio hierarchy and master data'],
    ['propertyunits', 'Units and bed spaces', 'Inventory, occupancy and turn readiness'],
    ['leases', 'Leases and related information', 'Bed occupancy, rent roll, renewals and expirations'],
    ['customers', 'Customer and resident records', 'Resident and lease relationships, with personal data kept to a minimum'],
    ['leads', 'Leads and prospects', 'Leasing funnel, source quality and response'],
    ['applications', 'Rental applications', 'Application velocity and conversion'],
    ['artransactions', 'Accounts receivable transactions and ledgers', 'Charges, payments, credits, reversals and balances'],
    ['arcodes', 'Charge codes', 'Telling rent from fees, deposits and concessions'],
    ['arpayments', 'Payments', 'Collections outcomes'],
    ['financial', 'Financial information', 'Budget against actual and close reporting, once coverage is confirmed'],
    ['maintenance', 'Work orders and templates', 'Ageing, repeat issues, readiness and service levels'],
    ['pricing', 'Pricing and availability', 'Asking rent, concessions and leasing pace'],
    ['leasingcenter', 'Leasing-centre activity', 'Calls, follow-up and conversion, as metadata only'],
    ['vendors', 'Vendor records', 'Vendor performance and spend'],
    ['communications', 'Communications', 'Contact effectiveness, where permitted'],
    ['status, appinfo, queue', 'Health, metadata and asynchronous requests', 'Connection health and long-running requests'],
  ],
}

export const PRODUCTS: readonly Tile[] = [
  { title: 'Portfolio foundation', text: 'Properties, buildings, unit types, floor plans, rentable units and beds, vendors and charge codes: the dimensions everything else hangs on.' },
  { title: 'Leasing and demand', text: 'Leads, applications, offers, leases, renewals, cancellations and move-ins. We ask for history, because a current status alone can bias conversion.' },
  { title: 'Residents, leases and beds', text: 'Student housing is bed-based. We model property, building, unit and rentable bed, and “occupied” is a governed rule, not a string match on a status.' },
  { title: 'Finance and collections', text: 'We keep contract rent, scheduled rent, billed charges, posted receipts, credits, write-offs and recognised revenue apart, and reconcile each to Entrata’s own reports.' },
  { title: 'Maintenance and turns', text: 'Work orders and their history, vendors, readiness and move-in dates, so a bed at risk is seen before the move-in.' },
  { title: 'Beyond a property system', text: 'Ownership, capital projects, university partnerships, legal dates and investors come from other sources and are joined to Entrata’s operations. This is where Campus Insights adds the most beyond Entrata.' },
]

export const BUDGET_STEPS: readonly Tile[] = [
  { title: 'Take one broad baseline', text: 'Use Data Share, an export or an approved backfill for the baseline, so quota is not spent rebuilding things that rarely change.' },
  { title: 'Sort by how fast data changes', text: 'Property data, unit types and charge codes move slowly. Leads, work orders, lease status and payments move quickly.' },
  { title: 'Prove incremental filters', text: 'Ask whether each method can filter on a reliable modified date that sees every field, rather than assuming it from another product’s connector.' },
  { title: 'Overlap the watermark', text: 'Read from the last good point minus a safety margin, and remove duplicates by source identifier and version.' },
  { title: 'Budget per method', text: 'Each method gets its own schedule and allowance, plus an overall daily ceiling.' },
  { title: 'Keep a reserve', text: 'Hold quota back for retries, failed runs and urgent reads, so a backfill never starves daily work.' },
  { title: 'Never query on demand', text: 'People and Winston read Campus Insights’ own data. Nobody’s screen triggers an Entrata call.' },
]

export const CADENCE: DetailTable = {
  caption: 'Starting refresh targets, to be tested against the real limits (hypotheses, not promises)',
  head: ['Data', 'Starting target', 'Why', 'If quota is tight'],
  rows: [
    ['Properties, hierarchy, unit types, floor plans, vendors, charge codes', 'Daily, with a weekly full reconciliation', 'Slow-moving, but everything depends on it', 'Weekly for the details nobody reads'],
    ['Unit and bed inventory, availability', 'Every one to four hours where leasing or turns are active; daily elsewhere', 'Availability drives leasing and readiness', 'Active properties first'],
    ['Leads and applications', 'Fifteen to sixty minutes if events or incremental filters allow; otherwise hourly or daily', 'Response time matters', 'Bulk baseline from Data Share, API for the increments'],
    ['Leases and renewals', 'Thirty to one hundred twenty minutes for incremental status; a daily full reconciliation', 'Occupancy and renewals are core', 'Short cycle only on a proven filter'],
    ['Receivables and payments', 'Daily, or faster where events exist', 'High volume and time-sensitive', 'Previous-day deltas and a rolling reconciliation'],
    ['Work orders and history', 'Thirty to one hundred twenty minutes once filtering is proven; otherwise daily with an overlap', 'Readiness and repeat issues', 'Open and recently changed orders only'],
    ['Ledger, invoices, budgets, job costing', 'Daily, or on the close schedule', 'Finance rarely needs minute-by-minute', 'Prefer Data Share or approved reports'],
    ['Call logs and communications', 'Daily, metadata only', 'Conversion and service analysis', 'Skip recordings and transcripts unless approved separately'],
  ],
}

export const PIPELINE: readonly Tile[] = [
  { title: 'Acquire', text: 'The integration service reads through the right door, within the budget, and records the headers, timing and outcome of every call.' },
  { title: 'Keep the raw copy', text: 'The payload lands untouched, with controlled access, so a mapping can be replayed when the model changes.' },
  { title: 'Normalise and hash', text: 'Source records become canonical rows with our own keys and a hash over the business fields that matter.' },
  { title: 'Upsert only real change', text: 'An unchanged hash means no update, so re-reading a record never looks like a change.' },
  { title: 'Capture local change', text: 'SQL Server change data capture sees the rows that changed in our own store, and an operation code says whether each was an insert, update or delete.' },
  { title: 'Make a business event', text: 'Deterministic logic turns a row change into something with meaning, such as a lease becoming current or a bed becoming available.' },
  { title: 'Make a finding', text: 'Mycroft checks materiality, urgency and ownership, and folds many events into one finding with its evidence and freshness.' },
  { title: 'Tell the right people', text: 'Role, scope and permission decide who hears, and a person decides what happens next.' },
]

export const FRESHNESS: DetailTable = {
  caption: 'Freshness labels we plan to show for Entrata-fed data',
  head: ['Label', 'What it means'],
  rows: [
    ['Live event', 'Arrived from a webhook or an enabled event stream. Still subject to Entrata’s delivery time.'],
    ['Near-real-time observed', 'Newly seen in a frequent read. Not proof of when Entrata changed it.'],
    ['Recently synchronised', 'Landed in a scheduled incremental, Data Direct or Data Share refresh.'],
    ['Daily snapshot', 'The last successful broad daily refresh.'],
    ['Stale', 'Older than the agreed expectation for that data.'],
    ['Unknown', 'The source gives no reliable update time, or the last read could not prove it was complete.'],
  ],
}

export const COVERAGE_LEVELS: DetailTable = {
  caption: 'How we grade every field',
  head: ['Level', 'Meaning'],
  rows: [
    ['A', 'Available and proven: returned for several representative properties, with stable identifiers and types.'],
    ['B', 'Available but conditional: depends on another method, a property setting, a module or a permission.'],
    ['C', 'Available but incomplete: history, deletes, values or effective dates are partial.'],
    ['D', 'Not in the tested API: needs Data Share, an export, another system or a new entitlement.'],
    ['E', 'Unknown: not yet tested in the customer’s own tenant.'],
  ],
}

export const EVENTS: DetailTable = {
  caption: 'Starting examples of what Mycroft could watch once the data is flowing',
  head: ['Business event', 'From', 'Who it would reach', 'What it would prepare'],
  rows: [
    ['Leasing pace behind target', 'Leads, applications, leases, target', 'Property and regional managers, leasing', 'A forecast of the final position and the leases needed each week'],
    ['Lead response slipping', 'Leads, call logs', 'Leasing manager', 'A follow-up task for the responsible person'],
    ['Renewal risk concentrating', 'Lease expirations, offers, responses', 'Regional manager, leasing', 'The cohort by week, floor plan and rent step'],
    ['Bed not ready near move-in', 'Unit status, work orders, move-in dates', 'Operations and maintenance', 'The blocker, vendor and owner, and an updated readiness view'],
    ['Work order ageing', 'Work orders and history', 'Maintenance manager', 'Escalation and repeat issues grouped'],
    ['Resident balance escalation', 'Receivable transactions, lease', 'Property manager', 'A prioritised review list. Never legal action on its own.'],
    ['Lease and charge mismatch', 'Lease schedule, receivables', 'Property accounting', 'The discrepancy and a reconciliation case'],
    ['Forecast variance', 'Budget, actuals, pipeline', 'Finance, asset manager', 'The drivers and an action plan'],
  ],
}

export const ASK_SHARE: readonly string[] = [
  'Which of Data Share and Data Direct does the customer hold, for which properties, legal entities and modules?',
  'Which schemas, tables, views and columns are included, and can the customer choose?',
  'Is history complete, or only current and rolling data? How are deletes represented?',
  'How often is the underlying data refreshed, and is it by increment or by partition?',
  'Is change tracking enabled on the shared objects, so a consumer stream is possible?',
  'What limits and costs apply to rows, queries and refresh frequency?',
  'May the customer build internal views and downstream copies for its own application and warehouse?',
  'What happens when Entrata changes a table or schema?',
]

export const ASK_API: readonly string[] = [
  'The complete method list and specification for the customer’s tenant, not just the public landing page.',
  'Which methods are enabled today, by user and property, and which can be added without fees?',
  'The real minute, hour and day limits for each method and credential, and whether any weekly cap exists.',
  'Whether limits are per method, service, property, user or organisation, and what a throttled call returns.',
  'Whether a multi-property request counts once or many times.',
  'Which methods have a modified-since filter, and whether it sees every field.',
  'Which methods return status history, and how deletes, merges and inactive records appear.',
  'Whether a large one-time historical export is available, and whether limits can rise for a documented internal workload.',
]

export const ASK_EVENTS: readonly string[] = [
  'Which webhook types are available to the customer today, and for which events?',
  'Whether payloads are full snapshots, changes or just identifiers that need a follow-up read.',
  'Delivery guarantees, retries, ordering and a unique event identifier and time.',
  'Whether failed events can be replayed, and whether subscriptions can be scoped by property and event.',
  'Whether webhooks are available in a test tenant, and whether they are priced separately.',
]

export const ASK_USE: readonly string[] = [
  'Does Entrata treat Campus Insights as the customer’s own application, or as a partner integration, and which of its published requirements apply?',
  'What written approvals are needed before any model reads Entrata-derived data, for summaries, search, classification, forecasts and agents?',
  'Which model providers, cloud regions, developers and support vendors may touch the data, and what notices apply?',
  'Which security assurance is expected, such as an independent SOC 2 Type II report?',
  'What are the retention and deletion rules for the staging copy, change tables, logs and derived data?',
  'May the customer keep its own derived measures and history if the integration ends?',
  'How do Data Direct’s use terms apply to internal dashboards, to forecasts and agents, and to actions started in Entrata?',
  'How should any capability that might overlap an Entrata module be raised and agreed with Entrata first?',
]

export const PROOF_STEPS: readonly Tile[] = [
  { title: 'Days 0 to 30: access and agreements', text: 'Gather the executed agreements, confirm which products are held, get the method and permission matrix, create a limited read-only user, capture sample payloads and headers, and settle the questions on data use. No production-scale extraction until data rights, scope and limits are clear.' },
  { title: 'Days 30 to 60: an extraction proof', text: 'Extract properties, units and beds, leads, applications, leases, charge codes, receivables and work orders for two to four representative properties, and test Data Share and Data Direct in parallel for finance and history. Reconcile a small set of measures to Entrata’s own reports.' },
  { title: 'Days 60 to 90: change capture and first signals', text: 'Turn on change capture for the pilot tables, add events if they are available and permitted, and build a handful of findings: pace behind target, a bed not ready, a work order past its service level. Actions start as Campus Insights tasks, with write-back switched off.' },
  { title: 'Day 90: choose the primary route', text: 'Pick the main way in from evidence: Data Share or Data Direct first, events plus the API, or the API alone. A hybrid is the most likely long-term answer.' },
]

export const ACCEPTANCE: readonly string[] = [
  'Every pilot entity has a stable source key and a property relationship.',
  'Every priority measure has documented lineage and an approved definition.',
  'Re-reading never creates duplicates or artificial updates.',
  'An incomplete or failed page is detected and never causes a false delete.',
  'Quota use is visible and can be budgeted per service and method.',
  'Source freshness is measured apart from our own processing time.',
  'Gaps in work-order and lease history are written down.',
  'Financial measures reconcile to Entrata’s approved reports within an agreed tolerance.',
  'Personal data is limited to approved roles and fields.',
  'Model use is off until approval is received in writing.',
]

export const SOURCES: readonly { label: string; href: string }[] = [
  { label: 'Entrata API documentation', href: 'https://docs.entrata.com/api/documentation' },
  { label: 'Entrata business intelligence and Data Share', href: 'https://www.entrata.com/products/business-intelligence' },
  { label: 'Entrata U.S. product terms (agreements after January 2023)', href: 'https://legal.entrata.com/product-terms-and-conditions/usa-2023' },
  { label: 'Entrata U.S. product terms (agreements before January 2023)', href: 'https://legal.entrata.com/product-terms-and-conditions/usa-before-2023' },
  { label: 'Entrata API partner security requirements', href: 'https://legal.entrata.com/api-data-security' },
  { label: 'Entrata partner ecosystem', href: 'https://www.entrata.com/partners' },
  { label: 'Snowflake: sharing and streams on shared objects', href: 'https://docs.snowflake.com/en/user-guide/data-sharing-provider' },
  { label: 'Snowflake: triggered tasks', href: 'https://docs.snowflake.com/en/user-guide/tasks-triggered' },
]

export const ENTRATA_DETAILS: readonly DetailBlock[] = [
  { id: 'en-premise', title: 'What this rests on, and what we will confirm', lead: 'This plan is built from Entrata’s own public material. A customer’s actual position is theirs to confirm.', paragraphs: [
    'Everything we say about Entrata here comes from its public documentation, product terms and security requirements, as read on 11 December 2026. What any one customer holds, has enabled, pays for or is limited by depends on that customer’s own agreement, which is why a whole section of this plan is about asking.',
    'The demonstration itself never connects to any company’s system. It runs on entirely fictional data, and the Entrata steps described here are plans, labelled in What’s Next for how much exists.',
  ] },
  { id: 'en-doors', title: 'The five doors, and why we want all of them', lead: 'No single door does everything. The right mix comes from measuring, with the customer’s integration owner.', table: DOOR_TABLE, paragraphs: [
    'Data Share and Data Direct are two separate products. Each needs to be understood on its own terms, and the customer’s entitlement to each needs confirming. Neither is assumed to be real-time, and neither is assumed to provide row-level change history until Entrata confirms how it is configured.',
  ] },
  { id: 'en-api', title: 'The API, service by service', lead: 'Entrata publishes a broad set of services. An endpoint existing is not the same as it carrying every field we need, so we check field by field.', table: SERVICES, paragraphs: [
    'The API is described as RPC-style: requests are posted to a route per service rather than read from conventional resource addresses, and dates are in Mountain Time unless stated. We therefore write a dedicated adapter with its own contract tests, and assume nothing about paging, update cursors or time zones.',
  ] },
  { id: 'en-products', title: 'What we want from it, by decision', lead: 'We start from the decisions people have to make, and ask for the smallest trusted data that unlocks each one.', tiles: PRODUCTS },
  { id: 'en-quota', title: 'Being a considerate guest: limits and budgets', lead: 'Entrata describes limits by minute, hour and day, per service, shown in response headers. We design inside them.', paragraphs: [
    'Entrata’s publicly posted developer agreement also states a lower figure for third-party developers. It may not be the agreement a customer is under, so it is not our number. The customer’s agreement and the live headers are the source of truth, and we record the headers of every call.',
    'A simple model keeps us honest: daily calls equal properties times methods per property times sweeps per day times pages per sweep, with an allowance for retries. As an illustration only, and not as anyone’s limit, sixty properties and eight methods is four hundred eighty calls for one sweep before paging. That is why a broad baseline from Data Share, and a budget per method, matter more than polling harder.',
  ], steps: BUDGET_STEPS },
  { id: 'en-cadence', title: 'How fresh, and how often', lead: 'We rank each dataset by the cost of it being stale, and start with a hypothesis to test.', table: CADENCE },
  { id: 'en-pipeline', title: 'From Entrata to a finding', lead: 'Two stages, kept apart: getting the data in, and noticing what changed.', steps: PIPELINE, paragraphs: [
    'This is a snapshot-and-difference design with local change capture, not a copy of Entrata’s transaction log. If a lease moves through three states between two reads, we see the first and the last, and our own capture records that step. So we always keep four times apart: when Entrata says it changed, when we first saw it, when it landed, and when our capture recorded it. We never present the second as the first.',
  ] },
  { id: 'en-time', title: 'Honest about time', lead: 'Every figure and every answer says how it reached us.', table: FRESHNESS, note: 'Winston would say “Campus Insights detected this change in the 10:30 synchronisation; the exact Entrata change time is not available”, never “Entrata changed this at 10:02”.' },
  { id: 'en-identity', title: 'Identity, deletes and quality', lead: 'The unglamorous parts that make the rest trustworthy.', items: [
    'Every record keeps its Entrata identifier in a unique source identity, and public references stay separate from internal keys.',
    'A hash over the business fields stops re-reading a record from looking like a change.',
    'A record missing from a later read is not assumed deleted. It is marked possibly missing, and only confirmed after complete, successful reconciliations.',
    'An incomplete extraction never creates a delete.',
    'Source-to-target counts and totals are reconciled, and reports are kept.',
    'A changed shape in Entrata’s data is detected and quarantined, and a mapping can be replayed from the raw copy.',
    'Failed or incomplete pages raise an alert to the integration owner.',
  ] },
  { id: 'en-coverage', title: 'Proving coverage, field by field', lead: 'A feature checklist is not enough. We grade every field we need.', table: COVERAGE_LEVELS, paragraphs: [
    'For every field we also record its source method, type, nullability, history depth, timestamp meaning, filters, paging, delete behaviour, limits, sensitivity, the measure that uses it and the result of its reconciliation. A test plan of twenty checks exercises the API, events, Data Share and the data-use approvals, with no production load testing without approval.',
  ] },
  { id: 'en-mycroft', title: 'What Mycroft and Winston do with it', lead: 'Raw changes never go straight to a person. They become business events, and then findings with evidence.', table: EVENTS, note: 'These are starting examples. The owner of each measure approves its definition and thresholds.' },
  { id: 'en-writeback', title: 'Writing back, carefully', lead: 'Reading is where the value starts. Writing waits until it is earned.', items: [
    'The first version writes nothing to Entrata. Actions are tasks inside Campus Insights.',
    'Later, a small set of low-risk actions could be sent through Entrata’s supported interfaces, one at a time, after testing.',
    'Every write is authorised, scoped to the properties of the person approving it, safe to repeat and audited.',
    'Nothing is written autonomously for leases, residents, money or legal status. A person always confirms.',
  ] },
  { id: 'en-security', title: 'Security, data rights and generative use', lead: 'This is a workstream in its own right, started on day one.', items: [
    'Entrata’s published partner requirements ask for a description of the data accessed, stored, cached and deleted, and for any machine-learning use to be declared. They define that use broadly, to include inference, classification and automated decisions.',
    'We therefore keep calculations, rules and findings in deterministic code first, and keep any generative step switched off for Entrata-derived data until its use is approved in writing, including the model provider, where it runs and what is retained.',
    'Entrata’s terms may call for independent assurance, such as a SOC 2 Type II report, for higher-risk uses. We confirm the tier that applies rather than guess.',
    'Data is minimised, resident personal data is separated, and aggregates are not assumed to be free of restriction.',
    'Raw copies, change tables, logs, embeddings and derived data all fall under the retention agreement, and are returned or deleted when it ends.',
    'Data Direct has its own use terms. We read them with the customer’s counsel for each intended use before choosing it as a main feed, and keep the ingestion route replaceable so the choice stays open.',
  ] },
  { id: 'en-ask-share', title: 'What we will ask: Data Share and Data Direct', items: ASK_SHARE },
  { id: 'en-ask-api', title: 'What we will ask: the API and its limits', items: ASK_API },
  { id: 'en-ask-events', title: 'What we will ask: webhooks and events', items: ASK_EVENTS },
  { id: 'en-ask-use', title: 'What we will ask: data use, security and working together', items: ASK_USE },
  { id: 'en-plan', title: 'A ninety-day proof', lead: 'A time-boxed way to find out, with a go or no-go at each step.', steps: PROOF_STEPS, items: ACCEPTANCE },
  { id: 'en-faq', title: 'Questions people ask', faq: [
    { q: 'Is this a replacement for Entrata?', a: 'No. In this plan Entrata is the system of record and stays that way. Nothing here depends on that changing, and a change of that kind would be a separate decision for the customer, made in the open and with Entrata.' },
    { q: 'Does it compete with Entrata?', a: 'It does not duplicate leasing, billing, accounting or work-order processing. It reads from them and helps people act on what they find, and it adds things a property system is not designed to hold, such as capital, partnerships and ownership.' },
    { q: 'Will it add load to Entrata?', a: 'It is designed to take as little as possible: one broad baseline, a call budget per method, no query from any screen, and backing off when asked.' },
    { q: 'Who stays in control of the connection?', a: 'The customer’s Entrata integration owner. They decide the user, the methods, the properties and the permissions, and they are our first partner in the discovery.' },
    { q: 'Do you need all of Entrata’s data?', a: 'No. We want the smallest trusted data that unlocks important decisions, and we plan to use every route the agreement makes available to get it economically.' },
    { q: 'Is this working today?', a: 'No. The demonstration runs on fictional data and never connects to a real system. The staging, contracts, lineage, freshness, change capture and findings that the connection would feed are built. The Entrata adapter is a plan.' },
    { q: 'What if Entrata changes something?', a: 'The adapter has its own contract tests, a changed shape is detected and quarantined, and raw copies let us replay a mapping.' },
    { q: 'Will a model read our Entrata data?', a: 'Not until Entrata and the customer have approved that in writing. Until then the rules, calculations and findings need no model at all.' },
  ] },
]

const cap = (key: string, title: string, status: Capability['status'], lead: string, items: readonly string[], today: string, missing: string): Capability => ({ key, title, status, lead, items, today, missing })
const idea = (key: string, title: string, lead: string, items: readonly string[]): Capability => cap(key, title, 'Proposed', lead, items, '', 'Nothing exists yet.')

export const ENTRATA_NEXT: readonly Capability[] = [
  cap('E1', 'Access and agreements', 'Proposed', 'The first thirty days, led with the customer’s Entrata integration owner.', [
    'The executed agreements and the products actually held', 'The method and permission matrix for the customer’s tenant', 'A limited read-only user, sample payloads and every response header', 'Written clarity on data use, hosting and retention',
  ], 'Nothing: this is a conversation, not code.', 'All of it.'),
  cap('E2', 'The integration service', 'Partly built', 'A durable subsystem, not scripts: the only thing that ever calls Entrata.', [
    'A method catalogue, a quota budget per method and a scheduler', 'Watermarks, retries with back-off, idempotent writes and row hashes', 'A raw payload store, shape-change detection and a replay tool', 'A console for the integration owner showing use, last success and drift',
  ], 'Landing tables for batches, records and rejects, source contracts, lineage and freshness, and an operations view of data health.', 'The Entrata adapter, scheduler, quota budget, raw store and console.'),
  cap('E3', 'Data Share and Data Direct, side by side', 'Proposed', 'Test both in parallel and choose from evidence.', [
    'Coverage, cadence, history, deletes and cost for each', 'Whether a consumer stream is possible on shared objects', 'How each product’s terms apply to the intended uses',
  ], 'The staging and contract layer a bulk feed would land in.', 'The connection, the tests and the comparison.'),
  cap('E4', 'Reconciliation to Entrata’s own reports', 'Proposed', 'No measure is trusted until it matches what finance already trusts.', [
    'An agreed tolerance per measure', 'Source-to-target counts and totals for every run', 'A reconciliation report for the integration owner and finance',
  ], 'Hand-calculated fixtures for every measure, and verification scripts that check the totals agree.', 'Reconciliation to Entrata’s reports, which needs real access.'),
  cap('E5', 'Change capture on the canonical tables', 'Partly built', 'Row changes in our own store become business events for Mycroft.', [
    'Capture on the canonical tables that drive events', 'Business events with their supporting records and freshness', 'Retention and clean-up for the change tables',
  ], 'Mycroft’s capture seam, a simulation of SQL Server change data capture, and a provider for the real thing, written and tested against recorded results.', 'A first run on real Entrata-fed tables.'),
  cap('E6', 'A webhook inbox', 'Proposed', 'Events as fast signals, never as the only record.', [
    'Validate, store, remove duplicates, then read the record to confirm', 'Replay of anything missed', 'Signals scoped by property and event',
  ], 'The change feed and hints that already carry signals to the screens.', 'The inbound endpoint and its handling.'),
  cap('E7', 'Freshness by route', 'Proposed', 'Each figure says how it reached us.', [
    'Live event, near-real-time observed, recently synchronised, daily snapshot, stale and unknown', 'Winston’s wording kept honest about time',
  ], 'Current, stale, partial, not certified and illustrative labels on every figure, and a freshness class per dataset.', 'The Entrata-specific labels.'),
  cap('E8', 'Approved write-back', 'Proposed', 'Actions that land in Entrata, only after a person approves.', [
    'First as tasks inside Campus Insights, then a small number of low-risk actions through supported interfaces', 'Scoped, repeat-safe and audited, and never autonomous for leases, residents, money or legal status',
  ], 'Actions, approvals, an audit trail and proposals that a person confirms.', 'Any call into Entrata.'),
]

export const ENTRATA_FUTURE: readonly Capability[] = [
  idea('F1', 'A data-quality mirror for the integration owner', 'Turn blanks and inconsistencies in the source into a short weekly list the people who maintain Entrata can fix.', ['Fields that are empty or contradictory, by property', 'Counts that shrink as they are fixed, so the benefit is visible']),
  idea('F2', 'Close-week tie-out', 'Help finance line up Entrata’s ledger and reports with Campus Insights’ measures at month end.', ['Differences by account and property, with the evidence', 'A sign-off that a second person approves']),
  idea('F3', 'Property onboarding in an afternoon', 'Add a property to the connection by choosing its scope and running a ready-made test set.', ['A checklist of permissions and methods', 'An automatic coverage grade for the new property']),
  idea('F4', 'Rehearsal with recorded payloads', 'Replay recorded Entrata responses in the demonstration, so a change can be tried before it touches the real feed.', ['Shape-change tests against real examples', 'Nothing live is touched']),
  idea('F5', 'Measures shared back, in the customer’s own account', 'Publish Campus Insights’ derived measures to the customer’s warehouse for their own BI, if the terms allow.', ['A governed, versioned set of measures', 'Subject to the agreement, never assumed']),
  idea('F6', 'Other sources beside Entrata', 'Join finance, construction, university and ownership systems on the same seam, so Entrata’s operations are read in context.', ['One adapter per source, one canonical model', 'The same checks, budgets and freshness for each']),
  idea('F7', 'A joint conversation about overlap', 'If a capability could ever overlap an Entrata module, raise it with Entrata first, in writing, and decide together.', ['A short standing review of any such capability', 'Nothing built before it is agreed']),
  idea('F8', 'A certified integration', 'If Entrata’s partner programme allows it, work towards an integration that Entrata itself recognises.', ['Its security review and assurance', 'Shared documentation for customers']),
  idea('F9', 'Event-first leasing signals', 'Where reliable events exist, act on a new lead or a changed lease in minutes rather than hours.', ['Signals confirmed by a read before anyone is told', 'Quiet hours and per-person preferences']),
  idea('F10', 'Findings that follow the work into Entrata', 'When a finding becomes a task that belongs in Entrata, let a person send it there with one confirmation.', ['A draft the person reviews', 'Audited like any other write']),
]

export const GATES: DetailTable = {
  caption: 'The decisions along the way, and what each needs',
  head: ['Decision', 'The question', 'Evidence needed'],
  rows: [
    ['Before any extraction', 'Do we have the rights, scope and limits to proceed?', 'Executed agreements, written data-use clarity, the limits from live headers'],
    ['After the extraction proof', 'Do the fields we need exist, and do the measures reconcile?', 'The coverage grades and reconciliation within the agreed tolerance'],
    ['After the first signals', 'Are the findings useful and quiet enough?', 'Low false alarms, people acting on findings, recorded outcomes'],
    ['Choosing the main route', 'Which door, or mix, serves best?', 'Coverage, cadence, cost and permitted use under the actual agreement'],
    ['Before any write-back', 'Is each action safe to send?', 'Tested, scoped, repeat-safe, audited and approved by the owner'],
  ],
}

export const GUARDRAILS: readonly string[] = [
  'Entrata is the system of record until the customer explicitly decides otherwise.',
  'Campus Insights owns definitions, analytics, findings, tasks and the shared model.',
  'All source access goes through the integration service.',
  'Every source record has an auditable identity and a freshness state.',
  'No personal data is copied or shown without an approved purpose.',
  'No model, forecast or agent works on Entrata-derived data until it is approved in writing and in the design.',
  'No autonomous write-back to leases, residents, money or legal status.',
  'Every write is authorised, scoped, repeat-safe and audited.',
  'The design stays source-neutral, so Entrata is the first adapter and other sources can join it.',
  'Anything that could overlap an Entrata module is raised with Entrata first.',
]
