# ADR-004: Dapper with hand-written SQL, no EF Core

- Status: Accepted
- Date: 2026-12-06
- Phase: 0 (applies from Phase 2a)

## Context

The architecture suggests EF Core for application writes and Dapper for analytic reads. `princess` uses Dapper only, with SQL scripts as the schema source of truth.

## Decision

Dapper with parameterized, hand-written SQL for everything. No EF Core and no migrations framework. The scripts in `db/` are the schema; a change after the baseline is a new numbered script. Scope is applied in the SQL `WHERE`, never by filtering in C# after a broad read.

## Consequences

One data-access mechanism. Small application tables (actions, comments, saved views) are written with Dapper too. Revisit only if write volume or model complexity outgrows it.
