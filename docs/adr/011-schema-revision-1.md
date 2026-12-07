# ADR-011: Schema revision 1 (before any API code)

- Status: Accepted
- Date: 2026-12-06
- Phase: 1

## Context

The schema came from the first design pass in the specification package and had never been run. Before the API is written against it, it was reviewed for what the API and the KPI layer actually need. While only fictional demo data exists, ADR-010 allows editing `01-schema.sql` directly.

## Decision

1. **`PublicId` only where the API names the entity.** It stays on 21 tables: region, market, university, campus, property, academic year, academic term, organization, ownership vehicle, role, project, partnership agreement, work order, app user, exception, action item, action comment, saved view, report definition, export job, notification. Facts, bridges, most dimensions, reference and audit tables lose the GUID column and its unique index (53 tables). They are reached through those entities or by business code. `db:check` enforces the list (`PUBLIC_ID` in `scripts/check-schema.mjs`); adding to it is a decision. The contract names academic year, university, organization, ownership vehicle and role by UUID, so those five were restored during Phase 2b. A later need is a numbered change script.
2. **`DimDate.DateKey` is a smart key** (`YYYYMMDD`, still `BIGINT`, not identity, with a check tying it to `DateValue`). Facts can be range-filtered by date without joining `DimDate`, and the key is readable in queries and fixtures. It is a calendar value, not a surrogate that carries meaning about the data.
3. **Scope grants are typed foreign keys.** `app.UserScopeGrant` has one nullable FK per scope type (organization, region, property, ownership vehicle, project, partnership agreement), with checks that exactly one is set and that it matches `ScopeTypeCode`. The database enforces that a target exists, and the authorization join in every query is an indexed `BIGINT` lookup instead of a GUID lookup across several tables.
4. **Status and type codes the KPIs depend on have `CHECK` constraints** (lease status and event type, allocation grain, charge type, aging bucket, work order, unit turn, exception and action item status and priority, account section and balance, dataset and pipeline status, user status, grant type). A typo can no longer silently change a KPI. The sets are supersets of what the seed uses; extending one is a numbered change script.
5. **No time-dependent expressions in views.** `sem.vwOpenWorkOrders` no longer computes age from the system clock; the API computes it against its as-of date.

## Not changed, on purpose

The seven-schema layout, BIGINT keys, the lease-to-space allocation bridge, snapshot facts and `DECIMAL(19,4)` money are kept. The unused staging and pipeline tables stay for the data-health screens (Phase 15). The seed is still the first-pass formula seed; replacing it with a deterministic generator with engineered scenarios is Phase 3.

## Consequences

Smaller, faster loads and a schema that says what the API exposes. The cost is that a table that later needs a public id gets a change script. The seed and `db:check` were updated in the same change, and `db:check` gained a name-binding lint of the seed (`scripts/check-seed-sql.mjs`) after the first run found two binding errors that no static check had caught.
