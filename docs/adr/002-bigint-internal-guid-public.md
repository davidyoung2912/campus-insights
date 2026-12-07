# ADR-002: BIGINT keys inside, GUID public ids outside

- Status: Accepted
- Date: 2026-12-06
- Phase: 0 (applies from Phase 1)

## Context

The architecture and API documents make this non-negotiable. `princess` already follows the same pattern (`Id BIGINT IDENTITY`, `PublicId UNIQUEIDENTIFIER`).

## Decision

Every relational primary and foreign key is `BIGINT`. Every API-addressable entity has a separate `PublicId UNIQUEIDENTIFIER` with a unique index. GUIDs are resolved to internal keys only in the trusted data-access layer, after authorization. No BIGINT surrogate key appears in a route, JSON body, query string, cursor, export, notification, JWT claim, browser state, client-visible error, telemetry or AI tool. A GUID never grants access.

## Consequences

Enforced by guards, not by review alone: `scripts/check-schema` (Phase 1), OpenAPI contract tests (Phase 2b) and a front-end guard in `src/gates/` (Phase 4a). Business measures such as counts and amounts are still numbers; the rule is about surrogate identifiers.
