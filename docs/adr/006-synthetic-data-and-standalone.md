# ADR-006: Fictional data only, and a standalone product

- Status: Accepted
- Date: 2026-12-06
- Phase: 0

## Decision

Campus Insights is standalone. Nothing in the repo or the UI names or implies a real company, and no real tenant, employee, resident or financial data is ever loaded. The fictional operator "Northstar Student Living" appears only inside the synthetic data. The UI shows a persistent "Illustrative demo data" label. `npm run standalone:check` and a test in `src/gates/` fail if a real company name appears.

## Consequences

Documents written before this decision were scrubbed in Phase 0: the pitch and research documents and the presentation were removed (they are about a real company; recoverable from git history at commit 958f513), file names and disclaimers were made generic. Two requirements documents still contain anonymised passages derived from that earlier public research; trim them when convenient.
