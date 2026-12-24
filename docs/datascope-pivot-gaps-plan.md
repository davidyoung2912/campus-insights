# DataScope: closing the pivot reporting gaps

Source: `Campus_One_DataScope_Self_Service_Pivot_Reporting.md`. Builds on `datascope-plan.md` (complete, running and passing).

## Status

| Phase | Scope | You run | Status |
| --- | --- | --- | --- |
| P1 | Demonstrable: screen-only gaps | None | Built 23 December 2026; web checks pass |
| P2 | Trust: freshness, export context, exclude filters | `dotnet` | Built 23 December 2026; web checks pass, builds and runs |
| P3 | Reports: description, notes, team sharing, measure catalogue | `dotnet`, SQL | Built 23 December 2026; web checks pass, builds and runs |
| P4 | Data and depth: new figures, column subtotals, numeric filters | `dotnet`, SQL | Defined, next month. **Resume here** |
| P5 | Connected: Mycroft link, Winston summary | `dotnet`, maybe SQL | Defined, next month |

## Summary

Most of the document is already built. P1 closes what needs no server or schema change, so it can be shown as soon as the web checks pass.

## What the code does today

- Fields are a grouped list with no search (`src/features/datascope/ui/Shelf.tsx:115`).
- A figure's formula is only a hover tooltip (`Shelf.tsx:95`).
- The period is two date boxes (`Shelf.tsx:153`).
- Editing a saved analysis keeps its old address (`SaveDialog.tsx:23`), and changing the arrangement drops the `saved` key, so it cannot be overwritten. The server's update already accepts a new address (`AnalysisService.cs:50`).
- Export notes give the number of filter values, not the names (`DataScopeExportService.cs:34`).
- Filters only include (`AnalysisSpec.cs:6`).

## P1: proposals (web only)

1. **Field search:** one search box over fields and figures, matching labels (and synonyms only if the catalogue already sends them).
2. **Definitions:** a "What these figures mean" disclosure under Figures, showing each formula by tap and keyboard.
3. **Quick periods:** Last 30 days, Last 90 days, Last 12 months, This year, filling From and To from the as-of date. For month-grain datasets, offer month-based ones only. They are fixed dates once chosen, not rolling.
4. **Update saved:** remember the opened analysis while it is being changed, and offer "Update saved" beside Save (own items only).

Logic goes in `features/datascope/logic/` with tests. Buttons need icons. Checks: `npm run test`, `npm run lint`, `npx tsc -b`, `npm run build`. One commit, "Phase P1: ...", when asked. Add a note to `code-map.md`.

**Demonstration:** open DataScope, search for a field, read a figure's definition, choose Last 90 days, pivot, save, change it, Update saved, export.

### What shipped in P1

As proposed, with these choices: field synonyms are searched (figures have none in the catalogue); month-grain datasets offer Last 3, 6 and 12 months and This year, ending with the last complete month; "Update saved" asks to confirm for every analysis, adds the sharing warning when others can open it, and is not offered for stories. The opened analysis is forgotten on Start over, on a starter question, on removal, and on leaving the screen.

### What shipped in P2

As proposed, with these choices. `SpecFilter.Exclude`; in an address the field is written `!FIELD`, so `SavedRules` needed no change; leaving out a member keeps rows with nothing in the field; the Connect agreement narrowing applies an exclusion before sending the agreements on. Freshness (`Domain/DataScope/Freshness.cs`) maps each dataset to its `ops.DatasetRefresh` feeds, with budget and forecast comparisons adding theirs; the period is complete only when it ends before the day of the oldest load; a dataset with no recorded feed (service, feedback, events, amenities, Crew, Connect) says so without a warning. The screen warns only when a feed is not current. Exports name filtered members (read under the other filters; values with no data are counted), add each figure's formula and the freshness line.

### What shipped in P3

As proposed, with these choices. Team sharing uses the five team roles that collections and queues already use; a person need not hold the role to share with it. A team item opens, lists and can be discussed only by holders of that role and its owner. History keeps what a change replaced (arrangement or story steps only, not renames), at most 20 (untuned), for the owner; restoring is an ordinary update, so it can be undone. Items saved before P3 have no history until changed. Figure governance is shown under "What these figures mean": a figure that names a metric takes that metric's owner, certification and version (stored definitions on the staff catalogue, the registry's for team apps); any other is "Not certified" with an owner by dataset. The effective date is one constant (1 December 2026, untuned) and limitations are derived from how the dataset and figure are defined. Exports are unchanged.

## Later phases

- **P2.** Last refresh and stale warning per dataset from `ops.DatasetRefresh`, and whether the period is complete; filter names, definitions and freshness in exports; exclude filters (compiler, address, `SavedRules` and screen).
- **P3.** Description, intended use and notes on `app.Analysis`; team sharing; version history; owner, effective date, limitations and certified label per figure.
- **P4.** Gross potential rent and lease cancellations (source, KPI dictionary and fixture first); subtotals across two column fields; filters on figure values.
- **P5.** Open in DataScope from a Mycroft signal; Winston summary of the result on screen, using only its figures.

Not planned: choosing aggregations, personal calculations, renaming labels. They work against fixed definitions.

## Risks

- A quick period read as rolling: label the dates that result.
- Update saved on a shared item changes it for everyone with the link: say so on the button's confirmation.

## Open decisions

1. Should record drill-down need its own permission? Assumed no (unchanged).
2. Team sharing: **by role** (decided 23 December 2026). No list of named people.
