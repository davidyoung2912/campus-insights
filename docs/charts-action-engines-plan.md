# Charts as action engines (Phase 27)

Source: `docs/CampusInsights_Charts_as_Action_Engines_Mycroft_Winston_Design.md` (the design) and its Appendix B (my review notes). This plan turns it into parts. Resume from this file.

## Status

| Part | Scope | Status |
|---|---|---|
| C1 | Contextual observations: comparison basis in words (gap against a comparator, change since the previous checkpoint), never a bare "Change" | done (built, run and checked) |
| C2 | Chart context grows by the selection: selected point, comparison basis, series roles, term-relative alignment check | done (built, run and checked) |
| C3 | Guided investigation: contribution of a gap by property, then by funnel stage; evidence rows | done (built, run and checked) |
| C4 | Findings on charts: the pace gap monitor (LEAS-004, already built), finding and resolution marks, Follow this | done (built, run and checked) |
| C5 | Recommendations: playbooks as data, the recommendation contract, a drafted action carrying evidence and the KPI to re-measure | done (built, run and checked) |
| C6 | Outcome verification: baseline at action creation, observation window, verdict, feedback | done (built, run and checked) |
| C7 | Measuring the loop: counts and reason codes for the section 15 measures | done (built, run and checked) |
| C8a | Reuse, funnel: stage conversion by property, monitors LEAS-008 and LEAS-009, playbooks, recommendations | built, awaiting your database step and `dotnet build` and `dotnet test` |
| C8b | Reuse, turn-readiness heat map: late and at-risk turns by property and stage, monitor OPS-003, playbooks, recommendations | built, awaiting your database step and `dotnet build` and `dotnet test` |
| C8c | Reuse, maintenance age distribution: open work orders by age and property, monitor OPS-005, playbooks, recommendations | built, awaiting your database step and `dotnet build` and `dotnet test` |
| C8d | Reuse, NOI waterfall: the bridge by property and category, monitor FIN-003, playbooks, recommendations | done (built, run and checked) |
| C9 | The shared insight card: the same nine answers under every chart that offers next steps (design 2.2) | built, front end only; checked with test, lint, tsc and build |
| C8e | Reuse, marketing scatter: cost per lead against lead to lease by channel, recommendations; no monitor | built, awaiting your database step and `dotnet build` and `dotnet test` |
| C8f | Reuse, vendor scatter: cost per work order against on time by vendor, recommendations; no monitor | built, awaiting your database step and `dotnet build` and `dotnet test` |
| C8g | The peer-outlier monitor OCC-006 on `PeerCohort` (leased occupancy below similar properties) | built, awaiting your database step and `dotnet build` and `dotnet test` |
| C10 | Predictive and specialist agents (was C9) | deferred, not planned in detail |
| C11 | A visible mark on decision charts: an icon in the chart header with a three-line note (watched by Mycroft, next steps from playbooks, outcome check) | built, front end only; checked with test, lint, tsc and build |
| G | Gap review of the general recommendations against the code (section below) | written December 14, 2026; closes with the open gaps listed there |

Rules for every part: read-only first; no identifiers in client state (display text and a registry code only); scope comes from the signed-in user on the server; a suggestion is never a finding about cause; completion of an action never closes a finding. After a part that touches the API or database, finish with a run list and wait.

## Summary

The design wants each important chart to close a six-step loop: see, interpret, investigate, decide, act, verify. Much of the front half exists (Show me observations, the Winston handoff, governed tools, confirmed proposals, Mycroft findings, outcome amounts on actions). What does not exist is the **connection** between them: an observation cannot become a finding, a finding cannot be seen on its chart, an action does not know which chart or metric it should move, and nothing re-measures after it is done. The first release proves the loop on the leasing-pace chart and then reuses it.

## What the code does today

- Observations: `src/shared/widgets/logic/chartInsight.ts` (`timeInsights`; with two series it says which is highest and lowest, and gives no basis for a gap). Up to five per chart.
- Drill-down and steps: `chartNextSteps.ts:35` (`contributors`, labelled "Change" or "Share"), `:55` (`nextSteps`: open, log a follow-up, "start with the biggest mover", check a one-off, ask Winston) and `ui/InsightDetail.tsx`.
- Pinned comparison: `chartInteraction.readoutAt` (a delta against the pinned point).
- Handoff: `logic/winstonHandoff.ts` (fixed question templates, Zod-validated router state), server `Domain/AiPolicy.cs:113` (`AiChartRules.Check`, 422 on a bad value), `Contracts/AiContracts.cs:8` (`AiChartContextRequest`).
- Tools: nine fixed tools in `Services/Ai/AiToolbox.cs`; proposals in `Domain/WinstonProposals.cs`; typed next steps `AiNextSteps`.
- Findings: `Mycroft/Findings/`, `Mycroft/Rules/` (LEAS-001, OPS-001, LEAS-004 pace shortfall, FIN-001, DATA-001/003), audience, trust gate, `GET /mycroft/findings`, the `finding_lookup` tool.
- Actions: `Contracts/ActionContracts.cs:27-34` (exception, project, initiative, expected and actual outcome amount, report link). There is no chart, observation or finding reference on an action and no re-measurement.

## Proposals (what changes, in one line each)

1. **C1** A pure `chartBasis.ts` states, for two series on a time axis in the same unit, the gap at the latest point and each series' change since the previous point, in words that name the basis. It leads the observations and replaces the "highest and lowest" sentence for that case. A fact, with no judgement of good or bad.
2. **C2** `context.chart` gains `selectedLabel`, `comparison` (a fixed enum: PRIOR_TERM, PRIOR_YEAR, TARGET, PINNED_POINT, NONE) and `seriesRoles`; the server checks them like the rest. Decide whether the term-relative axis can be built from the seed's term calendar.
3. **C3** A `gap_contributors` read inside the existing `variance_contributors` tool: the portfolio gap against the comparator split by property, ranked by contribution, with each denominator and a "like for like" flag. Then a stage-conversion read for the highest contributors.
4. **C4** A `mycroft.MonitorRule` evaluator for pace gap against the comparator, with persistence and hysteresis in `*Parameters`. The chart shows the finding marker, any action marker and the resolution marker for findings the person may see. "Follow this" subscribes to an existing monitor only.
5. **C5** Playbooks are data (condition kind, owner role, step text, KPI to re-measure). Code selects them; Winston words and ranks. The recommendation record holds observation, significance, evidence references, hypotheses labelled Known, Indicated, Possible or Unknown, owner role, due date, KPI, and limitations. The expected outcome stays empty unless a supported rule supplies it.
6. **C6** An action created from a recommendation stores the metric code, the baseline value and date, and an observation window. Mycroft re-evaluates at the window's end and records RECOVERED, IMPROVING, NO_CHANGE or WORSE, separately from the action's own status.
7. **C7** Counts and reason codes only: engagement, accepted, edited, dismissed (with reason code), action conversion, time to acknowledge, time to recovery, recurrence, unsupported-cause rate from the evaluation set.
8. **C8** One chart at a time, in this order: funnel, turn-readiness heat map, maintenance age distribution, NOI waterfall. Each needs its observation basis, its contributor read, its monitor and its playbook; none ships without all four.

## Phases

### C1: contextual observations (front end)

- `src/shared/widgets/logic/chartBasis.ts` (pure) and tests: for exactly two live series on a time axis with one unit, the gap at the latest common point ("A is 1.0 points behind B at Dec 2026"), the change of each series since the previous common point ("A is up 1.0 points since Nov 2026; B is unchanged"), and the combined sentence. Percent uses points, other units use the value; the sign is in words.
- `chartInsight.timeInsights` puts that observation first when it applies and drops the highest and lowest sentence for the same case. Marks cover the latest and previous points of both series.
- `InsightDetail` table header "Change" becomes "Change since previous" on a time axis, so the basis is always written.
- Done when: tests, lint, tsc and build pass; the gate and chart gallery samples still pass.

### C2: chart context by selection (API)

Add the selection fields to `AiChartContextRequest` and `AiChartRules`; the client sends them from `buildHandoff`; the model note says which comparison was on screen. Update OpenAPI, `api:gen`, the evaluation set and `docs/ai-evaluation.md`. Check what the seed offers for a term-relative axis and record the answer here.

### C3: guided investigation (API + client)

`gap_contributors` and a stage read; evidence rows in the Winston sheet; "Compare with similar properties" using a cohort rule (same region and bed-count band) shown on the answer. Fixture in `docs/kpi-fixtures.md`.

### C4: findings on charts (database, API, client)

Evaluator, a link table `app.ChartFindingLink` (metric code and widget key to monitor code; no ids in client state), finding, action and resolution markers on `ChartWidget`, Follow this. Seed and simulator scenario for the demonstration.

### C5: recommendations (database, API, client)

`app.Playbook` (data), `Domain/Recommendations.cs` (pure selection and the four evidence labels), the contract, the Winston review step, and the action created from it. Offline mode produces the same recommendation as Claude.

### C6: outcome verification (database, API)

`app.ActionTarget` (metric, baseline, window), an evaluator step in the exception runner or Mycroft, a verdict stored apart from the action, and the user's "was this useful" reason code.

### C7: measuring the loop

`ops.ChartLoopCount` and a data administrator panel. Counts only.

### C8: reuse

One chart per sub-part, each with its fixture.

## Risks

- Synthetic data has no true cause, so "Indicated" cannot be validated against reality; the evaluation set is built from the seeded stories and must not be described as measured quality.
- A persistence rule on a seasonal measure fires every August unless it compares like with like.
- Markers on every chart multiply what a person sees; show only findings the person already hears, on the chart that metric belongs to.
- Playbook text is easy to make vague ("review the property"); a test rejects the phrases the design lists in 6.4.
- Every API or database part needs your run; do not stack more than two such parts before you have run them.

## Open decisions

Decided on December 14, 2026 (all my recommendations accepted):

1. The pace chart compares against the prior term where the data has it, else the same point last year, and the label says which.
2. Follow this is offered only to people who are already in an existing monitor's audience.
3. A playbook names a role only, never a default person.
4. No user-built monitors (see Appendix B.2 in the design).

## Shipped

**C1** (built): `src/shared/widgets/logic/chartBasis.ts` (pure `comparisonBasis`: for two series sharing a unit it states the gap at the latest common point and each series' change since the previous common point, plus whether the gap narrowed, widened or the order swapped; no judgement of good or bad). `chartInsight.timeInsights` leads with it for two non-stacked series and drops the "highest and lowest" sentence for that case. The drill-down column is now "Change since previous". Series order decides the subject (the first series is compared with the second); the pace chart's series order should be checked in the browser. Tests: `chartBasis.test.ts`. Checked with test, lint, tsc and build. Next: C2.

**C2** (built, awaiting your `dotnet build` and `dotnet test`): `context.chart` on `/ai/ask` gains `selected` (display label), `comparison` (fixed list PRIOR_TERM, PRIOR_YEAR, TARGET, PINNED_POINT, NONE; any other value is a 422), `subject` and `comparator` (display names, 60 characters, control characters removed). `AiChartRules.Check` validates them; `AiModels.ComparisonNote` tells the model which comparison was on screen and to keep a gap and a change since the previous point apart. Client: `winstonHandoff.comparisonOf` reads the basis from the drawn series, and only names PRIOR_TERM or PRIOR_YEAR when the comparator series' own name says so (otherwise it sends no comparison rather than guess); one series with a target is TARGET, one series without is NONE. No identifier travels. OpenAPI and `schema.d.ts` updated (`api:gen:check`, `api:check` pass). Tests: `AiChartRulesTests` (three new), `winstonHandoff.test.ts`.

**Term-relative alignment: answer.** `dw.FactLeasingPaceSnapshot` carries `DaysBeforeTermStart` and an `AcademicTermKey` per snapshot (`db/01-schema.sql:368`), so a "same number of days before term start" comparison is possible from the data with no schema change. What is not yet confirmed is that the seed holds a prior-term series at the same days-before points for every property; check this at the start of C3 before the contributor read relies on it.

Next: C3.

**C3** (built, awaiting your `dotnet build` and `dotnet test`; no database step): `Metrics/PaceGapContributors.cs` (pure `PaceGapCalculator`: the LEA-012 gap split by property over the cohort's total basis, exact, ranked toward the gap's direction, a changed target flagged not like for like, no matched day left out and listed). The `variance_contributors` tool takes a new enum value `leasing_pace_gap` (`LEASING.READ`; the funnel stage rates of the top three contributors, 90 days, matured cohorts only, beside the scope's own). `OfflineAiModel.PlanChart` picks it when a question about why, where or which is asked from a chart whose metric is LEA-010, 011 or 012 (and never for a table, a refused request or another chart). The pace-curve chart now carries `MetricCode` LEA-012 so the handoff reaches it. Fixture: `docs/kpi-fixtures.md` section 28b; evaluation: `docs/ai-evaluation.md`.

**Found on the way.** The pace curve is already on a term-relative axis (days before term start) with the prior year at the same milestones, and the seed holds weekly snapshots at identical milestones in every year from Fall 2023, so the term-alignment open question from C2 is answered: no gap in the data. The comparator series is named "Prior year", so the C2 client sends PRIOR_YEAR; the "prior term" wording in the plan's decisions applies where a term-type comparator exists.

**Not built (carried to later parts).** The "compare with similar properties" cohort rule (same region and bed-count band) and a table of evidence rows in the Winston sheet: the answer shows the tool's facts and source today. Both fit C5, where the recommendation record needs evidence rows anyway.

Next: C4.

**C4** (built, awaiting your database step and `dotnet build` and `dotnet test`; front end checked with test, lint, tsc, build, api and db checks): the plan asked for a new pace-gap monitor, but LEAS-004 already is one (gap in beds against last year's pace at the same days before term, severity bands, two clear readings to recover), so no evaluator was added. What is new: `mycroft.ChartFindingLink` (metric code to monitor rule; configuration, seeded in `seed/13-mycroft.sql` with LEA-012 to LEAS-004), `Mycroft/Findings/ChartMarkerRules.cs` (pure: OPENED and RECOVERED marks, oldest first, at most 30, a recovery date counts only on a closed finding), `IMycroftFindingReader.ChartMarkersAsync` (audience row and `app.fnAllowedProperty` joined in the query, baselined findings left out), `GET /mycroft/chart-markers?metricCode=&propertyId=` (`MYCROFT.READ`; the service also drops a finding whose evaluator permission the person lacks; code pattern checked, 422 otherwise). Client: `shared/widgets/logic/chartFindings.ts` (`FINDING_METRICS`, kept in step with the seed by a test), `ui/ChartFindings.tsx` under a chart whose `metricCode` is linked: findings opened and recovered, newest first, each opening `/findings/:id`, and Follow this (the existing MEASURE follow, offered only when every mark is one property, so only to people already in the audience). Tests: `MycroftChartMarkerTests.cs`, `chartFindings.test.ts`.

**Changed from the plan.** Marks are a list under the chart, not points on its axis: the pace curve's axis is days before term start and a finding has a calendar date, so a point would be placed wrongly. **Not built:** action marks (an action has no link to a finding or a chart yet; C6 adds the baseline and link), and a marker for the severity change. Fixture: the seed link row and a finding from the simulator's scenario 3 (slip pace) show the strip; the run list is in the reply.

Next: C5.

**C5** (built for the leasing pace gap, awaiting your database step and `dotnet build` and `dotnet test`; front end checked with test, lint, tsc, build, api and db checks): `app.Playbook` (data: condition kind, trigger, step text, owning role, measure to re-measure, review days; seed `db/seed/14-playbooks.sql`, four rows, in the manifest and run list), `Domain/Recommendations.cs` (pure: `EvidenceLabels` KNOWN, INDICATED, POSSIBLE, UNKNOWN set by code; `RecommendationRules.Select|Build|Problems|ActionDetails`; at most three steps; expected outcome always null), `Data/PlaybookStore.cs`, `Services/RecommendationService.cs` (evidence from `ILeasingService` and `PaceGapCalculator`, the same scoped reads as the Winston tool), `GET /recommendations?metricCode=&propertyId=&asOfDate=` (`LEASING.READ`; a measure with no playbook family is a 422; a property out of scope is a 404; nothing is stored). Client: `shared/widgets/logic/recommendation.ts`, `ui/ChartRecommendations.tsx` under the pace charts (Suggest next steps, on a click), and a step opens the New action dialog with the title, the evidence text and the due date filled in (`draftDetails`, `draftDue` in router state). Tests: `RecommendationRulesTests.cs`, `recommendation.test.ts`, `src/gates/playbooks.test.ts`. Fixture notes: `docs/kpi-fixtures.md` section 28c.

**Changed from the plan.** The recommendation is computed on request and not stored: it has no `recommendationId` yet, because feedback and history belong to C6 (the action's baseline and link) and C7 (counts). Only one condition kind (PACE_GAP) has an evidence builder, so only its playbooks are seeded; another condition kind is a builder plus rows. **Not built:** Winston wording and ranking of the steps (the offline text is the contract's text; a model may later reorder or reword but not add), the Winston sheet's evidence table and the cohort comparison, `suggestedOwner` (a playbook names a role only, decided in the open decisions), and the cause hypotheses beyond the playbook's own.

**C5b** (built, awaiting your `dotnet build` and `dotnet test`; no database step; front end checked with test, lint, tsc, build, api checks) closes the three items C5 left out:

1. **Winston's wording and ranking of steps.** `Domain/RecommendationWording.cs` (pure: `Problems`, `Apply`, `TryParse`, `Identity`), `Services/Ai/RecommendationWordingModel.cs` (`IRecommendationWording`; `ModelRecommendationWording` calls Claude with no tools and only the observation, the KNOWN and INDICATED lines and the steps; `OfflineRecommendationWording` returns the playbook order and words in the same shape). `RecommendationService` applies a proposal only if `Problems` is empty, so a step cannot be added, dropped or repeated, and a new cause phrase, promise, figure or idea refuses the whole proposal. The no-key, over-budget, Winston-off and model-error paths all show the playbook text. The contract gains `wording` (PLAYBOOK or MODEL) and a step's `playbookText`; the chart panel says who worded the steps and folds the playbook wording under a reworded one. Usage is counted under the Winston use case as ANSWERED or FALLBACK. Tests: `RecommendationWordingTests`.
2. **Evidence tables in the Winston sheet.** `AiAnswer.evidence` (`AiEvidenceTable`, `AiEvidenceRow`; OpenAPI, `AiAnswerData`, `TurnCard`, `features/assistant/ui/EvidenceTables.tsx`). Tools build the tables from the numbers they return (comparison, movement, pace gap with its stage rates, NOI bridge, NOI by property, similar properties); labels are KNOWN or INDICATED and set by code; the model never writes a row. Folded in the page sheet. The table is a hand-built tier 0 table in `src/gates/tables.test.ts`.
3. **Similar properties.** `Metrics/PeerCohort.cs` (same region and rentable-bed band, among what the person can see, at least two peers, ratio of sums), `property_comparison` with `cohort: similar` and the property from the page, `PropertyOccupancy` now carries the region, offline routing for similar, peer and comparable questions, and a property-page starter. Band edges and the minimum are untuned starting values. Fixture: `docs/kpi-fixtures.md` section 28d.

**Not built.** The cohort comparison is not on a chart handoff template (the question is asked from a property page or typed); stage-rate evidence is for the pace gap only; a recommendation is still computed on request and not stored.

Next: C6 (needs your run of C4, C5 and C5b first).

**C6** (built, awaiting your database step and `dotnet build` and `dotnet test`; front end checked with test, lint, tsc, build, api and db checks): `app.ActionTarget` (one row per watched action: measure code, playbook, baseline value and date, window, observation date, verdict, feedback reason code; a separate table, so the action's own status is untouched), `Domain/OutcomeRules.cs` (pure verdicts RECOVERED, IMPROVING, NO_CHANGE, WORSE, UNKNOWN; untuned `OutcomeParameters`), `Data/OutcomeStore.cs`, `Services/OutcomeService.cs`, `Endpoints/OutcomeEndpoints.cs` (`GET|POST /actions/{id}/outcome`, `POST /actions/{id}/outcome/feedback`; the baseline is read by the server and never sent; starting needs `ACTIONS.WRITE` and `LEASING.READ`; 404 outside scope). `ExceptionRuleRunner` calls `RunDueAsync` hourly. Client: a drafted step carries `draftMetric` and `draftPlaybook` in router state, the New action dialog offers a ticked "Re-measure" box and calls the watch after the action is saved, and `features/work/ui/ActionOutcomeCard.tsx` on the action page shows the baseline, the verdict and the six feedback buttons (`features/work/logic/outcome.ts`). Tests: `OutcomeRulesTests.cs`, `outcome.test.ts`. Fixture: `docs/kpi-fixtures.md` section 28e.

**Changed from the plan.** The check runs on the existing hourly runner, not as a Mycroft stage: Mycroft's stages are built around findings from captured change events, and a dated re-read of one measure needs none of that. It reads under the action creator's scope, as report jobs do, so a creator who has lost access gets UNKNOWN, not a guess. The watch is a second call after the action is saved (not in the same transaction), so a failed watch leaves a normal action whose page shows no outcome check. Only the leasing pace gap (LEA-010 to LEA-012) has a measure.

**Not built.** A notification when the verdict lands (the action page shows it), a finding-resolution link (an action's completion never closes a finding and a verdict does not either), watching other condition kinds, and the C7 counts (feedback reason codes are stored, nothing reads them yet).

Next: C7 (needs your run of C6 first).

**C7** (built, awaiting your database step and `dotnet build` and `dotnet test`; front end checked with test, lint, tsc, build, api and db checks): `ops.ChartLoopCount` (day, event, reason code, total; `ci_api` INSERT and UPDATE), `Domain/ChartLoopRules.cs` (pure report and the codes the counter accepts), `Data/ChartLoopStore.cs` (`IChartLoopStore`, and `IChartLoopCounter`, which logs and drops a failure so counting never breaks a request), `Endpoints/ChartLoopEndpoints.cs` (`GET /ops/chart-loop`, `ADMIN.DATA`), counting points in `OutcomeService` (watch, verdict, feedback) and `GET /recommendations` (shown). Client: `shared/winston/ChartLoopPanel.tsx` under Data health, Demonstration and usage. Fixture: `docs/kpi-fixtures.md` section 28f. Tests: `ChartLoopRulesTests`, `chartLoopFormat.test.ts`.

**Changed from the plan.** No separate data administrator page: the panel sits beside Winston use. Shown, watched, verdict and feedback are counted as they happen; days to recovery is read from `app.ActionTarget`.

**Not built.** Insight engagement, edited or dismissed steps (nothing is sent from the client), acknowledgement time, recurrence and false positives (an action has no finding link), live unsupported-cause rate and data trust incidents. The panel lists each with its reason so a blank is never read as zero.

### C8a: the funnel (built, awaiting your database step and `dotnet build` and `dotnet test`; front end checked with test, lint, tsc, db and api checks)

The four things the plan requires for a chart, for the leasing funnel:

1. **Observation basis.** The funnel's own observations already state each step's continuation (`chartInsight.funnelInsights`). The new charts compare properties with the scope's own rate: two bar charts on the leasing dashboard, "Lead to application by property" and "Application to lease by property" (`DashboardBuilder.ConversionByProperty`, widget keys `conversion-lead` and `conversion-lease`, in the Funnel section). Lowest first, the scope's rate as each bar's target line (labelled as the scope's rate, not an approved target), a property with fewer than 30 cases past the stage's window left out and said so. They carry LEA-004 and LEA-005.
2. **Contributor read.** `Metrics/StageConversionContributors.cs` (pure `StageConversionCalculator`): each property's shortfall in cases against the scope's ratio of sums (`eligible x scope rate - converted`), ranked, with the small samples listed as excluded. The shortfalls over all properties add to zero.
3. **Monitor.** LEAS-008 (lead to application) and LEAS-009 (application to lease): one evaluator `LEAS008_STAGE_CONVERSION` (`Mycroft/Rules/StageConversion.cs`, `StageConversionEvaluator`), the stage named in each rule's parameters; a property at least 10, 20 or 30 points below its scope's rate is MODERATE, HIGH or CRITICAL (untuned); a property with fewer than 30 cases, or the only property, is not read. It reads the dashboards' own `sem.fnLeasingFunnel` over the last 90 days (`StageFunnelAsync`), scans on a schedule, and its findings appear on the two charts through `mycroft.ChartFindingLink` (LEA-004 to LEAS-008, LEA-005 to LEAS-009). New metric `LEASING_STAGE_CONVERSION` on the `LEASING_FUNNEL` dataset, so the trust gate applies.
4. **Playbook.** Six rows in `db/seed/14-playbooks.sql` (follow-up, lead source and small sample for lead to application; where applications stop, stage waits and small sample for application to lease), one condition kind per stage (`STAGE_L2A`, `STAGE_A2L`). `RecommendationService.StageFactsAsync` builds the evidence (scope rate, the three furthest below it, the left-out count), all KNOWN: no stage-comparison line is INDICATED because no second measure is read.

**Changed from the plan.** The funnel on the dashboard is a table, not a chart, so the loop attaches to the new per-property bars rather than to a funnel drawing. A stage conversion has no outcome check yet: `ConditionKinds.CanWatch` is true only for the pace gap, the server refuses a watch for LEA-004 and LEA-005 and the New action dialog offers no Re-measure box (`hasOutcomeCheck`). No schema change (the playbook trigger check is unchanged, so the small-sample playbooks reuse HAS_EXCLUDED). **Not built:** a cohort by lead source, an outcome check for conversion, a simulator scenario for LEAS-008 and 009 (so no demonstration finding is raised on demand). Fixture: `docs/kpi-fixtures.md` section 28g. Tests: `StageConversionTests.cs`, `playbooks.test.ts`, `recommendation.test.ts`.

### C8b: the turn-readiness heat map (built, awaiting your database step and `dotnet build` and `dotnet test`; front end checked with test, lint, tsc, build, db and api checks)

The four things the plan requires for a chart, for turn readiness:

1. **Observation basis.** The Unit turns dashboard gets a heat map, "Late and at-risk turns by stage" (`WorklistDashboardBuilder.TurnHeat`, widget `turn-heat`): a row per property, worst first, a column per stage before ready, each cell the count of turns late or at risk in that stage. Counts only, no unit; a property with fewer than 10 turns is drawn but left out of the comparison, and the description says so. It carries OCC-010 so the measure page, Winston, findings and next steps attach to it; its basis line says the turn board is a separate record from that measure's own history.
2. **Contributor read.** `Metrics/TurnReadinessContributors.cs` (pure `TurnReadinessCalculator`): each property's late and at-risk turns against the scope's share (a ratio of sums), the excess in turns, the stage holding most of them, and how many have a failed inspection or no vendor. Excesses add to zero.
3. **Monitor.** OPS-003 (it was a planned monitor; now active): evaluator `OPS003_TURN_READINESS` (`Mycroft/Rules/TurnReadiness.cs`), 15/25/40 points above the scope's share (untuned), at least 10 turns, scans on a schedule, reads `app.TurnBoardItem` through `IRuleSourceReader.TurnBoardAsync`. New Mycroft metric `TURN_NOT_ON_TRACK_SHARE` with no dataset (the board is app data, so the trust gate has nothing to check, as with the DATA rules). Findings show on the heat map through `mycroft.ChartFindingLink` (OCC-010 to OPS-003).
4. **Playbook.** Three rows in `db/seed/14-playbooks.sql` (which stage the turns wait in, failed inspections and vendors, small sample), condition kind `TURN_READINESS`. `RecommendationService.TurnFactsAsync` builds the evidence from `ITurnStore.TurnCasesAsync` (scoped by `app.fnAllowedProperty`), all KNOWN.

**Changed from the plan.** `GET /recommendations` no longer requires LEASING.READ at the route: the service checks the permission of the measure's kind (`ConditionKinds.PermissionFor`: LEASING.READ, or OPERATIONS.READ for turn readiness). A turn-readiness action has no outcome check yet (`CanWatch`). **Not built:** a building or floor cut of the heat map (the dashboard reads boards by property), an outcome check, a simulator scenario for OPS-003. Fixture: `docs/kpi-fixtures.md` section 28h. Tests: `TurnReadinessTests.cs`, `playbooks.test.ts`, `recommendation.test.ts`, `chartFindings.test.ts`.

**C8c** (built, awaiting your database step and `dotnet build` and `dotnet test`; front end checked with test, lint, tsc, build, api and db checks): the heat map `backlog-age-heat` on Facilities (`FacilitiesDashboardBuilder.BacklogAgeHeat`: open work orders by age band for each property, most over 30 days first; carries MNT-002; `FacilitiesPropertyResult` gains an optional `Ages`), `Metrics/BacklogAgeContributors.cs` (pure: share over 30 days against the scope's ratio of sums, excess aged, worst priority; untuned 20-work-order floor), monitor OPS-005 (`Mycroft/Rules/BacklogAge.cs`, evaluator `OPS005_BACKLOG_AGE`, Mycroft metric `OLD_BACKLOG_SHARE` on the FACILITIES dataset, dependency rows on work-order status and completion, `IRuleSourceReader.BacklogAsync` over `sem.fnWorkOrderBacklog`), condition kind `BACKLOG_AGE` with three playbooks (`OPERATIONS.READ`; no outcome check) and `RecommendationService.BacklogFactsAsync`. Monitors 32, first versions 10, Mycroft metrics 13 in `02-verify.sql`. Fixture: `docs/kpi-fixtures.md` section 28i. Next: C8d, the NOI waterfall.

**C8d** (built, awaiting your database step and `dotnet build` and `dotnet test`; front end checked with test, lint, tsc, build, api and db checks): the four things the plan requires for the NOI waterfall.

1. **Observation basis.** The waterfall already drawn from the NOI variance bridge table (`noi-bridge`, FIN-007) is the chart; its steps are account categories that add up to the variance. It gains the findings list and the Suggest next steps button under it (`WidgetBoard`), asked on a click. The bridge's own briefing line stays.
2. **Contributor read.** `Metrics/NoiVarianceContributors.cs` (pure `NoiVarianceCalculator`): each property's NOI shortfall against its own budget, its share of the scope's total shortfall (a ratio of sums) and the bridge steps that lowered NOI, largest first. A property with a budget NOI under 50,000 (untuned) is left out and listed.
3. **Monitor.** FIN-003 (it was a planned monitor called NOI deterioration; now "NOI behind budget"): evaluator `FIN003_NOI_BEHIND_BUDGET` (`Mycroft/Rules/NoiBehindBudget.cs`), 5/10/20% of budget NOI and at least 25,000 (untuned), scans on a schedule over the last complete month, reads actual and approved-budget lines through `IRuleSourceReader.NoiMonthAsync` and reuses `FinanceCalculator.Bridge` for the category evidence. Mycroft metric `NOI_BUDGET_VARIANCE_PCT` on the two finance datasets (trust gate applies). Findings show on the bridge through `mycroft.ChartFindingLink` (FIN-007 to FIN-003). Audience as FIN-001.
4. **Playbook.** Three rows in `db/seed/14-playbooks.sql` (which category holds the shortfall, the accounts behind it, small budgets), condition kind `NOI_BEHIND`. `RecommendationService.NoiFactsAsync` builds the evidence from `IFinanceService` for the last complete month, all KNOWN.

**Changed from the plan.** `GET /recommendations` checks FINANCE.READ for this kind (`ConditionKinds.PermissionFor`), and the client now asks for the permission of the measure's kind (`recommendationPermission`); before this it asked for LEASING.READ for every measure, which hid the steps on the turn and backlog charts from people without it. A monitor has no outcome check yet (`CanWatch`). **Not built:** a property-level waterfall in the chart itself (the bridge is the scope's), an outcome check, a simulator scenario for FIN-003. Monitors stay 32, first versions 11, Mycroft metrics 14 in `02-verify.sql`. Fixture: `docs/kpi-fixtures.md` section 28j. Tests: `NoiVarianceTests.cs`, `playbooks.test.ts`, `recommendation.test.ts`, `chartFindings.test.ts`. This closes C8; C9 stays deferred.

### C9: the shared insight card (built, front end only; checked with test, lint, tsc and build)

`shared/widgets/logic/insightCard.ts` (pure `buildInsightCard`) and `ui/InsightCard.tsx`: every chart that offers next steps now shows the same nine rows in the same order, whatever the measure: observation (with its as-of date), significance (size with unit and sign, no verdict), evidence (count by label, the lines under a fold), interpretation (fact only, indicated, possible, or unknown; a confirmed cause is never offered), next step, ownership (a role, with a note that whoever drafts the action can assign a person), expected outcome (always "no improvement is estimated", with the measure to re-measure and the date), confidence and caveats (the limitations), and action state (Mycroft's latest mark on the measure, or that none watches it, and "Action: not started"). `ui/useChartMarks.ts` is the one query for Mycroft's marks, shared with `ChartFindings`. `ChartRecommendations` draws the card. Tests: `insightCard.test.ts`.

**Changed from the design.** Section 2.2 also lists "confidence". The server has no confidence score, and inventing one would be the number the design warns against, so the row states the caveats the server recorded. The design's "action state" has more stages (assigned, in progress, blocked, completed, outcome verified); a recommendation is not stored and an action has no link to a chart yet, so the card can say only that no action is started. **Not built:** a recommendation identity (`recommendationId`) and the link from an action back to the card, which would let the action state reach "drafted" and "verified" (C6 already records the verdict apart from the action, but only for the pace gap).

### C8e: the marketing scatter (built, awaiting your database step and `dotnet build` and `dotnet test`; front end checked with test, lint, tsc, build, api and db checks)

1. **Observation basis.** `FacilitiesDashboardBuilder.ChannelScatter` (widget `channel-scatter`, Channels section): each channel with at least 30 prospects and a cost is one dot, cost per lead across and lead to lease up. A scatter had one unit for both axes, so `ChartSeries` gains an optional `XUnit` (OpenAPI, `api:gen`, `adapt.ts`, `ScatterChart`, the scatter insight text); a channel left out is counted in the description. It carries MKT-002.
2. **Contributor read.** `Metrics/MarketingChannelContributors.cs` (pure `MarketingChannelCalculator`): channels that cost more per lead and convert fewer prospects than the scope, with the excess spend and the lease shortfall against the scope's ratios of sums; they reconcile to zero. Fixture: `docs/kpi-fixtures.md` section 28k.
3. **Monitor.** None. A channel's lease rate is first-source attributed and recent applications have not had time to decide, so a persistence rule would fire on immaturity. Recorded as a gap, not hidden.
4. **Playbook.** Three rows in `db/seed/14-playbooks.sql` (where the prospects stop, how much of the period has had time to lease, small channels), condition kind `MARKETING_CHANNEL`; `RecommendationService.MarketingFactsAsync` builds the evidence from `IMarketingService` over the last 90 days, all KNOWN. `GET /recommendations` checks LEASING.READ for it. No outcome check.

### C8f: the vendor scatter (built, same status)

1. **Observation basis.** `ProcurementDashboardBuilder.VendorScatter` (widget `vendor-scatter`, Vendors section): each vendor with at least 10 completed work orders is a dot, actual cost per completed work order across and the share within target up. It carries EXP-010.
2. **Contributor read.** `Metrics/VendorValueContributors.cs` (pure `VendorValueCalculator`), the same shape as the channel read. Fixture: section 28l.
3. **Monitor.** None, for the same reason of scope as C8e: this pass was asked for one new monitor, and it went to the peer-outlier type. A vendor monitor needs a decision about what a "dearer vendor" means across trades first.
4. **Playbook.** Three rows (what the work orders were, which missed their target and why with the property team, small vendors), condition kind `VENDOR_VALUE`, `RecommendationService.VendorFactsAsync` from `IExpenseService`. `GET /recommendations` checks FINANCE.READ. No outcome check.

**Deviation from the C8 rule.** The plan said no chart ships without all four parts. C8e and C8f ship with three: both lack a monitor. The status table says so.

### C8g: the peer-outlier monitor (built, same status)

OCC-006 (`Mycroft/Rules/PeerOutlier.cs`, evaluator `OCC006_PEER_OUTLIER`, Mycroft metric `PEER_LEASED_GAP_POINTS` on the INVENTORY dataset so the trust gate applies): reads each active property's leased and rentable beds (`IRuleSourceReader.PeerOccupancyAsync`, `sem.fnOccupancyInventoryAsOf`) and applies `PeerCohortRules.Compare`, the same rule Winston uses. 5, 10 and 15 points below the peer rate are MODERATE, HIGH and CRITICAL (untuned); a property with no snapshot or fewer than two peers is not read; one finding per property; the owner is the property manager and regional manager, the asset manager is informed at HIGH and the COO at CRITICAL. The leased occupancy chart (OCC-004) lists its findings for people already in the audience (`mycroft.ChartFindingLink`, `FINDING_METRICS`). It exercises the peer-outlier monitor type from design 5.1, the first of the missing types. Fixture: section 28m. Seed counts in `db/02-verify.sql` are now 33 monitors, 12 first versions and 15 metrics.

**Not built.** A playbook and a recommendation for the peer outlier (OCC-004 has no step family; the finding is the output), a simulator scenario, an outcome check.

## Gap review (December 14, 2026): the general recommendations against the code

Written after C8d, from the design document's sections 1 to 16 and a read of the code. It is a map, not a promise; each gap is a candidate for a part.

### Where the code meets the design

| Design principle | Status |
|---|---|
| Division of responsibility (1.1, rules 1, 11, 12) | Met and enforced structurally. Tools are fixed, read-only, enum-argument; scope comes from the signed-in user; the model may reorder and reword playbook steps but not add one; proposals write nothing until Confirm. |
| Observation, finding and action as three objects (2.3) | Mostly met. Findings, actions and outcomes exist and `ActionTarget` links an action to a metric baseline. Observations stay ephemeral and chart-local by decision. |
| Observation wording (7.1) | Met (C1): the gap and the change since the previous point are stated apart, with the basis in words. |
| Typed chart context (6.1, 11.1) | Met and tighter than the design: display text and a registry code only, 422 otherwise. |
| Term-relative alignment (4.3) | Met for pace (days before term start, prior year at the same milestones). Not general: other charts use calendar axes and there is no basis switcher (4.4). |
| Completion apart from recovery (10.5, rule 9) | Met: `OutcomeService` records a verdict apart from the action's status. |
| Expected outcome stays empty (B.2 #5) | Met: always null. |
| Labelled evidence (6.3) | Met: KNOWN, INDICATED, POSSIBLE, UNKNOWN, set by code. |
| Alert fatigue (5.3, rule 5) | Partly met: baseline pass, hysteresis, audience filtering, parent findings; chart marks only for audiences already reached. |

### Open gaps

1. **Chart families (section 3).** Covered: KPI bullets, line, area, bars and stacked bars, heat maps, small multiples, funnel and Sankey, waterfall, scatter, the Pareto, range, control, timeline, grid and status forms, calendar, a region tile map. Missing or weak: cohort and retention curves (renewals exist as measures and cards, not as censored cohort curves), real geography (the data has no coordinates), and a histogram or box plot beyond the `RANGE` form. Only six charts are action engines (pace, stage conversion, turn heat map, backlog heat map, NOI waterfall, and now the two scatters with three of four parts); the rest draw and explain but have no monitor, contributor read or playbook.
2. **Monitor types (5.1).** Of twelve: aging and deadline (LEAS-001, OPS-001), target gap (LEAS-004, FIN-001, FIN-003), funnel conversion (LEAS-008, 009), composition and threshold share (OPS-003, OPS-005), data trust (DATA-001, 003), persistence (inside the finding engine, not a rule) and now peer outlier (OCC-006). Not built: trend or slope, change point, cohort drift, cross-metric consistency. The marketing and vendor scatters have no monitor.
3. **Recommendation coverage (6.4).** Playbooks exist for PACE_GAP, STAGE_L2A, STAGE_A2L, TURN_READINESS, BACKLOG_AGE, NOI_BEHIND, MARKETING_CHANNEL and VENDOR_VALUE. A chart outside those gets the older generic steps from `chartNextSteps.ts`.
4. **The nine-field card (2.2).** Closed by C9 for charts with a playbook family; the generic Show me drill-down (`InsightDetail`) and the Winston sheet use their own shapes.
5. **Benchmark bands (4.2).** Targets, bullet bands, the fan chart and the range and control forms exist. A matched-peer median and interquartile band drawn as an overlay and labelled by source is not built.
6. **Controls (4.4).** Trend window and comparison controls exist (W1). A custom date range, cohort choice from the chart, and a data-as-of line on every chart are uneven.
7. **Monitor this (10.4).** Follow this only, for an existing monitor within the person's audience. A decision (B.2 #2), not a gap.
8. **Chart markers (5.4).** Finding and resolution marks are a list under the chart, not points on the axis (the pace axis counts days before term and a finding has a date). Action markers are not built; the C6 link makes them possible for the pace gap.
9. **Winston's tools (6.2).** Nine fixed tools against the design's twelve. `GetRecommendedPlaybooks` is `GET /recommendations` and `AssessOutcome` is `OutcomeService`; neither is an AI tool, so Winston cannot call them on its own initiative. Probably safer, but a divergence.
10. **Measurement (15).** C7 counts shown, watched, verdicts and feedback and lists what it cannot count. The unsupported-cause rate is zero by construction, tested only by the seeded evaluation set.
11. **Recommendation identity (11.2).** A recommendation is computed on request and has no `recommendationId`, so acceptance, edits and dismissals cannot be counted and the card cannot link to its action.

### Risks to weigh beyond the design

- **The seed has no real cause.** Each property's story is written into `#Prof`, so a contributor read looks right by construction; "indicated" against "confirmed" cannot be validated against reality.
- **Untuned thresholds are stacking up.** The floors (20 work orders, 50,000 budget, 30 prospects, 10 work orders) and ladders on seven monitors are starting values. Several now share one alert surface and none has run against real volumes.
- **Which charts are action engines was invisible.** Closed by C11: a chart with a monitor or playbooks shows a small radar icon in its header (`ui/ChartDepth.tsx`, pure `logic/chartDepth.ts`) that opens a three-line note: watched by Mycroft, next steps from playbooks, outcome check, each as a tick or a dash. A chart that follows nothing shows no icon. The rows are read from `FINDING_METRICS`, `RECOMMENDATION_METRICS` and `OUTCOME_METRICS`, the lists the chart's own panels use, so the icon cannot claim more than the chart does. The NOI bridge (a waterfall drawn by `WidgetBoard`, not `ChartWidget`) has no header to carry it yet.

### Suggested order for what remains

Recommendation identity and the action link (gap 11, then action markers), then a monitor for the two scatters (marketing needs a maturity rule first), then trend and change-point monitors, then cohort curves when the renewal data supports censoring.
