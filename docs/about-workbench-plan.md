# About pages: Workbench

| Phase | Scope | Status |
|---|---|---|
| W1 | Campus One and Campus Insights: Workbench page, Tools moved under it | built, not yet checked in a browser |
| W2 | The other ten apps | built, not yet checked in a browser |

## Summary

The About menu's **Tools** entry becomes **Workbench**. Its page opens on an overview, with a row of buttons for the drawers. **Tools** is one of them and holds today's Tools content unchanged. Each other drawer gets a short explanation: its question, what it shows, who it helps and its build label.

## Today

- Menu entry: `features/about/suite/domain/content.ts:34` (Campus One), `features/about/domain/tools/index.ts:22` (`toolsAppPage`, every app).
- Page: `features/about/suite/ui/SuiteTools.tsx:53`, `features/about/ui/ToolViews.tsx:88` (`AppToolsPage`), each with seven tabs kept in the address as `?view=` (`ui/Tabs.tsx`).
- `gates/aboutTools.test.ts` requires the `tools` page right after Collaboration in every menu.
- Only Campus Insights has a Workbench, and its drawers other than Tools and Winston are static mocks on sample data.
- The Tools wording says the tab on the right edge opens Tools. In Campus Insights that tab now opens Workbench.

## Proposals

- Address `/…/workbench`; `/…/tools` redirects to it, keeping the query.
- Sections: Overview, Tools, then the drawers grouped My Work, Understand, Share, as in the app. Winston is named in the overview and linked to its own page.
- Overview: what the Workbench is, the three groups, and a card for each drawer that opens its section.
- Tools keeps its own seven tabs inside its section (`Tabs` gains a second address parameter so both can be linked).
- Drawer text is data in one module, `domain/workbench.ts`, shared by all apps, with a gate that keeps its list in step with `features/workbench/domain/sample.ts`.
- Build labels: in Campus Insights, **Partly built** ("you can open the drawer; it shows sample content and saves nothing"). Elsewhere, **Proposed**.
- Fix the right-edge tab wording where it is now wrong.

## Phases

- **W1:** `domain/workbench.ts`, the page for Campus One and Campus Insights, redirect, gates.
- **W2:** the other ten apps.

Do drawer phase D5 (Compare, Trust) first, so all ten drawers exist when they are described.

## Shipped in W1

As planned: `domain/workbench.ts`, `ui/WorkbenchViews.tsx`, `/about/workbench` and `/one/workbench`, old `tools` addresses redirecting with their tab. Compare and Trust are not built yet (D5), so both are **Proposed**; the gate requires D5 to change their labels when it adds them. Winston is linked from the overview rather than having a section.

## Shipped in W2

Decision 1 taken as recommended, and decision 2 (the address is `workbench`). All ten apps have the Workbench page: Tools as built, every drawer **Proposed** with its own note, no Winston button on the overview, and `/…/about/tools` redirects. The drawer words are the shared ones, so a few read as property work in apps where that fits less well (Context, "The property behind the page"). The separate per-app Tools page was removed.

Drawer phase D5 has since added Compare and Trust, so both are now **Partly built** in Campus Insights and stay Proposed elsewhere. Nothing is left to resume.

## Risks

- A described drawer reads as working. The label and one plain sentence on each section say it shows sample content.
- Two rows of buttons (drawers, then Tools' tabs) on a phone. Both scroll sideways.
- Old links to `/…/tools?view=…` must still land on the same tab.

## Open decisions

1. **Decided (W2): yes.** The other ten apps have no Workbench. **Recommended:** give them the page, with Tools as built and the drawers labelled Proposed. Alternative: leave their Tools pages as they are.
2. **Decided: renamed.** Rename the address to `workbench` (recommended), or keep `tools` and change only the words.
