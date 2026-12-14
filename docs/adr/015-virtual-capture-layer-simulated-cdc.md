# ADR-015: A virtual capture layer, with SQL Server CDC simulated by triggers in the demonstration

- Status: Proposed (becomes Accepted when you confirm D1, D3 and D13; the M0 capture spike checks the approach on the hosted database)
- Date: 2026-12-14
- Phase: Mycroft M0 (`docs/mycroft-plan.md`)

## Context

Production would read real SQL Server change data capture (CDC). The demonstration host is a shared SQL Server where CDC probably cannot be enabled (it needs sysadmin and the Agent). The demonstration still has to show "a write from anywhere is noticed", including a write typed in SSMS.

## Decision

Everything above one interface, `IChangeCaptureProvider`, is identical for two providers: a **simulated** one (AFTER triggers write CDC-shaped rows with a rowversion, an LSN-like position, retention and a pausable capture agent into a `cdcsim` schema) and a **real CDC** one (`SqlServerCdcProvider`, written and unit-tested against recorded result sets). `Mycroft:Capture:Provider` selects one. The Simulator writes `dw.*` only through narrow `EXECUTE AS OWNER` stored procedures, never by giving the API login write access. The Sources screen carries a "Simulated capture (demonstration environment)" badge, and says "not yet verified against a live instance" for the real provider until the production-path phase.

## Consequences

Triggers see writes from any session, model lag and retention, and can be removed without trace, which a C# journal could not do. The cost is a trigger on each captured table (measured by the M0 spike) and an honest limit: the simulator does not reproduce every CDC behaviour (the plan lists them). A capture allow-list keeps free-text and resident columns out.
