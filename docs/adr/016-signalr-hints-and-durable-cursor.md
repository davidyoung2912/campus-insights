# ADR-016: SignalR carries hints; a durable change cursor is the guarantee

- Status: Proposed (becomes Accepted when you confirm D8 after the M0 real-time probe)
- Date: 2026-12-14
- Phase: Mycroft M0 (`docs/mycroft-plan.md`)

## Context

Findings and briefing lines should reach a person the moment they exist, but a shared host may block WebSockets, idle the app or drop connections. A push channel that is the only way to learn of a change loses events.

## Decision

SignalR (`/hubs/mycroft`, authorised, user id from the `sub` claim) pushes **hints** only: a public GUID plus a fixed code, never a number or text, so the client refetches the authorised representation through REST. `mycroft.ChangeFeed` holds one small row per user-visible change with an increasing sequence, and `GET /mycroft/changes?after=` returns what happened since the client last looked (on connect, reconnect, focus, and every 60 s while the hub is down). Transport falls back automatically (WebSockets, server-sent events, long polling); there is no second real-time mechanism. The access token travels in the query string only for `/hubs/*`, and request logging stays at Warning.

## Consequences

The product works on any host and is merely less instant on a poor one. The M0 probe (a temporary anonymous `/hubs/probe`) reports which transport the test host allows. The hub, CSP `connect-src`, Vite proxy and service-worker denylist change with it, and an identifier-exposure test serialises every hint type.
