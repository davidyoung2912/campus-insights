# ADR-005: One modular API, and the server owns every number

- Status: Accepted
- Date: 2026-12-06
- Phase: 0

## Decision

One ASP.NET Core API organised into domain modules (identity and workspace, portfolio and reference, dashboards, leasing, occupancy, finance, and so on), plus a Worker process only when report jobs arrive (Phase 11b). KPIs are defined once in the SQL semantic layer and orchestrated by C# services. The client formats and draws values; it never calculates a KPI. Aggregates use sums of numerators and denominators, never averages of percentages. Missing, stale, partial or uncertified data is reported as such and never shown as zero.

## Consequences

Every KPI needs a hand-calculated fixture before it ships (Phase 3). Every analytic response carries `asOf`, `dataStatus`, `lastSuccessfulRefreshAt`, `metricDefinitionVersion` and scope. A change to a KPI definition updates the KPI dictionary in the same commit.
