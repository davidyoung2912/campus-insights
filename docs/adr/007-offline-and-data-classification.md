# ADR-007: The app shell works offline; business data never does

- Status: Accepted
- Date: 2026-12-06
- Phase: 0 (built in Phase 6a)

## Decision

Offline support covers the app shell and static assets only. No API response is stored in a service-worker cache, IndexedDB or `localStorage`. The only things kept on the device are display settings, the in-memory session, diagnostics and the query cache (cleared on sign-out). The UI always shows whether it is online and when its data was last refreshed. There is no offline write queue. Phase 6a adds a data classification table and a guard test over the service-worker configuration.

## Consequences

Financial, partner and ownership figures are never available offline. Offline shows the shell and an explicit "live data unavailable" state.
