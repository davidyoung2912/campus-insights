# About sites: Collaboration pages

## Status

| Phase | What | State |
| --- | --- | --- |
| K1 | Shape, renderer, routes, menu, gate | built |
| K2 | Campus One Collaboration page and overview band | built |
| K3 | The eleven app pages | built |
| K4 | Checks (test, lint, tsc, build), code map | built; all pass; not seen in a browser |

## Summary

A Collaboration button right after Intelligence on the Campus One About site and all eleven app About sites. Campus One states collaboration as a core feature, in detail; each app says how it uses it.

## What the code does today

- Menus come from page lists: `src/features/about/domain/content.ts`, `suite/domain/content.ts`, `living/domain/content.ts`, `constituent/domain/content.ts` (`constituentPages`).
- Intelligence is the model to follow (`ui/AgentViews.tsx`, `suite/ui/SuiteIntelligence.tsx`).
- Collaboration is built in phases C0 to C10 and SL1 to SL5 (`docs/collaboration-*-plan.md`); Slack is simulated; the five proposed apps have no server.

## Proposals

- Data: `features/about/domain/collaboration/` (one file per app, shared types), `suite/domain/collaboration.ts`.
- Views: `ui/CollaborationViews.tsx`, `suite/ui/SuiteCollaboration.tsx`; sub pages kept in `?view=`.
- Labels: Built only for what exists in the code; Partly built; Proposed. Every proposed app is all Proposed.
- Gate: `src/gates/aboutCollaboration.test.ts`.

## Risks

- Claims drifting from the code: the gate checks labels and wording, not behaviour.
- Several collaboration phases have not had their database scripts confirmed run; pages describe what is built, as the other About pages do.

## Open decisions

None.
