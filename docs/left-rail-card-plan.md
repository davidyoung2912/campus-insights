# Left-rail card (Campus Insights)

An app-level card at the bottom of the desktop and large-tablet left rail. Small phases, each one complete and demonstrable, so work can stop after any of them.

## Status

| Phase | Scope | Needs .NET or SQL | Size | Status |
|---|---|---|---|---|
| L1 | Pinned and recent pages | no | small | built, not yet checked in a browser |
| L2 | As-of date and current scope | no | small | built, not yet checked in a browser |
| L3 | Related pages | no | small | built, not yet checked in a browser |
| L4 | My open items | .NET build and tests | medium | built; .NET not yet run, not checked in a browser |
| L5 | Definitions for the page's metrics | no | medium | built, not yet checked in a browser |
| L6 | Since your last visit | no | small | built, not yet checked in a browser |

All phases are built. What is left: the L4 .NET build and tests, and a look in a browser.

L4 as built: no existing endpoint gave scoped open and overdue counts, so choice B was taken: `GET /actions/summary` (optional region and property). It counts every open action in the scope, not only the signed-in person's. It links to Work's "All in my scope" view, which narrows by property but not by region and lists at most 100 rows, so the list can differ from the count.

L5 as built: no page map. The card lists the metrics of the figures on screen that have a "?" button, six before "Show all". Pages without such figures show no list.

L6 design and as built: no backend work was needed. The card shows counts from the existing `/me/since` (now yours, new exceptions, decided) and links to Home, which already lists them. Wins stay on Home only.

After L6, at the user's request: the card is styled after a dialog ("At a Glance" title bar, plain scrolling body, anchored to the foot of the rail), L2's "As of" line is removed, and the groups lose their headings in favour of a thick blue line.

All apps, at the user's request: Family, Crew, Leasing, Connect and Campus Living now have the card with pinned and recent pages (Living also says how many things need you). The other lines stay in Campus Insights, whose data and permissions they depend on. The "Campus Insights shell only" scope in the summary no longer holds.

L1 as built: as planned. The page catalogue is loaded for every signed-in person, so titles come from it. The card shows from 1024px wide and 600px tall.

L2 as built: the line is the first thing in the card. The scope is left out for a persona whose screens have no context bar, and the card then shows the date alone.

L3 as built: a "Related" list under the pin button, from `src/app/routes/relatedPages.ts`, with its gate in `src/gates/relatedPages.test.ts`. It links only to pages that need no id and leaves out pages the card already lists, so it can show fewer than three.

## Summary

The rail below the tabs is empty from 1024px up. L1 alone gives a demonstration: pin the page you are on, move around, and jump back. L2 to L5 add to the same card. Campus Insights shell only; phone layout and the other apps do not change.

## What the code does today

- `src/app/shell/Shell.tsx:159-170`: the `nav.tabs` rail holds the brand and the tab links, nothing below.
- `src/styles/layout.css:93-101`: from 1024px the rail is a sticky, full-height flex column.
- `src/app/shell/Shell.tsx:76` with `src/shared/pages/pageFor.ts:18`: the current page is matched to a catalogue entry with `key`, `title` and `route`.
- `src/shared/winston/useRecordTrail.ts`: a page trail exists, in memory only and meant for Winston. The card keeps its own list and leaves that one alone.
- `src/shared/ui/LinkList.tsx:18-31`: pins are per list and per device. There is no app-wide page pin.
- `src/shared/demo/useDemoDate.ts`: the as-of date (used by L2).

## Proposals

One card, `RailCard`, pushed to the bottom of the rail. Rules live in a framework-free module (`src/app/routes/railCard.ts`) with tests; the component only draws.

- **Pinned and recent (L1):** a "Pin this page" button (icon and words), up to 3 pins, then recent pages excluding the current one, 5 rows in all. Stored through `deviceStorage` as page key, title and path. Rows are shown only if the page is in the signed-in persona's catalogue.
- **Scope (L2):** one line above the list, such as "As of 23 Dec 2026 · Northeast region".
- **Related (L3):** up to 3 links from a fixed map by page key, filtered to what the persona can open. A test checks every key exists.
- **Open items (L4):** open and overdue action counts for the current scope, linking to Work. Counts come from the server.
- **Definitions (L5):** the names of the page's metrics, each opening its plain-language definition.
- **Since your last visit (L6):** design when reached.

## Phases

Each phase ends with `npm run test`, `npm run lint`, `npx tsc -b` and `npm run build`, updates this table and adds a note to `docs/code-map.md`. No browser testing, so the layout is for you to look at.

- **L1:** `railCard.ts` and tests, `RailCard`, rail styles (hidden below 1024px and on short screens), mount in `Shell.tsx`, pin icon and its movement in `motion.css`. First confirm every persona receives the page catalogue; if not, take titles from the navigation data.
- **L2:** scope line, from the demo date and the context model.
- **L3:** related-page map and test.
- **L4:** confirm an existing endpoint gives scoped counts. If none does, stop and report before any backend work.
- **L5:** confirm definitions are already served. Same stop rule.
- **L6:** a line of counts from the existing since-your-last-visit summary.

## Risks

- The rail is short on a landscape tablet. The card scrolls within the space left and is hidden when that is too small.
- Tablets held upright below 1024px get the bottom tabs, so the card must never be the only way to reach something.
- Stored paths may contain public IDs (never internal keys), and another persona on the same device must not see them: entries are kept per signed-in user and cleared of pages the persona cannot open.
- The card adds to the first load. Keep it small and check the build output.

## Open decisions

The default applies unless you say otherwise.

1. Pins and recents per user and persona on this device, not synced (default).
2. Pinning from the card only, not from each page header (default).
3. The About pages are not updated until you ask (default).
