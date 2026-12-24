# Workspace Cards: rail card mocks

| Phase | Scope | Status |
|---|---|---|
| C1 | Card picker on the rail card, At a Glance kept as it is, **Recently Changed** mock | built, not yet checked in a browser |
| C2 | Active Scope and Data Freshness mocks | built, not yet checked in a browser |
| C3 | Comparison Tray, Quick Notes and Save & Sync mocks | built, not yet checked in a browser |
| C4 | Workflow Progress, Live Activity and People Here mocks | built, not yet checked in a browser |
| C5 | Phone access, About page, theme and accessibility pass | not started |

Resume at: **C5**.

Changed after C4: the picker is a dialog opened by a **Switch card** button at the card's foot, not a drop-down on the title bar, and lists the cards in four groups.

Added after C4: **My Focus** (the next three things to do, with due times; opens Work).

Changed in C4: Workflow Progress shows step 3 of 5, not the 4 of 6 proposed, so that it agrees with the Case drawer it opens.

From `CampusOne_Workspace_Cards_and_Persistent_Widgets_Proposal.md`. As with the Workbench drawers (`drawers-mock-plan.md`), the new cards are
**static mocks to show intent**: nothing is read from or sent to the server.

## Summary

The card under the left rail becomes a card host. Its title bar names the card on show, and **Switch card** at its foot offers the others.
**At a Glance** (pinned and recent pages, open actions, definitions) stays the default and is the only card with real data.
Every mock card carries a small "Sample" tag, and tells the drawers' story about Union Yard (W-002).

The rule from the proposal: **the card summarizes or starts; the drawer or page completes.** So each card's link opens the matching Workbench drawer.

## What the code does today

- `src/shared/rail/RailFrame.tsx`: the frame, with a fixed "At a Glance" title bar. Used by every app.
- `src/app/shell/RailCard.tsx`: the Insights card, mounted at `src/app/shell/Shell.tsx:182`. It renders nothing when it is empty.
- `src/shared/rail/AppRailCard.tsx`: the other apps' card (pinned and recent pages).
- `src/styles/layout.css:106-127`: the card shows only at 1024px wide and 600px tall or more.
- `src/app/shell/Shell.tsx:77-79`: the open drawer's state, and `pickDrawer`, which a card link can reuse.
- `src/features/workbench/ui/Switcher.tsx`: a drop-down list with Escape handling, the pattern for the card picker.
- `src/features/workbench/domain/lastDrawer.ts`: keeping a choice per device, the pattern for the chosen card.

## Proposals

### Card host

- One card at a time: the rail is 14rem wide, so stacked cards would squeeze out the tabs.
- Picker behind **Switch card**: At a Glance first, then the mocks. The choice is kept per device through `deviceStorage`.
- No collapse button: built in C1, then removed because it did little for the user.
- With a mock card chosen, the card always shows, even when At a Glance would be empty.
- Code: `features/railcards/` (`domain/sample.ts`, `domain/lastCard.ts` with a test, `ui/`). Mock content is lazily loaded.
  `RailFrame` gains an optional header control, so the other apps do not change.
- Campus Insights only.

### Cards

| Card | What the mock shows | Clicks that work (on screen only) | Link opens |
|---|---|---|---|
| At a Glance (real) | Unchanged. | All as now. | |
| Recently Changed | "Since your last visit, yesterday 4:10 PM". Three or four changes: what, where, how long ago, who or what made it. One is marked **Mycroft finding** (the NOI gap), the rest are routine updates. | All / Findings filter; mark reviewed. | Finding: Signals. Routine: Context. |
| Active Scope | Scope name, reporting period, "1 of 16 properties", scenario, "affects 6 parts of this page". Says it is a sample and changes nothing. | Change scope lists sample choices and redraws the card. | Explore |
| Data Freshness | Overall state, last refresh, Financial, Leasing and Maintenance feeds, one Delayed with what it affects. State in words and icon, not colour alone. | Refresh shows a pretend run. | Trust |
| Comparison Tray | Three properties with remove buttons. | Add this page's sample property, remove, clear. | Compare |
| Quick Notes | One private note, "Saved · just now". | Type (held in memory, gone on reload); convert to task and share show a pretend confirmation. | Work, Collaborate |
| Save & Sync | All saved, last sync, per-item rows. | Simulate offline: 2 pending, then synced. | |
| Workflow Progress | Variance review, 3 of 5 steps, blocker, next step. | | Case |
| Live Activity | Three events arriving one by one (no animation when Reduce motion is on). | Pause. | Signals |
| People Here | Two colleagues viewing or editing. | | Collaborate |

Left out: Quick Capture (field apps), Recently Viewed and Shortcuts (At a Glance already does this), My Focus and Selection Summary
(overlap Workflow Progress and the tray; My Focus was added later at the user's request), Connection Status (overlaps Data Freshness).

## Phases

Each phase is one commit, checked with `npm run test`, `npm run lint`, `npx tsc -b` and `npm run build`. No database or .NET work.

- **C1**: host, picker, stored choice and Recently Changed. This alone is demonstrable.
- **C2**: Active Scope and Data Freshness.
- **C3**: Comparison Tray, Quick Notes, Save & Sync.
- **C4**: Workflow Progress, Live Activity, People Here.
- **C5**: a way to the cards on phones (a "Cards" tile in the Workbench picker), About page words marked Preview, themes and high contrast, code map notes.

## Risks

- A mock beside real figures could be read as real. Each mock has the "Sample" tag, and At a Glance has none.
- Height: at 600px the card body is only a few rows. Each mock must lead with its most important line; the body scrolls.
- Active Scope could disagree with the real context bar. The tag and its wording must make clear it is not wired to it.

## Open decisions

Recommendations in brackets; C1 goes ahead on them unless changed.

1. One card at a time, or up to two stacked on tall screens? (one)
2. Campus Insights only, or the other apps too? (Insights only; they can take the host later with their own sample data)
3. Do phones need the cards? (only if demonstrated on a phone; otherwise drop that part of C5)
4. Is C4 wanted? (optional: C1 to C3 cover the proposal's recommended set, apart from real data behind them)
