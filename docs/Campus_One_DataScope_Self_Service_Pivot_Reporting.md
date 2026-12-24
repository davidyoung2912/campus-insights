# Campus One: Self-Service Data Exploration and Pivot Reporting

## Product concept

**Give business users the analytical freedom they rely on in Excel,
while adding governed data, repeatability, collaboration, and
operational context.**

This capability belongs inside **DataScope**. DataScope is the
exploration experience; pivot tables are one analytical tool within it.
The same workspace can grow to support cross-tabulation, cohort
analysis, segmentation, comparative analysis, trend investigation, and
AI-generated investigations.

The goal is not to recreate all of Excel. It is to make common business
analysis faster, safer, easier to repeat, and more directly connected to
decisions.

## 1. The user problem

Teams use Excel because it gives them immediate control over their
questions:

-   Rearrange rows and columns to view data from different angles.
-   Add, remove, and reorder measures.
-   Filter by property, region, period, status, or other dimensions.
-   Group records and compare actuals, targets, prior periods, and
    forecasts.
-   Drill from a summary into supporting records.
-   Export results for further analysis or presentation.

Fixed dashboards alone will not satisfy users who need to ask follow-up
questions themselves.

Spreadsheet-based reporting also creates challenges: duplicated
workbooks, inconsistent KPI calculations, stale data, unclear filters
and assumptions, weak report provenance, and analysis disconnected from
alerts and operational follow-up.

## 2. Proposed experience: DataScope Explorer

Create a self-service workspace with a visual report builder and a live
results area.

Users select an approved dataset, then configure:

1.  **Rows** --- dimensions used to group records vertically.
2.  **Columns** --- optional dimensions for cross-tabulation.
3.  **Measures** --- numeric or calculated values to summarize.
4.  **Filters** --- conditions limiting the records included.
5.  **Time context** --- reporting period and comparison period.
6.  **Display options** --- sorting, subtotals, totals, formatting, and
    visualization.

The result updates as the configuration changes. The UI clearly
communicates when a query is running, cached, or based on stale data.

### Suggested layout

-   **Dataset and scope header:** selected dataset, reporting period,
    active filters, and freshness.
-   **Field browser:** searchable dimensions and measures grouped into
    business categories.
-   **Report configuration:** drop zones or selectors for Rows, Columns,
    Measures, and Filters.
-   **Results canvas:** pivot-style table with optional chart view.
-   **Context panel:** definitions, calculation details, lineage, and
    relevant signals.
-   **Actions:** save, duplicate, share, export, reset, and open a
    broader DataScope investigation.

On phones, collapse the field browser and configuration into drawers.
Desktop and tablet can keep the builder and results visible together.

## 3. Core analytical capabilities

### 3.1 Pivot construction

Users add fields to Rows, Columns, Measures, and Filters by dragging
them from the field browser. Provide equivalent click/tap controls for
accessibility and touch devices.

Illustrative dimensions: - Property - Market or region - Academic term -
Floor plan or unit type - Leasing status - Application status - Date or
reporting period - Lead source

Illustrative measures: - Total, occupied, leased, and available units -
Applications and lease cancellations - Gross potential rent and contract
rent - Revenue, budget, and forecast amounts

These examples must be validated against approved source data and
business definitions.

Expected behavior: - Add, remove, and reorder fields. - Move dimensions
between Rows and Columns. - Choose valid aggregations: sum, count,
average, minimum, maximum, or distinct count where appropriate. -
Prevent or explain invalid combinations. - Rename displayed labels
without changing governed definitions. - Keep the active report
configuration visible.

### 3.2 Filters and scope

Support single- and multi-select values, search within long lists,
include/exclude behavior, date ranges, relative periods, numeric ranges,
and meaningful empty/unknown values.

Show active filters as visible chips. Distinguish saved default scope
from temporary filters applied during the current exploration.

### 3.3 Sorting, grouping, and totals

Support sorting by dimension or measure, ascending or descending;
subtotals; grand totals; configurable grouping; and expand/collapse for
hierarchies.

Examples of possible hierarchies include region → market → property and
year → term → month, where supported by the data model.

### 3.4 Drill-down to supporting records

Selecting a cell or total should offer **View contributing records**,
subject to permissions. The detail view retains the filters and grouping
context that produced the selected value.

Show: - Selected measure and its definition. - Dimensions and filter
values defining the cell. - Underlying records or an approved
detail-level representation. - Source and last-refresh information. - A
clear return path to the summary without losing the configuration.

Aggregate visibility must not imply row-level access. Detail access is
separately governed.

### 3.5 Chart view

Allow the same report definition to be displayed as a table or suitable
chart. The chart inherits the dimensions, measures, filters, and
comparison context. Switching views must not require rebuilding the
analysis.

### 3.6 Period and comparison analysis

Where supported, allow comparison of: - Current period versus prior
period. - Current term versus comparable prior term. - Actual versus
budget or forecast. - One property versus another. - One market or
portfolio segment versus another.

Use centrally defined comparison rules and disclose the comparison
basis, especially when periods are not directly equivalent.

## 4. Make it better than a spreadsheet

The differentiator is not the pivot table itself. Excel already does
that well. The differentiator is the governed, connected analytical
experience around it.

### 4.1 Governed measures and definitions

Provide a business-friendly catalogue of approved measures. Each measure
should include: - Display name and description. - Business definition. -
Aggregation behavior. - Units and formatting. - Applicable dimensions
and filters. - Data owner or steward. - Effective date/version where
definitions change. - Known limitations or exclusions.

Important KPIs must have consistent numerator, denominator, and
time-window rules. Advanced users may create personal calculations where
appropriate, but these must be clearly distinguished from certified
measures.

### 4.2 Freshness and trust

Every result communicates: - Last refresh time. - Whether it is live,
cached, or a scheduled snapshot. - Whether any source is delayed or
unavailable. - Whether the selected period is complete or still in
progress.

If data is stale, show a visible warning and explain the impact. Never
silently present old results as current.

### 4.3 Reusable reports

Users can save: - Personal explorations. - Shared team reports. -
Approved or certified templates.

A saved report preserves its dataset, fields, measures, filters,
sorting, display options, and comparison settings. Support
duplicate-and-modify so users can build on trusted work without altering
the original.

### 4.4 Collaboration and context

A shared report should include its owner, description, intended use,
last-modified date, data freshness, saved filter/period context, notes,
and links to related insights or tasks where available.

### 4.5 Connection to Mycroft and Winston

-   **Mycroft** surfaces a signal and points users toward a relevant
    dataset, property, KPI, or period.
-   **DataScope** lets users test the signal, change dimensions, inspect
    permitted records, and compare affected groups.
-   **Winston** explains the report, helps formulate the next question,
    and summarizes observed changes.
-   **Campus One workflows** provide a route from a validated finding to
    an appropriate follow-up.

AI assists rather than silently redefining measures or making
unsupported claims. Generated interpretations should identify the
evidence and calculations they rely on.

## 5. Example user journeys

### A. "Why is this property's leasing performance different?"

1.  Open a saved leasing performance report.
2.  Select a property and reporting period.
3.  Compare with the prior comparable period.
4.  Pivot rows from property to leasing status or lead source.
5.  Identify which category accounts for the largest change.
6.  Drill into permitted contributing records.
7.  Ask Winston to summarize observed differences using displayed data
    and definitions.
8.  Save the revised exploration or share it with the relevant team.

### B. "Which properties need attention?"

1.  Start with a portfolio-level report.
2.  Put Property in Rows and an approved leasing or occupancy measure in
    Measures.
3.  Filter to the relevant term and region.
4.  Sort to identify outliers.
5.  Add a comparison measure or prior-period view.
6.  Inspect supporting data for a property.
7.  Investigate related Mycroft signals or initiate an appropriate
    follow-up.

### C. "Can I answer a question without asking an analyst to build a report?"

1.  Select an approved dataset.
2.  Search for a business term such as "applications" or "available
    units."
3.  Review matching governed fields and definitions.
4.  Build a pivot using the required dimensions and measures.
5.  Refine filters and sorting.
6.  Save the analysis for reuse.

The key self-service outcome: routine variations no longer require a new
custom report request.

## 6. Functional requirements

  -----------------------------------------------------------------------
  Area                                Minimum capability
  ----------------------------------- -----------------------------------
  Dataset selection                   Approved datasets, descriptions,
                                      owners, access rules

  Field catalogue                     Searchable dimensions/measures with
                                      definitions

  Pivot builder                       Rows, Columns, Measures, Filters

  Aggregations                        Validated options by measure

  Filters                             Multi-select, date, numeric,
                                      include/exclude, clear/reset

  Results                             Sort, totals, subtotals,
                                      expand/collapse

  Drill-down                          Permission-checked access to
                                      contributing records

  Visualization                       Table/chart toggle using the same
                                      definition

  Comparison                          Supported period, property, and
                                      segment comparisons

  Save and reuse                      Personal, team, and certified
                                      report definitions

  Sharing                             Permission-aware sharing with
                                      preserved context

  Freshness                           Refresh timestamp, status,
                                      stale-data warnings

  Export                              Governed export with context and
                                      source information

  Audit                               Track creation, changes, sharing,
                                      and sensitive exports

  AI assistance                       Evidence-grounded explanations and
                                      suggested questions
  -----------------------------------------------------------------------

## 7. Data and technical design

### 7.1 Separate report definitions from results

Persist the analytical configuration as a report definition, not as a
spreadsheet or permanently materialized result.

A definition should contain: - Dataset identifier. - Selected
dimensions. - Measures and aggregation choices. - Filters and parameter
values. - Time and comparison context. - Sorting and presentation
settings. - Owner, sharing scope, and permissions. - Version and audit
metadata.

The server validates each definition against the dataset catalogue and
user permissions before execution.

### 7.2 Governed semantic layer

Introduce a semantic metadata layer between the UI and physical SQL
structures. It maps business-friendly fields to approved source columns,
joins, calculations, and security rules. This avoids arbitrary SQL
generation in the browser and centralizes business definitions.

The layer defines datasets, relationships, dimensions, measures,
aggregation rules, valid combinations, row/column security, data
classification, export restrictions, freshness metadata, and KPI
definitions.

### 7.3 API approach

A C# REST API could expose operations such as:

-   `GET /api/data-scope/datasets`
-   `GET /api/data-scope/datasets/{datasetId}/fields`
-   `POST /api/data-scope/query`
-   `GET /api/data-scope/reports`
-   `POST /api/data-scope/reports`
-   `GET /api/data-scope/reports/{reportId}`
-   `PUT /api/data-scope/reports/{reportId}`
-   `POST /api/data-scope/reports/{reportId}/share`
-   `POST /api/data-scope/drilldown`

These are conceptual examples, not a finalized contract. Use GUID-based
public identifiers in routes and DTOs; keep internal database keys out
of public interfaces.

The query endpoint accepts a structured report specification, validates
it, applies authorization and query limits, and returns results plus
metadata. It must not accept user-supplied SQL.

### 7.4 Query execution and performance

Pivot queries can become expensive with high-cardinality dimensions,
broad date ranges, and many measures. Plan for: - Server-side query
generation from approved metadata. - Parameterized SQL. - Query timeouts
and cancellation. - Maximum result sizes and configurable row limits. -
Pagination or controlled drill-down. - Selective caching for common
queries. - Pre-aggregated tables/materialized views for expensive common
analyses. - Query telemetry to identify slow or frequently used
patterns.

The UI must show loading, completion, empty-result, partial-result, and
failure states. A failed query must not leave old results visible
without a clear stale-result warning.

### 7.5 Security and governance

Enforce authorization on the server for every dataset, query,
drill-down, saved report, share, and export.

Consider dataset-level access, row-level security by
role/region/property, sensitive-field restrictions, export permissions,
audit events, sharing constraints, and retention policies.

The report builder is not a security boundary.

## 8. UX details that will determine adoption

-   **Keep first use simple:** offer starter templates such as portfolio
    overview, property comparison, leasing status breakdown,
    applications by source, and period-over-period trend.
-   **Use business language:** avoid raw database terminology; provide
    descriptions, examples, and synonyms.
-   **Explain unavailable choices:** if fields cannot be combined,
    explain why.
-   **Preserve work:** warn before discarding unsaved changes; support
    undo for common configuration changes.
-   **Show provenance:** users should know what data they are viewing,
    what measures mean, which filters are active, when data refreshed,
    and whether they can inspect details.

Templates are starting points, not locked dashboards.

## 9. Phased delivery plan

### Phase 1 --- Useful self-service pivoting

Deliver: - One or two high-value, well-understood datasets. - Governed
field catalogue. - Rows, Columns, Measures, and Filters. - Core
aggregations, sorting, totals, and subtotals. - Table results and basic
chart toggle. - Save, duplicate, and personal reports. - Freshness and
loading/error states. - Server-side authorization and query limits.

**Success criterion:** a business user answers a common reporting
question by changing a report configuration, without asking an analyst
to build a new report.

### Phase 2 --- Investigation and collaboration

Add permission-aware drill-down, team sharing, report descriptions,
notes, period comparisons, certified templates, export controls, audit
history, and performance improvements.

**Success criterion:** users validate a finding, share the analysis with
context, and return to it later.

### Phase 3 --- Connected intelligence

Add Mycroft signal-to-analysis links, Winston-assisted report creation
and interpretation, suggested dimensions/filters/comparisons,
AI-generated investigation paths, workflow links, and broader tools such
as cohort analysis, segmentation, and comparative analysis.

**Success criterion:** Campus One helps users move from a detected
change to an evidence-backed explanation and a clear next step.

## 10. Measures of success

Track adoption and business value, not just report counts: - Reduction
in recurring ad hoc report requests. - Time from question to usable
answer. - Active self-service users. - Percentage of reports using
certified measures. - Reuse rate of saved reports and templates. -
Investigations progressing from Mycroft signals into DataScope. - Shared
reports that include definitions and context. - Query performance and
failure rates. - User confidence in freshness and KPI consistency.

Establish a baseline before rollout so improvements are measured rather
than assumed.

## 11. Risks and safeguards

  -----------------------------------------------------------------------
  Risk                                Safeguard
  ----------------------------------- -----------------------------------
  Recreating Excel's complexity       Start with common patterns;
                                      progressively disclose advanced
                                      options

  Inconsistent KPI calculations       Governed measures; label personal
                                      calculations

  Slow or expensive queries           Validate query shapes, limit
                                      results, cache selectively, monitor

  Misreading incomplete data          Show freshness, period
                                      completeness, and source
                                      limitations

  Unauthorized detail access          Server-side permissions for
                                      drill-down and export

  Unmaintainable reports              Ownership, descriptions,
                                      certification, versioning,
                                      retirement

  AI over-interpretation              Ground explanations in displayed
                                      data and disclose assumptions
  -----------------------------------------------------------------------

## 12. Recommendation

Build this as a core DataScope capability, not a standalone pivot-table
application.

The first release should focus on a small number of high-value datasets
and the analytical patterns users already perform in Excel. Make the
experience flexible enough to answer new questions, but governed enough
that important measures remain consistent across the organization.

-   **Excel** gives users flexible tools to analyze data.
-   **DataScope** gives users flexible tools to explore governed
    business data.
-   **Campus One** connects that exploration to signals, explanations,
    collaboration, and action.

The opportunity is not simply to replace a spreadsheet. It is to make
self-service analysis part of an integrated business intelligence and
decision workflow.
