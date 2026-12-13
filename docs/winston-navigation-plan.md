# Winston navigation plan

## Status

| Part | What | Status |
|---|---|---|
| N1 | Destination registry: pages and their sections, server-built routes, permission-filtered (`Domain/WinstonDestinations.cs`) | Built, awaiting your `dotnet` run |
| N2 | `[[go:page/section]]` markers in answers become `links` (`AiAnswer.links`); typed "take me to…" and cited metrics and the glossary add links | Built, awaiting your `dotnet` run |
| N3 | Winston knows the section in view (`context.page.sectionId`, an id only, ignored when the page has no such section) | Built, awaiting your `dotnet` run |
| N4 | Client: Go to links on answers, Sections on this page list, direct "take me to…" in the sheet, Ctrl+K finds sections | Built (front end checked: tests, tsc, lint, build) |
| N5 | Arrival: the section's heading is outlined for a moment, and "Winston pointed you here · Back to Winston" | Built, not checked in a browser |
| N6 | Briefing items and notifications point at a section (`WinstonBriefing.cs`, `notificationLink.ts`) | Built |
| N7 | Gates and tests: `src/gates/winstonLinks.test.ts`, `WinstonDestinationTests.cs`, evaluation row in `docs/ai-evaluation.md` | Built |

## Summary

Winston could name pages but not places inside them. Every page with sections (`shared/sections`) now has a stable address, `#sect-<page>-<section>`, and the server holds one registry of those places. Winston's answers, typed requests, the briefing, notifications and Ctrl+K all use it, so a link always opens the section and scrolls to it.

## What the code does

- `WinstonDestinations` lists 72 places: Winston page key, section id, the anchor page name the client uses and a title. `Route(...)` is the only code that builds a route: the page's route pattern from `WinstonPageCatalogue`, a validated public property id or registry metric code for a parameter, then the fragment. No permission means no route.
- The model may write `[[go:finance/receivables]]`. `Resolve` replaces it with the plain label and returns a link only for a registry entry the person may open; anything else (a path, a URL, `#`, `?`) is dropped. The model is told the codes it may use for this person in the turn, not in the cached system text.
- `/ai/ask` returns `links` (SECTION, PAGE, KPI) beside `nextSteps`. `AiNextSteps` is unchanged: its routes still cannot carry a fragment.
- `/winston/pages` returns `destinations` (fixed routes only). The client matches typed words against them (`shared/winston/destinations.ts`) and builds nothing.
- `SectionedPage` publishes its section ids and the one in view (`shared/sections/sectionContext.ts`, in memory); the Winston sheet sends only that section's id.

## Decisions (yours)

- Section ids are a contract while we are in proof-of-concept: renaming one breaks saved links, and `src/gates/winstonLinks.test.ts` fails when a registry entry no longer matches a real section or its title.
- Link chips are filtered by permission on the server.
- The client sends ids, never figures. Winston reads figures from its own tools.

## Not built, and why

- Regional view of the Performance page has no section links of its own (it shares the Leasing ids).
- The page walk-through still uses the catalogue's fixed text; the sheet adds a Sections on this page list that opens each section instead.
- An unnamed property page: links to `property` sections need a property id, so they appear only when the person is already on a property.

## Risks

- A section renamed on the client without the registry is caught by the gate; one added without a registry entry is caught by "covers every section".
- Leaving a page closes the Winston panel (the panel belongs to the page it opened on), so Back to Winston reopens it on the new page.

## Run this

1. `dotnet build`
2. `dotnet test` (new: `WinstonDestinationTests`; existing Winston and AI tests)

No SQL scripts.
