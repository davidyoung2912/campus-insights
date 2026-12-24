# Workbench drawers: static mocks

| Phase | Scope | Status |
|---|---|---|
| D1 | "Workbench" tab, drawer picker, shared mock shell, Work and Signals | built, not yet checked in a browser |
| D2 | Context, Brief, Case | built, not yet checked in a browser |
| D3 | Collaborate, Explore, polish (themes, phone, high contrast) | built, not yet checked in a browser |
| D4 | Picker grouped as My Work, Understand, Share; Watch drawer; Switch button | built, not yet checked in a browser |
| D5 | Compare and Trust drawers | built, not yet checked in a browser |
| D6 | Outcomes and What If drawers, About pages | built, not yet checked in a browser |

From `CampusOne_Contextual_Drawers_Proposal.md`. These are **static mocks to show intent**: nothing loads, saves or sends.

## Summary

The right-edge "Tools" tab becomes **Workbench**. It opens a picker of drawers. Tools and Winston/Hudson keep working as they do now.
The idea that makes this more than a toolbox: every drawer tells **the same story** about one property (Union Yard, W-002: full, but NOI under budget),
so a demo can walk from "something changed" to "here is what we did about it" without leaving the page.

## Today

- `src/app/shell/Shell.tsx:194` draws the `tool-tab`; `:200`-`:201` draw the Tools drawer and Winston.
- `src/app/routes/rightPanel.ts:5` holds the one right-hand slot (`tools` or `winston`).
- `src/shared/ui/DockPanel.tsx` (wide) and `Dialog` (narrow) give the header, Close and focus handling. The mocks reuse them.

## Drawers

The picker is a two-column grid of tiles, each with an icon, a name and one line of teaser, so it is useful before anything is opened
("3 due today", "2 new findings", "1 mention"). Each mock keeps a slim switch strip at the top to move between drawers.

| Drawer | Question | What the mock shows |
|---|---|---|
| Tools (real) | What can I do here? | The existing drawer, unchanged. |
| Work | What must I do? | Counts, a "start here" card with the reason it is first, due today, waiting on others, the week ahead. |
| Signals | What changed? | Mycroft findings: what, where, why it matters, evidence sparkline, what is not yet known, Assign / Investigate. |
| Context | What am I looking at? | Property header, four figures with trends, related apps (Leasing, Crew, Projects), people, recent activity. |
| **Brief** (new) | What do I say about it? | A one-page meeting brief: three-line summary, talking points, questions you are likely to be asked with sourced answers, open decisions. |
| **Case** (new) | Where have we got to? | The thread that joins the others: finding, analysis, discussion, task, decision on one timeline, with owner, next step and progress. |
| Collaborate | Who else is in it? | A thread anchored to the variance, mentions, a handoff, a recorded decision marked as different from a comment, a composer. |
| Explore | What else is in the data? | DataScope entry: a small expense cross-tab and bar chart, suggested questions, saved explorations. |

**Guide is dropped**: it would be a second Winston. Winston gets a tile in the picker that opens the real drawer, and the mocks offer "Ask Winston" in the same way.

## Proposals

- One folder, `features/workbench/`: `domain/sample.ts` (all the invented content, one story), `ui/WorkbenchPicker.tsx`, `ui/MockDrawer.tsx` and one file per drawer, lazily loaded. One stylesheet, `styles/workbench.css`, using the theme tokens.
- `rightPanel.ts` gains a `bench` kind with the chosen drawer; it stays docked across pages as Tools does.
- The same content shows on every page. (The "Preview · sample data" chip was removed after D2, on request.)
- Mock buttons look real and do nothing. The composer is read-only.
- No API, SQL or permissions. The only saved state is the code of the last open drawer, kept on the device (`domain/lastDrawer.ts`), so Workbench reopens on it. The Switch list has no way back to the picker (removed on request), so the picker shows only until a first drawer is picked on a device. Charts are small hand-written SVG.
- Phone: the edge tab is hidden below 1024px, so add an icon-only Workbench button to the top bar. Alt+T still opens Tools.

## Shipped in D1

`features/workbench/` (picker, Work, Signals), `styles/workbench.css`, the `bench` kind in `rightPanel.ts`. Changed from the plan: the top bar has a Workbench button at every width, not only on phones,
so it can be reached while a drawer is docked over the edge tab. Unbuilt drawers show "Coming next". 

## Shipped in D2

Context, Brief and Case mocks (`ContextMock.tsx`, `BriefMock.tsx`, `CaseMock.tsx`), their content in `sample.ts`. No change from the plan. Resume at D3 (Collaborate, Explore, polish): add the mock to `MOCKS` and set `ready` in `sample.ts`.

## Shipped in D3

Collaborate and Explore mocks (`CollaborateMock.tsx`, `ExploreMock.tsx`), so every drawer is now mocked and the "Coming next" state is gone. Polish: the switch strip scrolls to the open drawer's chip, and the sparkline and trend lines stay visible in forced colours.
Themes, phone width and high contrast were checked only by reading the CSS against the tokens; how they look is still to be judged in a browser. The mocks are complete; nothing further is planned.

After D3, on request: the switcher is pinned to the top of the drawer, with one line under it saying what the figures relate to (the `scope` in `sample.ts`). That line replaces the drawer's question, which now shows only on its picker tile.

Each group has one colour, for its tiles, heading and drawers' frames (header, selected chip, context pin, section headings): blue for My Work, teal for Understand, gold for Share. Cards are not tinted, so red, amber and green keep their meaning.

## D4 and D5: grouped picker and three more drawers

All mock data, about Union Yard, at the same finish as the first seven. Winston and Tools stay on the top row with no heading; the divider under them stays.

| Group | Drawers, in order |
|---|---|
| My Work | Work, Case, Watch |
| Understand | Signals, Context, Explore, Compare, Trust |
| Share | Brief, Collaborate |

The switcher chips follow the same order.

| Drawer | Question | What it shows |
|---|---|---|
| Watch | What am I keeping an eye on? | Followed figures, each with the limit set, where it stands now with a trend against the limit, what has tripped, and a mock "Watch something else". |
| Compare | Is this unusual? | Union Yard against similar properties and its own last year: NOI gap, utilities per bed, occupancy, as bars and a small table, saying what makes the peers similar. |
| Trust | Can I rely on this? | When each figure was last updated, what is missing (the corrected water invoice), how it is defined and what is not recorded. |

- **D4 (shipped):** group headings in the picker, the Watch mock (`WatchMock.tsx`). Added on request: the row of chips is replaced by a small **Switch** button under the context line (`Switcher.tsx`), which drops down the drawers under the same headings.
- **D5 (shipped):** Compare (`CompareMock.tsx`) and Trust (`TrustMock.tsx`). Compare sets Union Yard beside four similar properties and its own last year (bars, then rank and range); Trust gives a verdict, when each figure was updated, what is missing, definitions and what is not recorded. Utilities per bed is the Explore actual over 850 beds; the peer and last-year figures are invented. No change from the plan. All ten drawers are mocked; nothing further is planned.

Requests is left out: it overlaps Waiting on others in Work.

## D6: Outcomes and What If

Two drawers for what comes after: whether an action did anything, and what would change the gap. Still mock data about Union Yard.

| Drawer | Group | Question | What it shows |
|---|---|---|---|
| Outcomes (after Watch) | My Work | Did it work? | Three earlier actions, each figure before and now, as moved, not moved or too early, with a note that movement does not show cause. |
| What If (after Trust) | Understand | What would change it? | The $212K full-year gap under three changes, the assumptions, and that these are not a forecast. |

The What If scenarios are not the Forecast screen's; if the drawer ever becomes real it should use those. All twelve drawers are mocked. The About Workbench pages describe both (Partly built in Campus Insights, Proposed elsewhere).

## Risks

- A static figure could be read as real next to the live page: nothing on screen marks it as sample data.
- The story will not match whichever property the page has selected.
- Checks are `npm run test`, `lint`, `tsc -b` and `build`; how it looks is yours to judge in the browser.

## Open decisions (defaults used unless you say otherwise)

1. Tab name: **Workbench** (or "Panels").
2. **Insights frame only.** Living, Family, Crew, Leasing and Connect keep their Tools tab, since these mocks show staff data.
3. Keep **Brief** and **Case** as the two additions.
