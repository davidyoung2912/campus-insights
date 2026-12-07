# Ask Winston: drilling down from a graph

| Part | Scope | Status |
|---|---|---|
| W0 | Rename Assistant to Ask Winston; new page subtext | built (client text and server messages; the route stays `/me/assistant`) |
| W1 | Chart handoff: a graph opens Winston already asking, with the chart's context shown | built (front end; not checked in a browser) |
| W2 | Server: a chart context on `/ai/ask` that is validated, not free text | built, awaiting your `dotnet build` and `dotnet test` |
| W3 | More governed tools so Winston can read the metrics graphs actually show | parts 1 to 4 built (finance in `metric_lookup`; NOI bridge in `variance_contributors`; NOI against budget by property in `property_comparison`; the occupancy baseline forecast in `metric_lookup`), part 4 awaiting your `dotnet build` and `dotnet test`; the rest planned |
| W4 | Structured next steps from Winston, confirmed by the person | built (OPEN_VIEW, OPEN_EXCEPTION, CREATE_ACTION), awaiting your `dotnet` run |
| W5 | Follow-ups that keep the chart context; "Show on chart" back-link | built (front end) |
| W6 | Evaluation set, budgets, audit and accessibility for the handoff | built, awaiting your `dotnet` run |

Resume from this file. W1 is front end only; W2 to W6 touch the API, so each ends with a "run this" list (`dotnet build`, `dotnet test`, OpenAPI regeneration with `npm run api:gen`) and waits for the user. Nothing is committed until the user asks.

## Summary

A person looks at a graph, presses Show me, and gets observations, the points behind them and suggested next steps (`src/shared/widgets/logic/chartNextSteps.ts`). The step "Ask Winston" is a plain link to the Ask Winston page. That page opens empty: Winston does not know which chart, which period, which property or which observation the person was looking at, so the person has to start again. The goal is that pressing it starts a governed conversation about exactly what was on screen, ends in a next step the person can take in one confirmation, and never gives Winston a way to write, run a query or see more than the person can see.

What "drilling into Winston" should mean, in one line each:

1. **Explain**: why did this move (the ranked contributors, in words).
2. **Locate**: which properties, periods or accounts it comes from.
3. **Compare**: against target, last year, peers.
4. **Decide**: what to do about it, as a draft action the person confirms.
5. **Carry on**: ask a follow-up without losing the chart.

## What the code does today

- The link: `chartNextSteps.ts:14` (`ASSISTANT_ROUTE`) and `:83` (the Ask Winston step). It carries no context: no title, no labels, no scope, no question.
- The screen: `src/features/assistant/ui/AssistantScreen.tsx:30` (`submit`) sends the typed question plus the property or region picked in the context bar, nothing else. It reads no router state.
- The request: `server/CampusInsights.Api/Contracts/AiContracts.cs:6-8` (`AiAskContextRequest` holds only a property id and a region id).
- The tools: `Services/Ai/AiToolbox.cs:48` (four fixed tools: `metric_lookup`, `variance_contributors`, `property_comparison`, `exception_summary`), approved list `Domain/AiPolicy.cs:44`. They cover **occupancy and exceptions only**. Graphs on finance, leasing pace, renewals, facilities, marketing, development, forecasts and so on have no tool behind them.
- The offline mode: `Services/Ai/AiModels.cs:171` (`OfflineAiModel.Plan`) routes by keywords (why, compare, exception) to those tools. A question outside them gets the out-of-scope sentence.
- Follow-up suggestions: `AiOrchestrator.cs:88` (fixed text by tool used). Answers do not remember the conversation (a conversation id is echoed, nothing is stored).
- Chart data: `ChartWidget` in the OpenAPI schema (`src/shared/api/schema.d.ts:3844`) has a title and series but **no metric code** and no widget key, so the client cannot tell Winston which governed metric a graph shows without parsing titles.
- Taking an action today: `src/features/work/ui/NewActionDialog.tsx:25` can be pre-filled from an exception (`fromException`), not from a chart.

## Proposals

### W1. Chart handoff (front end, first)

- **Handoff object** (pure, `src/shared/widgets/logic/winstonHandoff.ts`): chart title, the chart's widget key, the observation text, the labels it marks, the visible period (first and last category label), the kind of observation, and a **question template** chosen by observation type. It contains no ids except the property and region public ids the context bar already uses.
- **Question templates** are fixed text filled with the chart's own words, never model-written: Explain ("Why did {series} change between {from} and {to}?"), Locate ("Which properties drove the change in {series}?"), Compare ("How does {label} compare with other properties?"), Gap ("What is behind the shortfall against target at {label}?"), Check ("Is {label} a one-off or part of a trend?").
- **Transport**: React Router `state` on the link (`navigate('/me/assistant', { state: { handoff } })`), validated on arrival with Zod and dropped on reload. No query string, no storage, so nothing about the chart persists.
- **On the page**: a "Asked from: {chart title}" chip with the period and scope, the templated question pre-filled and sent once (the person can edit first: see open decisions), the other templates as one-tap chips. If Winston has no tool for that chart's metric (W3), the page says so in Winston's voice and offers the dashboard link, rather than guessing.
- **Inline option** (see open decisions): the same ask in a dialog on the chart, so the person stays on the graph.

### W2. A validated chart context on the API

- Extend `AiAskContextRequest` with an optional `chart`: `{ widgetKey, metricCode, periodFrom, periodTo, labels[] }`.
- Validation is an allow-list: `metricCode` must be in `MetricRegistry`, `widgetKey` must be in the dashboard catalogue, dates must parse and be within the data window, labels are capped in number and length and are used only as display text in the prompt, never as a query. Anything else is a 422 with a plain message.
- `ChartWidget` gains `metricCode` and `subject` (server-set by the dashboard builders), so the client sends what the server told it. OpenAPI, API reference and `npm run api:gen` change together.
- The orchestrator puts the chart context in the user turn (not the cached system text) and adds it to the audit event (`AI_QUESTION_ASKED` gets `widgetKey` and `metricCode`, counts only).

### W3. Tools for the metrics graphs show

Every new tool follows the existing rule (`AiTests.cs` fails a tool that takes free text, a query or a write path): fixed argument names, enumerated values, a thin call to an existing scoped service as the signed-in user, `Facts` for the offline mode, an `AiSource` link back to the view.

- `metric_lookup` widened from six occupancy names to any `MetricRegistry` code the user may read (permission checked per metric group), returning value, numerator and denominator, target, prior, status and as-of.
- `variance_contributors` generalised: occupancy today; add the NOI bridge categories, revenue by property, delinquency by property, lead-to-lease conversion by channel (each already ranked by the existing services).
- `trend_summary` (new): the series a graph shows for one metric and period, from the same service as the dashboard, with the existing insight rules applied server-side (peak, low, run, biggest move) so Winston reads the same observations the chart panel does.
- `target_gap` (new): for a metric with a target, the gap by property, ranked.
- `forecast_baseline` (new, read only): the baseline and range for the leasing pace and occupancy forecasts, with the backtest error, so "Winston, how sure is this forecast?" has a governed answer.
- Offline mode: `OfflineAiModel.Plan` gains routes for the new tools and for a handoff question template (a template maps straight to a tool, so the offline mode answers handoffs deterministically).

### W4. Next steps Winston can hand back

Winston never writes. A next step is a **typed suggestion the client renders as a button that opens the person's own confirmation**:

| Step kind | What the button does |
|---|---|
| `OPEN_VIEW` | opens a dashboard or property page (allow-listed route) |
| `CREATE_ACTION` | opens `NewActionDialog` pre-filled (title, property, due-date suggestion, linked chart) for the person to review and save |
| `OPEN_EXCEPTION` | opens an existing exception |
| `ADD_NOTE` | opens the chart annotation box (ENT-008) with a draft |
| `ADD_TO_MEETING` | adds the chart view to a meeting pack agenda (REP-007) |
| `RUN_SCENARIO` | opens the scenario section pre-set (Phase 13b) |

The model fills the title and reason as text; the kind comes from a fixed list; the route and ids come from the server (public ids), never from the model. A suggestion that names a kind outside the list is dropped. Every answer that contains a `SUGGESTED_ACTION` segment keeps its existing "draft for your review" label.

### W5. Follow-ups and the way back

- The client resends the chart context with each follow-up (the server stays stateless, so nothing about the conversation is stored). Suggested follow-ups come from the tool used and the observation type, still fixed text.
- **Show on chart**: an answer that names categories returns their labels; "Show on chart" returns to the originating page with those labels marked through the linked-highlight layer (`chartLink.ts`), so Winston's words and the picture point at the same thing.

### W6. Evaluation and governance

- Extend `AiEvaluationTests.cs` and `docs/ai-evaluation.md`: one case per question template per metric group (right tool, no tool for refused words), handoff with a bad metric code (refused), labels with injection text (treated as text, no tool change), a context from a chart outside the person's scope (not found, same as today's property check).
- Budgets are unchanged (`AiLimits`); a handoff question counts as one question. The inline option must not double-send on a re-render.
- Accessibility: the handoff chip and the pre-filled question are announced; focus moves to the answer; the inline dialog uses `useDialog`.
- Privacy: no internal key in the handoff, the context, the prompt, the audit event or the answer (`IdentifierExposureTests.cs` and `src/gates/identifiers.test.ts` extended).

## Phases

1. **W0** (done): rename and subtext.
2. **W1**: handoff object, templates, arrival validation, the chip, pre-filled question, honest "no tool for this yet" state. Works today for occupancy and exception graphs. Tests: template choice, Zod validation, nothing persisted.
3. **W2**: contract, validation, orchestrator prompt and audit, OpenAPI and `api:gen`, `ChartWidget.metricCode`. Run list for the user.
4. **W3**: tools in this order by value: widened `metric_lookup`, generalised `variance_contributors` (finance first), `target_gap`, `trend_summary`, `forecast_baseline`. One run list per pair.
5. **W4**: typed next steps and their buttons, starting with `OPEN_VIEW` and `CREATE_ACTION`.
6. **W5**: follow-ups with context, Show on chart.
7. **W6**: evaluation, accessibility and privacy gates, `docs/ai-evaluation.md`, `CLAUDE.md` line.

## Risks

- **Overclaiming**: a templated question over a chart Winston cannot read would invite a guess. Mitigation: W1 shows the honest "not yet" state; W3 widens coverage before the handoff is offered on those charts (a chart kind advertises the handoff only when its metric has a tool).
- **Prompt injection through labels**: a property or series name could carry instructions. Labels go in the user turn as quoted data, are length-capped, and the tool list is fixed whatever they say.
- **Cost**: richer context means more input tokens. Keep context to labels and a period; the budget and the offline fallback (AI-010) still apply.
- **Suggested actions read as findings**: keep the INTERPRETATION and SUGGESTED_ACTION labels and the "draft for your review" line; a suggested action is never auto-created.
- **Two sets of next steps** (the client rules in `chartNextSteps.ts` and Winston's): the client rules stay as the instant, offline, no-cost layer; Winston's are the deeper layer. The panel shows the client steps first and "Ask Winston" last, as today.
- Untested in a browser, as with all front-end work in this project.

## Open decisions

1. **Where do answers appear**: a dialog on the chart (stay in context; recommended for the first answer) with a "Continue on the Ask Winston page" link for follow-ups and history, or always navigate to the page?
2. **Auto-send or confirm**: send the templated question on arrival (fastest; recommended, since it is a fixed template and costs one question), or pre-fill and wait for the person to press Ask?
3. **Route name**: keep `/me/assistant` (no broken links) or move to `/me/winston` with a redirect. Recommended: keep until W6, then move with a redirect.
4. **First metric groups for W3**: finance (NOI bridge, delinquency) and leasing pace are the likeliest next questions after occupancy; confirm the order.
5. **Server wording**: the over-budget and declined messages and the system prompt now say Winston (W0); the About site's marketing pages still describe "the governed assistant" in several places. Rename them all, or only the page title and navigation?

## Shipped so far (W4 to W6)

- **W4**: `AiNextSteps.Build` (`Metrics/AiEvidence.cs`, pure) turns what the tools returned into at most three steps: `OPEN_VIEW` (a source's in-app route), `OPEN_EXCEPTION` (the top exception's public id) and one `CREATE_ACTION` drafted from the answer's first labelled suggestion. The model supplies no kind and no route, so a kind outside the list cannot exist; a route that is not a plain in-app path is dropped. `AiAnswer.nextSteps` is in the OpenAPI file and the client. Draft an action navigates to Work with the title in router state and opens the New action dialog, which the person reviews and saves (features may not import each other, so the dialog stays in `features/work`).
- Not built from the W4 table: `ADD_NOTE`, `ADD_TO_MEETING`, `RUN_SCENARIO`. Each needs its own prefilled dialog in another feature; add them one at a time through the same router-state pattern.
- **W5**: follow-up and suggested questions resend the chart context while the page was opened from a chart. The handoff carries `returnTo` (a path only); "Show {point} on the chart" navigates back and `ChartLinkProvider` pins the point once through the linked-highlight layer. Changed from the plan: the server does not return answer labels, so the link uses the point the person asked about, not categories named in the answer.
- **W6**: tests in `AiTests.cs` (`AiNextStepsTests`), `AiEvaluationTests.cs` (templates, no-tool templates, hostile labels) and `winstonHandoff.test.ts`; `docs/ai-evaluation.md` updated with a by-hand handoff checklist. Focus moves to the Answers heading when the first chart answer arrives; the "Asked from" card is in the live region. Budgets are unchanged: a handoff question is one question. Not changed: the inline dialog option (decision 1) and the route move (decision 3) stay as recorded.

## Shipped so far (W3, part 1)

- `metric_lookup` now also reads `operating_revenue`, `operating_expenses`, `noi` and `noi_margin` (FIN-001..004) for the year to date of the last complete month, through `IFinanceService`, the same service as the finance dashboard. The toolbox checks `FINANCE.READ` itself through `IAccessService` and answers "Your role does not include finance figures." otherwise. The result keeps its currency, period and status; a missing value is "not zero".
- Offline mode routes finance words to the new values. A why or which-property question about finance gets the out-of-scope text for now, never an occupancy answer (no finance tool ranks contributors yet).
- Tests: four ordinary cases and two refusal cases in `AiEvaluationTests.cs`; the toolbox constructor allow-list in `AiTests.cs` gains `IFinanceService` and `IAccessService`.
- Part 2: `variance_contributors` takes `measure` (`leased_occupancy` default, or `noi_vs_budget`). The NOI case returns the finance service's own bridge (year to date, actual against budget), categories ranked by size of effect, with the reconcile check and currency; no budget gives "cannot be compared", never zero. Needs `FINANCE.READ`. Offline: "why" about NOI (not revenue, expenses or margin) routes there; property-level NOI questions stay out of scope.
- Part 3: instead of a fifth tool (the product says "four fixed tools" in many places), `property_comparison` takes `measure` (`leased_occupancy` default, or `noi_vs_budget`): properties by actual NOI minus budget NOI, year to date, a property without a budget left out (never zero), `FINANCE.READ` needed. Changed from the plan: `target_gap` is this measure, because budget is the only target the services expose per property; leasing pace targets stay on the chart only.
- Part 4: `forecast_baseline` is the metric `leased_occupancy_forecast` in `metric_lookup` (again no fifth tool): next months' value and range from `IForecastService`, the backtest error (WAPE) and months scored, with the line "a baseline from past patterns, not a published forecast". Offline: forecast, predict, outlook and projection words route to it unless the question is about finance, cash, rent, leads or pace, which get the out-of-scope text.
- Not built: `trend_summary`. The chart panel already states the same observations from the drawn numbers, and a tool that restated them server-side would add a second copy of the rules. Revisit in W5 if Winston needs to quote the chart's own observations.
- W3 is otherwise complete for finance and the occupancy forecast. Leasing pace, renewals, facilities and marketing metrics still have no tool.

## Shipped so far (W2)

- `Domain/AiPolicy.cs`: `AiChartContext` and `AiChartRules.Check` (metric code must be in `MetricRegistry`, widget key pattern and length, period and labels length-capped, control characters removed; at most 5 labels). `AiEndpoints` returns 422 on a problem. `AiContracts.cs`: `AiChartContextRequest` under `context.chart`.
- `AiModels.UserTurn` quotes the chart as data after the scope line; `AiOrchestrator` audits `widgetKey` and `metricCode` (no labels). The offline model ignores the chart for now (W3).
- `ChartWidget.MetricCode` (optional), set on the NOI trend (FIN-003) and the occupancy trend (OCC-004, the primary of its two series). Other charts stay unset until their tools exist (W3).
- Changed from the plan: the period is display text (the client has labels, not dates), and the widget key is pattern-checked, not looked up in the catalogue; the client does not send it yet because `ChartWidget` carries no key.
- OpenAPI, `schema.d.ts`, `identifiers.test.ts` (`widgetKey` is a business key) and the client (`chartContext`, sent with handoff questions only) updated. Tests: `AiChartRulesTests` in `AiTests.cs`.

## Shipped so far (W1)

- `shared/widgets/logic/winstonHandoff.ts` (pure, tested): `buildHandoff`, `chooseTemplate`, `questionFor`, `alternatives`, and a Zod-validated `readHandoff`. The step "Ask Winston" in `InsightDetail.tsx` now links with the handoff in router state (no query string, no storage).
- `AssistantScreen.tsx` reads it once, clears the state (a reload starts empty), sends the templated question once (open decision 2: auto-send taken) and shows an "Asked from" card with the other templates as one-tap questions. Navigates to the page (decision 1: the dialog option is not built).
- Changed from the plan: the "no tool for this chart yet" state is a sentence on the card, not a per-chart check, because `ChartWidget` has no metric code until W2. The widget key is not sent for the same reason. The route stays `/me/assistant`.
- Checks: `tsc -b`, lint, vitest and build pass.

## Shipped so far (W0)

- Page title "Ask Winston" with the subtext "Winston can read the certified numbers, show his workings, and point you to what to do next." (the no-access state has its own line).
- Buttons on Me, Analysis and the chart panel now read "Ask Winston"; tips, persona introductions and the About navigation label use the new name.
- Server: over-budget messages and the model's system prompt name Winston. Needs a `dotnet build` and `dotnet test` from the user (no string in the tests depends on the old wording).
