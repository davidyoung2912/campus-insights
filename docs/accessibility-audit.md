# Accessibility audit (WCAG 2.2 AA target)

Status: **partly automated, partly needs a person.** This document records what is checked by machine on every run and what has not been done. Nothing here claims conformance: a conformance claim needs manual testing with assistive technology, which has not been done (the project rules also exclude browser testing in this build).

## Checked automatically

| Check | Where | Covers |
|---|---|---|
| jsx-a11y lint rules | `npm run lint` (oxlint) | labels, roles, alt text, interactive semantics |
| Colour contrast of every declared pair, in light, dark and high-contrast themes | `npm run contrast` (`src/shared/design`) | 1.4.3, 1.4.11 |
| Static source rules | `src/gates/accessibility.test.ts` | every `img` has `alt`; no click handler on a non-control; no positive `tabIndex`; `target="_blank"` links carry `noopener`; raw form controls name themselves; `:focus-visible` and `prefers-reduced-motion` exist and no outline is removed without a replacement; every screen draws a page header; `lang="en"`; zoom not disabled |
| Dialogs trap focus and close on Escape | `useDialog` (shared hook, tested) | 2.1.2, 2.4.3 |
| Tables use `caption`, `scope` headers | new screens, by convention and review | 1.3.1 |
| Status is never colour alone | badges carry a word and an icon | 1.4.1 |

## Not yet done (needs a person)

1. Screen reader pass (NVDA with Firefox or Chrome, VoiceOver on iOS) over sign-in, a dashboard, a table, the assistant, a dialog.
2. Keyboard-only walk of every route, including the tab bar, rail and context bar; confirm focus order and that focus returns after a dialog closes.
3. Zoom to 200% and 400% reflow at 320 CSS px wide; text-spacing override.
4. Target size (2.5.8) of the smallest controls on the phone layout.
5. Hand-built SVG charts: confirm each has a text alternative or an adjacent data table, and that tooltips are reachable by keyboard (ADR 012).
6. Reduced-motion and high-contrast settings in a real operating system.
7. Session timeout and re-authentication behaviour (2.2.1).

## How to close it out

Record each pass here with the date, tester, tool and version, the routes covered and every defect with its fix. Fix defects before claiming a level.

## Winston surfaces to include in the manual pass (added 2026-12-07)

The docked panel from 1024 px (not modal: check focus moves in, Escape closes it, focus returns, and the page beside it stays usable at 200% zoom), the review-and-confirm step (labels, announced preview and errors), the page walk-through, and the use report table. None of these has been tried in a browser or with a screen reader.

## Campus Family, Crew, Leasing and Connect (added 2026-12-15, CE5)

Covered by the same automated checks (lint, contrast, `accessibility.test.ts`). Not tried in a browser or with a screen reader: the shared constituent shell and its bottom tab bar, the invitation page, the simulated signing and payment dialogs, the Crew field screens on a phone (target size, 2.5.8), the tour time picker, the sample photo pickers, and the Connect scorecard tables (captions, suppressed cells read as words, not blanks). Each app's accent colour is contrast-tested in `contrast.test.ts`.

## Tool drawer, to include in the manual pass (added 2026-12-07)

Checked in the code only: the drawer reuses `DockPanel` or `Dialog`; focus follows a tool opening and returns to its button; the pin and group buttons keep one name and report pressed or expanded; copy, save and update results are announced.

By hand: Alt+T and Escape; focus return when opened from the edge tab (it is hidden while the drawer is docked); switching to Winston from **Ask Winston** (focus should land in Winston); **Create an action** while already on Work; the range sliders' announced values; 200% zoom and 320 px width with a result open; the pin's pressed state in all three themes.

## Campus Living (added 2026-12-21, CL13)

Covered by the same automated checks (lint, contrast in light and dark for Living's colours, `accessibility.test.ts`, the shared dialog). Not tried in a browser or with a screen reader. For the manual pass:

- Keyboard only: the launcher, the sign-in, then each of the six demonstration residents' tabs; the bottom bar and the left rail.
- Search (button and Ctrl+K): focus moves into the dialog, results are announced, Escape returns focus.
- Arrange Home: each Up, Down, Show, Hide, Pin and Unpin button says which block or page it acts on; check focus after a block moves or a button becomes disabled.
- Acknowledging: the unticked box, the disabled Confirm, the dispute reason and its error.
- Move-in inspection, move-out booking times, amenity slots: target size on a phone (2.5.8).
- My records printed, and at 200% and 400% zoom.
- Privacy and my data: the download's progress and result are announced.
