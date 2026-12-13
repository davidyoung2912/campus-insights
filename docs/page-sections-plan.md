# Page sections plan

| Phase | Scope | Status |
|---|---|---|
| S1 | Section framework (`src/shared/sections/`), saved choices, grouping of the eight long dashboard pages | Built (front end only; `npm run test`, `tsc`, lint and build pass; not checked in a browser) |
| S2 | The same headed sections on the hand-built long pages (table below), and Reset page sections in Settings | Built (same checks; not checked in a browser) |
| S3 | Jump bar that stays under the top bar, a count on jump buttons, links to a section, click-the-title to collapse, per-property memory, Reset this page, Home in sections | Built (same checks; not checked in a browser) |

## Summary

Long pages ran their charts, tables and cards together with no breaks. Every long dashboard page now opens with a row of buttons that jump to each section, then shows each section under its own heading with a collapse button at the far right of the heading line. **Sort sections** reveals Move earlier and Move later on each heading, and **Reset order** returns to the default. **Collapse all** and **Expand all** are in the same bar. Order and collapsed sections are saved per person in `/me/preferences` under `ui.sections` (`{ page: { order, collapsed } }`, section ids only), so they follow the person across devices.

## What the code does

- `shared/sections/sectionModel.ts` (pure): grouping widgets into a plan, ordering, moving, collapsing, and reading and writing the preference defensively. A page with fewer than `MIN_BLOCKS` blocks (5, untuned) or fewer than two sections stays flat. A widget the plan does not name goes to a closing **More** section, so a new server widget is never lost. Headline strips, briefings and basis lines (`*-kpis`, `*-basis`, `*-briefing`) join **Summary**.
- `shared/sections/sectionPlans.ts`: the grouping per dashboard code. `src/gates/sections.test.ts` checks every key against the server's builders.
- `shared/sections/useSectionPrefs.ts`: reads the preferences afresh before each save and replaces only this page's entry (the same rule as pinned tools); saves run one at a time; the screen reacts at once and reverts if the save fails.
- `shared/sections/SectionedPage.tsx`: the nav, the tools, the headings (focusable, so a jump moves focus), the collapse button (`aria-expanded`, `aria-controls`) and the body. Collapsed content stays in the document (`hidden`), so widget state is kept, and printing shows everything. Jumping to a collapsed section expands it first. Smooth scrolling is skipped under reduced motion.
- `WidgetRenderer`, `WidgetBoard` and `DashboardBody` take the plan (by `dashboardCode`) and an `extras` map: blocks a screen adds under a section's id. Present this page walks every tile in the order shown.

## Grouping of the dashboard pages (built)

| Page | Sections, in default order |
|---|---|
| Leasing | Summary; Leasing pace; Funnel and applications; Occupancy; Renewals and rent; Scenarios to try |
| Regional briefing | Summary; Property comparison; Occupancy; Renewals and rent; Scenarios to try |
| One property | Summary; Leasing pace and funnel; Occupancy and beds (with the inventory mix) |
| Finance | Summary; Variance and profit and loss; Properties and accounts; Receivables and cash (with the cash forecast); Forecast quality; Scenarios to try |
| Assets | Summary; Watchlist; Investment and returns; Scenarios to try |
| Facilities | Summary; Work-order backlog; By property; Scenarios to try |
| Marketing | Summary; Channels; Scenarios to try |
| Procurement | Summary; Vendors; Property expenses; Scenarios to try |

The order is the order a reader asks questions in: where do we stand, then the main subject, then the detail, then what-ifs. Home keeps its own Arrange panel. The short dashboards (development, partnerships, ownership, legal, platform) have four or fewer blocks and stay flat.

## Built in S2 (the pages that already had headings)

These screens pass an item per section to `SectionedPage` (`page` keys: `data-health`, `governance`, `access`, `reports`, `structure`, `pricing`, `collections`, `maintenance`, `analysis`, `kpi`). A block that already opened with its own heading sits in a section marked `bare`, which hides that first heading so the title is not said twice; every other old page heading is now an h3 under the section's h2 (and charts there use heading level 3). Settings has a **Reset page sections** button that clears every saved choice. What changed from the proposal: Data health, Governance and Access were regrouped by task (see below), Property structure gained a Notes section, and Pricing, Collections and Maintenance group their blocks inside the one-property sheet, so the property picker stays above the sections.

## Grouping proposed for S2

| Page | Proposed sections |
|---|---|
| Data health | Datasets and refreshes; Data quality and certification; Exception rules; Demonstration controls (demo date, Winston use) |
| Governance | Notices and freshness; Definitions and lineage; Integrations and mappings; Scorecard |
| Access | Requests and delegations; Access review; Domains; Report recipients |
| Reports | Saved views; My reports; Exports; Approvals |
| Property structure | Overview; People and parties; Sites and records; Targets; Notes |
| Pricing, Collections, Maintenance | Summary; Queue (changes, accounts, triage); Detail (concessions, movement, equipment) |
| Analysis | Baseline; Versions; Accuracy; Scenarios |
| KPI | What it means; By property; Exceptions and actions |

Built as: Data health (Datasets and refreshes; Quality and certification; Exception rules; Demonstration and usage), Governance (Service notices; Ownership, freshness and review; Assumptions and lineage; Integrations and mappings; Quality scorecard), Access (Requests and delegations; Access review and approvals; Access domains), Reports (Saved views; My reports and exports; Waiting for your approval), Property structure (Overview and lifecycle; Parties and sites; Annual targets; Contacts and document records; Notes), Pricing (Rates and market position; Rate changes; Concessions), Collections (Balances; Write-offs waiting; Accounts to chase; Balance movement), Maintenance (Summary; Triage queue; Preventive visits due; Equipment and repairs), Analysis (Baseline forecast; Forecast versions; Accuracy; Scenarios), KPI (Where it stands; By property; What it means; Exceptions and actions). Turn board, Work, Approvals and the review pages are short or already one list, and stay as they are.

## Built in S3

- **Sticky jump bar.** `SectionedPage` measures the app's `.shell__top` (top bar and context bar) with a `ResizeObserver` and sticks the bar just below it; the same measurement sets `--sticky-top` while the page is open, so jumps and links land clear of both. The bar is one scrolling line on a phone. Tools (Collapse all, Sort sections, Reset this page) sit in a row above it and do not stick.
- **Counts.** A section can carry a figure beside its name, in the jump bar and the heading (`SectionBadge`: a number, the word it counts, and whether it needs a look, drawn in the danger colour). Used for the asset watchlist (flagged), Collections (accounts behind, write-offs waiting), Maintenance (open work orders, overdue visits), Data health (failing rules) and the KPI property list.
- **Links.** Every section has an id (`#sect-<page>-<id>`) and a Copy link button. Opening such a link, or changing the fragment, expands that section and scrolls to it. `sectionAnchor` and `sectionFromHash` in `sectionModel.ts` are the only place the form is written, for Winston and notifications to use later.
- **Title toggles.** The heading text is a button (`aria-expanded`, `aria-controls`) as well as the chevron at the far right; the chevron is the pointer's duplicate and is hidden from assistive technology so there is one control to tab to.
- **Per-scope memory.** `scope` keys a page's choices to one property (the property detail page and the structure page) or one cockpit (Home), through `pageKey`: `property@<public id>`. The oldest keys drop first past 40.
- **Reset this page** appears once anything differs from the default and puts that page (or that scope) back; Settings still resets everything.
- **Home** now has three sections: Needs you today (briefing and quick tasks), My widgets (the arrange tools, the property picker and the board) and Scenarios to try. The widget arrangement itself (order, hidden, added, half width) still saves through the Home layout endpoint, since it is a choice about widgets rather than sections.

## Risks

- A cached preference for a section id that later disappears is ignored; a new section follows the saved ones in default order.
- Extras (the cash forecast, forecast quality, scenarios, renewals) now draw only after the dashboard itself has loaded, so they no longer appear under a failed dashboard.
- Preference size: one key, at most 40 pages and 12 sections each, well under the 16 KB limit.

## Open decisions

- Whether collapsed state should reset when the as-of date or the context bar's scope changes (today it does not; only a property detail or structure page remembers per property).
- Whether Home's widget arrangement should move under `ui.sections` too (today it stays in the Home layout).
- Counts on dashboard jump buttons are only on the asset watchlist; a count elsewhere needs a widget that holds only the things that need a look.
