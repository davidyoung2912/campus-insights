# About, introductions and Home for the industry expansion (V0 to V7)

| Part | Files owned | Status |
|---|---|---|
| A | Campus Insights About site (`src/features/about/{domain,ui}`) | built; not seen in a browser |
| B | Campus One About site (`src/features/about/suite`) | built; not seen in a browser |
| C | Campus Living and constituent app About sites (`about/living`, `about/constituent`) | built; not seen in a browser |
| D | First-sign-in introductions and persona Home pages | built; not seen in a browser |

## Summary
The request: expose what docs/industry-expansion-plan.md (V0 to V7) added, in every About site, introduction and Home page it affects, with new About pages where useful. Four parts with separate files, run side by side. Nothing is committed.

Checked together: `npm run test` (1639 pass), `npm run lint`, `npx tsc -b`, `npm run build`.

## What the code does today
Each V phase added only a few lines to `about/domain/latest.ts` and `personaIntros.ts` (commits c69be34, 54c1143, 32e57ab).

## Risks
Claiming something planned but deferred (see each V plan's "what changed" notes). The code is the authority.

## What shipped
- Insights About: nine pages in a "The work" menu group (words in `about/domain/expansion.ts`).
- Campus One: What You Can Do (`/one/work`) and Across the Apps (`/one/together`).
- Living: Ask the office, Access and lockouts. Leasing: Group and summer stays, For the leasing team. Crew: Unit records and checks. Family and Connect gained nothing to describe.
- Introductions (`shared/persona/expansionIntros.ts`) and a "New for you" card on Home.

## Menu gaps (fixed)
- Marketing screen now links to Predictions and Value record. Marketing still has no Work tab: that would need ACTIONS.WRITE, which the role does not hold.
- Assets and Performance screens link to Why NOI moved (shown with FINANCE.READ).
- Mycroft screen links to the Automation builder (AUTOMATION.MANAGE), and `GET /automations` now accepts ACTIONS.WRITE or AUTOMATION.MANAGE; before, the Data Administrator was refused the list. Needs a `dotnet` run.

## Open decisions
None.
