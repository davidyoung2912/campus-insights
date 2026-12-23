# Bundle size: get back inside the budget

## Status

| Phase | Scope | Server work | Status |
| --- | --- | --- | --- |
| BS1 | First load under 250 kB | None | Built (not yet looked at) |
| BS2 | Constituent apps chunk under 60 kB | None | Built (not yet looked at) |
| BS3 | About site chunks under 60 kB, a fuller budget report, close-out | None | Built (not yet looked at); `bundle:check` passes |

## 1. Summary

`npm run bundle:check` fails, and CI runs it (`.github/workflows/ci.yml:26`). The budgets stay as they are (`scripts/check-bundle.mjs`: 250 kB first load, 60 kB per screen chunk, gzip). The fix is to load words and pages when they are needed. Nothing a person can see or do changes, apart from a brief loading card the first time some pages open.

## 2. What the code does today

Measured on the build of 23 December 2026, from its source maps. Part sizes are each part's minified code compressed on its own, so savings are approximate.

First load: **306 kB of 250**.

| In the first load | kB | Pulled in by |
| --- | --- | --- |
| About site words | 53 | `app/SignedOutPage.tsx:3` imports `SuiteHeader`, whose `suite/domain/content.ts` imports the site's page words, architecture and vision |
| Persona introductions | 30 | `app/IntroGate.tsx:3` imports all of them to ask whether a persona has one |
| Page tips (Insights and Living) | 23 | `shared/ui/TipCard.tsx:3-4`, and `shared/tips/tips.ts:2` for a count |
| Zod and React Hook Form | 37 | the sign-in form, which needs them |

Screen chunks over 60 kB. The check prints only the largest, so the second and third have been hidden:

| Chunk | kB | What is in it |
| --- | --- | --- |
| Constituent apps (named `TeamCoordination`) | 166 | Every Family, Crew, Leasing, Connect and Living staff page, imported up front (`ui/ConstituentTabPage.tsx:16-135`). Leasing about 56, preview page text 29, Living 20, Family 19, Crew 11 |
| About pages (`Pages`) | 114 | `about/domain/` words: engines, Entrata, expansion, sections, intelligence, latest |
| Vision pages (`VisionPages`) | 73 | `about/domain/next.ts` and the agents and collaboration words |

The constituent tips chunk (`apps`, 52 kB) is inside the budget but close to it.

## 3. Proposals

### BS1 First load

| Change | Saves about |
| --- | --- |
| Load `SuiteHeader` lazily, holding its height so the launcher does not jump | 53 kB |
| A small list of persona codes that have an introduction, for `IntroGate`; a test keeps it in step with the introductions | 30 kB |
| `TipCard` loads the Insights and Living catalogues the way it already loads the constituent tips; `dismissTip` is given the count by its caller | 23 kB |

Expected first load: about 200 kB. A check of the import graph with these links cut confirms that the introductions and the About words are then no longer reached from the entry, and the tips too once `tips.ts` stops importing the catalogue.

### BS2 Constituent apps

- Lazy-load pages by group, each created once at module level: Family, Crew, Connect, Living roommate and staff, team pages, and Leasing by persona (browse and tour, applicant and co-applicant, desk, manager, marketing, tour day, supporter).
- Not with `screen()` as it stands: it holds the loading card for at least 250 ms (`MIN_PAGE_LOADING_MS`), which suits a screen, not a tab page. Add a variant with no minimum.
- `ConstituentHome` imports Leasing browse and compare (`:12-13`) and `HomePictures` (`:18`). Load the Leasing pages lazily, and check that the Home pictures bring mappings only, not page components.
- Give the preview page text (`domain/constituentApps/preview/features.ts`) a chunk of its own in `vite.config.ts`. This meets the per-chunk budget; it does not reduce what a visit downloads, because the app definitions read it at start.

### BS3 About site and the check

- Split the About words by page group, so each route loads its own. The gates that import these modules keep working, since the modules stay; only who imports them changes.
- Check the chunks again after BS1: words leaving the first load must not land in one of these.
- `check-bundle.mjs` lists every chunk over budget, not only the largest.

## 4. Phases

One commit per phase. Each ends with `npm run test`, `lint`, `npx tsc -b`, `build`, `bundle:check` and `contrast`. BS1 alone does not turn CI green; all three are needed.

| Phase | Done when | Your check |
| --- | --- | --- |
| BS1 | First load under 250 kB | Signed-out launcher, first sign-in of a persona, a tip on an Insights and a Living page |
| BS2 | No constituent chunk over 60 kB | One page per persona group; tab changes feel no slower |
| BS3 | `bundle:check` passes | A few About and vision pages |

### BS1 as built

First load is 199 kB (was 306). Tests, lint, type check, build and contrast pass. `bundle:check` still fails on the screen chunks (BS2, BS3).

- `SuiteHeader` draws the name and lines from `suite/domain/brand.ts` at once; only the page links (`SuiteNavBar.tsx`) are lazy, with a held height, so less moves than if the whole header were lazy.
- `IntroGate` reads `shared/persona/introCodes.ts`, held to the introductions by `introCodes.test.ts`.
- Tips load by family through `shared/tips/tipSource.ts`; `dismissTip` now requires the count. A tip appears a moment after its page the first time.
- The About words that left the first load are in a `content` chunk of 56 kB, close to the 60 kB limit. `Pages` did not grow.

**Resume here (after BS1):** BS2 next (constituent apps chunk).

### BS2 as built

The shared constituent chunk is 31 kB (was 166), and the next largest, `familyPersonas`, is 30 kB. Tests, lint, type check, build and contrast pass. `bundle:check` still fails on `Pages` (114 kB) and `VisionPages` (74 kB).

- `features/constituent/ui/onDemand.tsx` (`pagesOf`) loads page modules with no minimum loading time. A tab page shows a loading card under its header; Home pictures and the Me cards show nothing while they load.
- Also lazy, beyond the proposal: the Me page's company, notification, verification, preference and group enquiry cards, which kept `LeasingProspect` in the shared chunk.
- `gates/constituentSplit.test.ts` fails on a static import of a page module from anywhere but another page module.
- Not needed: a chunk of its own for the preview page text (open decision 2).

**Resume here (after BS2):** BS3 next (About chunks and the check).

### BS3 as built

`bundle:check` passes: first load 200 kB of 250, largest screen chunk `apps` (constituent tips) 52 kB of 60. Tests, lint, type check, build and contrast pass.

- The four About sites (Insights, Campus One, Living, constituent) load each page module on demand through `about/ui/sitePagesOf.tsx`. That was enough: the word modules did not need splitting, and no chunk group was added to `vite.config.ts`.
- `pagesOf` moved to `shared/ui/onDemand.tsx`, since two features use it.
- `gates/aboutSplit.test.ts` fails on a static page import in a site file.
- `check-bundle.mjs` lists every chunk over budget.

Not checked: whether a link straight to a `#section` of an About page scrolls there on first load, now that the section arrives a moment later.

**Resume here (after BS3):** nothing left in this plan.

## 5. Risks

| Risk | Handling |
| --- | --- |
| A short loading card on the first visit to a page | No minimum hold; grouped by persona so it happens once |
| Offline use | The service worker precaches every built chunk, so splitting does not remove pages from offline use |
| The first-sign-in introduction is skipped or repeats | The code list is tested against the introductions |
| A split undone later by one static import | The check runs in CI; a gate can also assert that the constituent page modules are only imported lazily |
| Rolldown moves shared code into another large chunk | Measure after each step; name a chunk group only where needed |

## 6. Open decisions

| # | Question | Recommendation |
| --- | --- | --- |
| 1 | Keep the budgets, or raise them to fit the app as it is? | Keep them: the excess is mostly text a given person never reads |
| 2 | Is a chunk of its own enough for the preview page text, or should it load only on preview pages? | Own chunk now; loading on demand means reworking the app definitions |
