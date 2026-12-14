# Campus Insights — From Charts to Decision and Action Engines
## Detailed Design for Chart Types, Mycroft Intelligence and Winston Action Recommendations

**Product:** Campus Insights  
**Design basis:** Current chart demonstration at `https://campus-insights-nine.vercel.app/about/charts`, supplied leasing-pace screenshot, established 16-persona model, 192 persona feature catalogue, and Mycroft/Winston architecture.  
**Date:** December 12, 2026  
**Status:** Product design recommendation; proposed, not yet validated with Campus Apartments users.

---

# 1. Executive summary

Campus Insights should evolve from a product that places an AI observation beneath a chart into a product where every important visualization is a **decision surface**. The chart remains the evidence display. Mycroft monitors the governed business condition over time. Winston explains the evidence, investigates related measures, presents options and helps the user prepare a decision. A shared action workflow assigns responsibility and tracks whether the intervention worked.

The goal is not to make every chart look like a chat window. The goal is to make a chart capable of answering six successive questions:

1. **See:** What changed?
2. **Interpret:** Why does it matter?
3. **Investigate:** What data might explain it?
4. **Decide:** What response is justified?
5. **Act:** Who will do what, by when?
6. **Verify:** Did the condition improve?

A chart becomes an action engine when it closes that loop.

## 1.1 The essential division of responsibility

| Component | Responsibility | Must not do |
|---|---|---|
| Chart / visualization | Present data, comparisons, targets, trends and selected evidence | Pretend to diagnose causes that are not in the data |
| Deterministic analytics | Calculate the observation, comparison, contribution, forecast and threshold | Change certified metric definitions without governance |
| Mycroft | Monitor business conditions, evaluate rules, correlate changes, create and maintain durable findings, route them to authorized personas, detect recovery | Treat every row change or visual movement as a business finding |
| Winston | Explain findings, investigate authorized data, compare cohorts, surface possible drivers, propose next steps and prepare actions | Invent official findings, assert unproven causality, alter severity or bypass permissions |
| Action workflow | Assign an owner, due date, status, approval, evidence and outcome | Change an authoritative source system unless a separately approved integration allows it |
| Human user | Apply judgment, approve material actions and own business decisions | Be asked to trust unexplained AI conclusions |

This is consistent with the established Campus Insights principle: Mycroft watches the business; Winston helps the user understand and respond; the authorized user retains decision authority.

## 1.2 What the current chart experience already does well

The supplied leasing-pace screenshot shows a useful baseline:

- Line, area, column, heat-map and small-multiple display modes.
- Time-window controls for all, last 12 and last 6 periods.
- Current-term versus prior-term comparison.
- A chart-specific question: “Is this term ahead or behind at the same point?”
- A selected observation and an “insight 4 of 5” navigation concept.
- An explanation panel showing the series values.
- Suggested next steps.
- A caveat that suggested next steps are based on the numbers shown, not findings about cause.
- A branded Winston/mascot presence.

That is a strong starting point. It already moves beyond a conventional chart by presenting observations and guidance.

## 1.3 What should change next

The visible example still has a gap between an observation and an actionable recommendation:

- “Last term is highest at 96.0% and this term lowest at 95.0%” describes the ranking but does not say what decision it should inform.
- “Start with the biggest mover” is a useful navigation hint, but it is not yet a business action.
- “Change +1.0 pp” needs an explicit comparison basis. If it means change since the prior checkpoint, label it as such. The gap between 95% this term and 96% last term is a separate comparison and is -1.0 percentage point for this term relative to last term.
- The panel should identify the target or acceptable range, the business significance, available evidence, and a next step with a role or owner.
- The chart should distinguish a momentary statistical observation from a persistent Mycroft finding that remains active until the condition recovers or is formally resolved.

The next evolution should therefore add **Investigate, Recommend, Act and Monitor** behaviors, not simply more prose beneath each graph.

---

# 2. The chart-to-action experience

## 2.1 Recommended chart interaction model

Keep the chart clean and maintain its current responsive design. Add a consistent Winston panel or drawer with four stages:

| Stage | User question | What Winston should show |
|---|---|---|
| **Observe** | What is the chart telling me? | One-sentence observation, exact values, comparison gap, movement, target and confidence/data-quality state |
| **Investigate** | What might be driving this? | Ranked contributing segments, drill-down links, related metrics, records and explicit unknowns |
| **Recommend** | What are my best next steps? | Two or three prioritized options, reason, evidence, responsible persona, expected KPI and approval needs |
| **Track** | What happened after we acted? | Related Mycroft finding, assigned actions, due dates, action status, metric response and verified recovery |

Recommended persistent controls:

- **Ask Winston:** ask a question about this chart and its current filter/selection.
- **Investigate:** run a bounded, evidence-backed drill-down.
- **Create action:** prepare an action from a recommendation.
- **Monitor this:** subscribe to an existing governed monitor or request an approved watch condition.
- **View evidence:** open the contributing records or certified measure.

Do not put a large collection of buttons inside every chart. Use a small set of consistent controls, and reveal the more detailed workflow in the panel.

## 2.2 A reusable insight card

Every chart insight should use the same structure:

1. **Observation:** exact fact, with period and comparison basis.
2. **Significance:** target gap, peer gap, unusualness, financial/operating impact or deadline exposure.
3. **Evidence:** selected values, relevant contributors, source timestamp and metric definition.
4. **Interpretation status:** observed fact, possible explanation, confirmed cause (only if independently evidenced), or unknown.
5. **Recommended next step:** specific investigation or action.
6. **Ownership:** recommended persona/role; named user only when authorization and assignment rules permit.
7. **Expected outcome:** which KPI or condition should improve, by how much if a supported model can estimate it, and by when.
8. **Confidence and caveats:** data coverage, sample size, freshness, model uncertainty and assumptions.
9. **Action state:** not started, drafted, assigned, in progress, blocked, completed or outcome verified.

The product should cap the default insight view to the most useful two or three items. Users can expand to see additional observations.

## 2.3 Observation, finding and action are different objects

Do not conflate these three layers:

- **Chart observation:** a view-specific fact calculated from the current filter and period. Example: “At the December checkpoint, this term is 1.0 percentage point behind last term.”
- **Mycroft finding:** a durable, monitored business condition. Example: “Leasing pace has remained more than the approved tolerance below the comparable-term target for two consecutive checkpoints in this region.”
- **Action:** a persistent human-owned follow-up. Example: “Regional leasing manager to review the three properties contributing most to the pace gap by Friday.”

The chart may have many observations without a Mycroft finding. A Mycroft finding may appear on multiple charts. An action may be linked to several related findings.

## 2.4 The six-step action loop


```text
CHART DATA + USER CONTEXT
           |
           v
1. OBSERVE
   Exact value, movement, target gap, comparison
           |
           v
2. ASSESS SIGNIFICANCE
   Threshold, persistence, peer range, financial exposure
           |
           v
3. INVESTIGATE
   Decompose by property, cohort, stage, vendor, account, etc.
           |
           v
4. RECOMMEND
   Ranked options, evidence, uncertainty, expected outcome
           |
           v
5. ACT
   Create/assign task, review, escalation or approved workflow
           |
           v
6. VERIFY
   Re-measure KPI, detect recovery, record outcome and learning
```

This flow should be available whether the user enters through a chart, Mycroft notification, dashboard card or Winston conversation.

---

# 3. The common chart families Campus Insights should support

The following chart families cover most of the analytical needs across the 16 personas. The point is not to use every chart everywhere. Choose the visualization that matches the decision question.


| Chart family | Best question | Strong Campus Insights domains | Action-engine potential |
|---|---|---|---|

| KPI cards, sparklines and bullet charts | Fast status checks against a target, prior period, plan or threshold. | Occupancy, preleasing, renewal conversion, collections, NOI margin, work-order SLA, days-to-ready, actual spend vs budget, data freshness. | Threshold breaches |

| Line charts — time series and pace curves | The default for change over time, pace, trends, forecasts and comparisons. | Leasing pace vs last term; occupancy; renewal pace; delinquency; collections; maintenance backlog; revenue/expense run-rate; lead response time; turn time. | Level/threshold |

| Area and stacked-area charts — cumulative volume and composition over time | Show how totals accumulate or how multiple categories contribute to a whole over time. | Leased beds accumulated through a cycle; occupied/leased/available inventory; lead sources; expense composition; work-order backlog by priority; revenue mix. | Change in composition |

| Bar and column charts — rankings and comparisons | Compare properties, regions, teams, vendors, accounts, markets or categories at one point or across a small number of periods. | Properties ranked by leasing gap; regions by occupancy; vendors by SLA; properties by turn days; accounts by expense variance; markets by preleasing. | Outlier vs matched peer cohort |

| Stacked and 100% stacked bars — status and mix | Compare the composition of categories across properties or periods. | Leasing pipeline stage mix by property; unit readiness status; work-order priority mix; expense category share; resident issue types; prospect source composition. | Stage mix drift |

| Heat maps and matrix charts | Expose patterns across two dimensions, especially property × time, property × metric, building × readiness stage, or account × month. | Leasing pace by property and week; work-order aging by property and priority; readiness by building/floor; monthly expense variance by account/property; data freshness by source. | Clusters of adverse cells |

| Small multiples — one comparable chart per property or cohort | Show the same metric and scale repeatedly across a set of properties, markets, regions, vendors or teams. | One leasing-pace line per property; occupancy trends by region; turn-time distribution per property; delinquency trends by market; maintenance backlog by site. | Outlier shape |

| Funnel charts and stage conversion tables | Show progression through ordered stages where volume, conversion and drop-off matter. | Lead → contact → tour → application → approval → executed lease; renewal offer → response → accepted → signed; work order opened → assigned → in progress → completed. | Stage conversion below target |

| Cohort and retention curves | Compare groups that entered a process at the same relative time and observe their subsequent behavior. | Renewal acceptance by days before expiration; lease-up conversion by lead month; collections recovery by delinquency-entry cohort; retention by move-in year or property cohort. | Cohort deterioration |

| Waterfall charts and variance bridges | Explain how a starting value becomes an ending value through positive and negative contributions. | Budget NOI to actual NOI; prior forecast to current forecast; revenue variance; expense overrun bridge; project budget to forecast-at-completion. | A contribution exceeds materiality |

| Scatter and bubble charts | Explore relationships between two or three measures, spot outliers and identify trade-offs. | Effective rent vs leasing pace; concessions vs conversion; turn duration vs maintenance spend; vendor cost vs SLA; marketing cost per lead vs executed-lease conversion; asset NOI vs capex. | Outliers beyond expected relationships |

| Histograms, box plots and distribution charts | Understand spread, skew, medians, tails and outliers rather than only averages. | Days-to-ready distribution; work-order age; response time; lease rates by bed type; turn cost; vendor completion time; invoice processing duration. | Long-tail expansion |

| Pareto charts | Rank categories by contribution and show cumulative share. | Maintenance repeat-failure categories; expense variance accounts; resident complaint categories; work-order reopens; invoice exceptions; leasing fallout reasons. | A category's contribution materially increases |

| Calendar and seasonal heat maps | Reveal how operational demand, performance or deadlines vary by day/week/month and academic cycle. | Weekly move-in workload; leasing lead volume; renewal deadlines; work-order creation by day; turn workload by move-in week; contract and reporting deadlines. | Upcoming workload spikes |

| Timeline, Gantt and milestone charts | Show ordered tasks, dependencies, due dates and critical-path risk. | Development project milestones; make-ready steps; P3 deliverables; renewal calendar; capital project gates; inspection/commissioning and handoff. | Milestone slippage |

| Geographic maps and market/portfolio plots | Understand spatial patterns, proximity, market clusters, concentration and location-specific exposure. | Property leasing/occupancy by market; supply pipeline around university markets; service vendor coverage; insurance/weather exposure where licensed; campus proximity. | A market cluster showing simultaneous leasing/occupancy stress |



## 3.1 KPI cards, sparklines and bullet charts

**When to use it:** Fast status checks against a target, prior period, plan or threshold. Prefer bullet charts when the target and acceptable range matter; use sparklines to show direction rather than replacing a real trend chart.

**Student-housing examples:** Occupancy, preleasing, renewal conversion, collections, NOI margin, work-order SLA, days-to-ready, actual spend vs budget, data freshness.

**What Mycroft should monitor:** Threshold breaches; deviation from target; sustained deterioration; sudden movement; target-date risk; stale or incomplete source detection.

**What Winston should do:** Explain the current value and target gap; decompose movement into known components; compare with the appropriate peer/term; recommend a focused investigation; draft a follow-up action.

**Action path:** Open the relevant trend; compare against target; investigate contributors; create an owner/due-date action; watch the metric for recovery.

**Design caution:** A green/red number without period, denominator, source timestamp or target definition is not trustworthy. Never imply that a 95% value is good or bad without the agreed benchmark and business context.


## 3.2 Line charts — time series and pace curves

**When to use it:** The default for change over time, pace, trends, forecasts and comparisons. Particularly useful when equivalent points in academic terms matter.

**Student-housing examples:** Leasing pace vs last term; occupancy; renewal pace; delinquency; collections; maintenance backlog; revenue/expense run-rate; lead response time; turn time.

**What Mycroft should monitor:** Level/threshold; slope and acceleration; persistent gap vs target or comparator; change point; forecast crossing a target/deadline; divergence between current and prior term; unexpected flatline or missing updates.

**What Winston should do:** Explain the latest gap and its trajectory; quantify when the gap began; compare matched academic-calendar checkpoints; show which properties or segments contribute; distinguish an improving trend from a remaining target gap.

**Action path:** Inspect the contributing properties; compare stages, bed types, regions and source channels; create an investigation/recovery plan; set a watch condition for the next checkpoint.

**Design caution:** Do not compare calendar dates when terms start on different dates. Normalize by weeks before move-in, days before classes, or another approved term-relative index. Forecasts must show uncertainty and assumptions.


## 3.3 Area and stacked-area charts — cumulative volume and composition over time

**When to use it:** Show how totals accumulate or how multiple categories contribute to a whole over time. Use stacked area for composition, not for precise comparison of many small series.

**Student-housing examples:** Leased beds accumulated through a cycle; occupied/leased/available inventory; lead sources; expense composition; work-order backlog by priority; revenue mix.

**What Mycroft should monitor:** Change in composition; category share crossing limits; backlog accumulation; a component driving total growth/decline; imbalance between inflow and completion.

**What Winston should do:** Identify which component is expanding or shrinking; separate total movement from mix shift; investigate the source of an accumulating backlog; recommend action on the largest actionable component.

**Action path:** Filter to a component; open the records contributing to it; assign remediation to the responsible team; monitor whether the component shrinks.

**Design caution:** A stacked chart can hide one series behind another. Provide direct labels, absolute values and percentage/share modes. Avoid too many series.


## 3.4 Bar and column charts — rankings and comparisons

**When to use it:** Compare properties, regions, teams, vendors, accounts, markets or categories at one point or across a small number of periods. Horizontal bars are usually better for long labels and rankings.

**Student-housing examples:** Properties ranked by leasing gap; regions by occupancy; vendors by SLA; properties by turn days; accounts by expense variance; markets by preleasing.

**What Mycroft should monitor:** Outlier vs matched peer cohort; persistent underperformance; rapid rank movement; concentration of portfolio exposure; multiple metrics moving together.

**What Winston should do:** Explain the gap between the selected property and its cohort; expose whether the comparison is fair; show the top records or categories behind the bar; distinguish an outlier from a structurally different asset.

**Action path:** Create a property/region review; route vendor remediation; inspect the largest contributors; apply a recovery playbook; add the property to a watchlist.

**Design caution:** Rankings can punish properties with different markets, bed mixes, academic calendars or asset condition. Offer cohort selection and show raw values plus normalized measures.


## 3.5 Stacked and 100% stacked bars — status and mix

**When to use it:** Compare the composition of categories across properties or periods. Use absolute stacked bars when total volume matters; 100% stacked when mix is the question.

**Student-housing examples:** Leasing pipeline stage mix by property; unit readiness status; work-order priority mix; expense category share; resident issue types; prospect source composition.

**What Mycroft should monitor:** Stage mix drift; an increasing share of aged or blocked records; unusually high proportion of unready units; shift in expense or lead-source mix.

**What Winston should do:** Identify which part of the mix is changing; compare with target/peer mix; drill into the records in the problematic segment; suggest the relevant team's follow-up.

**Action path:** Open the affected stage/status list; create a queue for the owners; review the workflow step with elevated ageing; monitor composition recovery.

**Design caution:** 100% charts can hide whether the absolute count doubled. Always make total volume available alongside percentage composition.


## 3.6 Heat maps and matrix charts

**When to use it:** Expose patterns across two dimensions, especially property × time, property × metric, building × readiness stage, or account × month.

**Student-housing examples:** Leasing pace by property and week; work-order aging by property and priority; readiness by building/floor; monthly expense variance by account/property; data freshness by source.

**What Mycroft should monitor:** Clusters of adverse cells; persistent hotspots; simultaneous issues across related metrics; new hotspots; unresolved cells beyond their expected duration.

**What Winston should do:** Summarize the cluster rather than narrating every cell; identify which property/time combination is driving the pattern; compare to prior heat maps; recommend a targeted drill-down.

**Action path:** Select hotspot cells; create one parent finding with child records; route to property/regional owner; initiate a targeted review; watch the hotspot until it clears.

**Design caution:** Heat maps are visually expressive but can exaggerate small differences. Use calibrated scales, accessible legends, sample counts and hover values; don't let colour alone define severity.


## 3.7 Small multiples — one comparable chart per property or cohort

**When to use it:** Show the same metric and scale repeatedly across a set of properties, markets, regions, vendors or teams. Excellent for spotting different shapes that are hidden by portfolio averages.

**Student-housing examples:** One leasing-pace line per property; occupancy trends by region; turn-time distribution per property; delinquency trends by market; maintenance backlog by site.

**What Mycroft should monitor:** Outlier shape; trend divergence; properties that fail to recover; cohort clusters; a shared shock affecting many assets.

**What Winston should do:** Classify the properties into patterns such as ahead/on-plan/behind, accelerating/decelerating, improving/not recovering; explain why an individual property was selected for attention.

**Action path:** Select a property cohort; create regional coaching/recovery actions; compare a selected property to its closest peers; monitor whether it rejoins the expected band.

**Design caution:** Keep axes and date alignment comparable, or explicitly indicate differences. Limit the number of panels and provide a ranked summary.


## 3.8 Funnel charts and stage conversion tables

**When to use it:** Show progression through ordered stages where volume, conversion and drop-off matter. A table of stage volumes and conversion rates often complements the funnel.

**Student-housing examples:** Lead → contact → tour → application → approval → executed lease; renewal offer → response → accepted → signed; work order opened → assigned → in progress → completed.

**What Mycroft should monitor:** Stage conversion below target; unusually high drop-off; aged records at a stage; delayed handoff; a queue that is not progressing; conversion gap by source/property/team.

**What Winston should do:** Identify the largest loss in both count and percentage terms; distinguish stage volume from stage conversion; retrieve aged records; identify candidate bottlenecks without claiming an unproven cause.

**Action path:** Create a stage-specific follow-up queue; assign aging applications/leads; review response coverage; run a defined coaching or process check; measure conversion after intervention.

**Design caution:** Stage definitions and cohort windows must be consistent. Do not divide by the wrong denominator or compare immature cohorts with cohorts that had more time to convert.


## 3.9 Cohort and retention curves

**When to use it:** Compare groups that entered a process at the same relative time and observe their subsequent behavior. Essential for renewals, retention and conversion learning.

**Student-housing examples:** Renewal acceptance by days before expiration; lease-up conversion by lead month; collections recovery by delinquency-entry cohort; retention by move-in year or property cohort.

**What Mycroft should monitor:** Cohort deterioration; a renewal response curve falling below historical range; unusually slow conversion; early warning at a consistent point in the lifecycle.

**What Winston should do:** Explain how a cohort compares with mature historical cohorts; identify where it begins to diverge; show whether the observation is based on enough matured records; recommend timely, targeted follow-up.

**Action path:** Prioritize expiring cohorts; open the affected renewal records; prepare a retention outreach queue for authorized staff; monitor acceptance over a defined window.

**Design caution:** Handle censored/incomplete cohorts. A cohort still in progress cannot be compared as if its outcome were final.


## 3.10 Waterfall charts and variance bridges

**When to use it:** Explain how a starting value becomes an ending value through positive and negative contributions. Particularly important for finance and NOI.

**Student-housing examples:** Budget NOI to actual NOI; prior forecast to current forecast; revenue variance; expense overrun bridge; project budget to forecast-at-completion.

**What Mycroft should monitor:** A contribution exceeds materiality; an unexpected swing appears in a category; repeated variance in an account/property; a bridge fails to reconcile.

**What Winston should do:** Identify the largest drivers; trace each driver to accounts/properties/transactions; distinguish timing, volume, rate and mix effects when the data supports it; prepare a review brief.

**Action path:** Assign variance investigation to the responsible owner; open the source transaction list; create a forecast adjustment draft for approval; track whether the variance is corrected or accepted.

**Design caution:** The bridge must reconcile exactly to its start and end values. Distinguish actuals, accruals, commitments, forecast and budget.


## 3.11 Scatter and bubble charts

**When to use it:** Explore relationships between two or three measures, spot outliers and identify trade-offs. A correlation is a signal for investigation, not proof of cause.

**Student-housing examples:** Effective rent vs leasing pace; concessions vs conversion; turn duration vs maintenance spend; vendor cost vs SLA; marketing cost per lead vs executed-lease conversion; asset NOI vs capex.

**What Mycroft should monitor:** Outliers beyond expected relationships; changes in relationship over time; quadrant shifts; assets with high cost and poor outcome; unusual residuals from an approved model.

**What Winston should do:** Describe the selected point's position relative to peers; show its key context; suggest plausible dimensions to inspect; explicitly state that correlation does not establish causation.

**Action path:** Open outlier details; compare matched properties; prepare a pricing/operations/vendor review; test an approved scenario; add the asset/vendor to a watchlist.

**Design caution:** Use appropriate scales, expose sample size and cohort filters, and avoid implying causation from visual association.


## 3.12 Histograms, box plots and distribution charts

**When to use it:** Understand spread, skew, medians, tails and outliers rather than only averages.

**Student-housing examples:** Days-to-ready distribution; work-order age; response time; lease rates by bed type; turn cost; vendor completion time; invoice processing duration.

**What Mycroft should monitor:** Long-tail expansion; rising 90th percentile; outlier clusters; increasing variance; SLA breach concentration.

**What Winston should do:** Explain median vs tail behavior; show which records make up the long tail; compare property/vendor distributions; recommend removing or resolving the highest-impact tail cases.

**Action path:** Create an aged-record queue; prioritize repeat offenders; review capacity or process; monitor median and upper percentile after intervention.

**Design caution:** Averages hide tails. Define exclusion rules, show counts and don't treat every statistical outlier as an error.


## 3.13 Pareto charts

**When to use it:** Rank categories by contribution and show cumulative share. Useful for selecting a small number of issues to investigate first.

**Student-housing examples:** Maintenance repeat-failure categories; expense variance accounts; resident complaint categories; work-order reopens; invoice exceptions; leasing fallout reasons.

**What Mycroft should monitor:** A category's contribution materially increases; a small set of categories dominates total loss/backlog; historical Pareto concentration changes.

**What Winston should do:** Identify the categories accounting for most of the measured burden; drill to representative records; suggest a root-cause workshop or focused remediation.

**Action path:** Create a focused action for the top category; assign the owning team; define a baseline and expected reduction; track recurring volume after intervention.

**Design caution:** The ranking depends on the chosen measure—count, dollars, days or severity. Make that explicit and don't assume a count-heavy category has the greatest financial impact.


## 3.14 Calendar and seasonal heat maps

**When to use it:** Reveal how operational demand, performance or deadlines vary by day/week/month and academic cycle.

**Student-housing examples:** Weekly move-in workload; leasing lead volume; renewal deadlines; work-order creation by day; turn workload by move-in week; contract and reporting deadlines.

**What Mycroft should monitor:** Upcoming workload spikes; deadlines clustering; missed expected tasks; seasonal demand exceeding capacity; abnormal patterns vs the same academic period.

**What Winston should do:** Translate the pattern into a preparation window; show expected workload and available capacity; identify due obligations or properties requiring staffing plans.

**Action path:** Create a readiness checklist or staffing review; sequence maintenance work; assign deadline owners; start a pre-peak preparation plan.

**Design caution:** Use the student's academic calendar and property-specific dates; a calendar-year comparison can be misleading.


## 3.15 Timeline, Gantt and milestone charts

**When to use it:** Show ordered tasks, dependencies, due dates and critical-path risk. These are more operational than statistical charts.

**Student-housing examples:** Development project milestones; make-ready steps; P3 deliverables; renewal calendar; capital project gates; inspection/commissioning and handoff.

**What Mycroft should monitor:** Milestone slippage; dependency not completed; critical-path impact; approval overdue; task due soon without owner; repeated schedule change.

**What Winston should do:** Explain which dependency creates the risk; identify affected downstream milestones; prepare an escalation brief; suggest owners and recovery options.

**Action path:** Create/assign a task; escalate a blocked dependency; prepare a revised forecast for approval; verify that downstream milestones recovered.

**Design caution:** Maintain baseline dates, current forecast dates and actual dates separately. Do not silently move the baseline when a forecast changes.


## 3.16 Geographic maps and market/portfolio plots

**When to use it:** Understand spatial patterns, proximity, market clusters, concentration and location-specific exposure.

**Student-housing examples:** Property leasing/occupancy by market; supply pipeline around university markets; service vendor coverage; insurance/weather exposure where licensed; campus proximity.

**What Mycroft should monitor:** A market cluster showing simultaneous leasing/occupancy stress; geographic concentration of incidents or vendor capacity issues; abrupt divergence within a submarket.

**What Winston should do:** Explain the concentration and compare properties within the same market; surface nearby relevant comparators; propose a targeted regional review.

**Action path:** Create a market cluster watchlist; allocate regional support; prepare market-level pricing/marketing review; inspect related properties.

**Design caution:** Maps can imply proximity or market equivalence incorrectly. Use defined market boundaries, source dates and licensed data.


---

# 4. Additional chart design patterns

## 4.1 Prefer a direct comparison over a decorative chart

A pie or donut chart is sometimes acceptable for a small number of mutually exclusive categories, but a sorted bar chart is usually easier to compare precisely. Avoid a 3D chart, excessive gradients, gauges with arbitrary ranges, or multiple axes that make one series visually dominate another.

Use:
- A **bullet chart** for target vs actual.
- A **line chart** for pace and history.
- A **waterfall** for financial contribution.
- A **funnel** for conversion.
- A **heat map** for multi-dimensional pattern detection.
- A **scatter plot** for relationship and outlier investigation.
- A **timeline** for task/dependency status.
- A **distribution plot** for tail performance.

## 4.2 Add benchmark bands, not just single target lines

For many operating measures, a single target line is too simplistic. Consider:
- target;
- acceptable operating range;
- historical expected range;
- matched peer median and interquartile range;
- current forecast band;
- critical threshold.

The band should be labeled by source and methodology. A benchmark is not an official target unless the business has approved it.

## 4.3 Use academic-term-relative time alignment

Student housing is seasonal. Charts should support comparisons based on:
- calendar date;
- week of academic term;
- weeks before move-in;
- days before first class;
- days before lease expiration;
- days after lead creation;
- days since work-order creation;
- days to project milestone.

For example, “December 2026 vs December 2025” may be less useful than “same number of weeks before move-in.” Make the selected basis visible.

## 4.4 Make chart controls decision-aware

The current All / Last 12 / Last 6 controls are useful. Add, where relevant:
- custom date range;
- current academic term / previous comparable term;
- same relative week of lease-up;
- budget / forecast / prior year / peer median;
- target and tolerance band;
- cohort selection;
- property/region/market filter;
- metric definition and denominator;
- data-as-of time.

A comparison should not silently mix unlike populations or different data maturity windows.

---

# 5. The Mycroft monitor catalogue that supports chart intelligence

Mycroft should not only monitor raw table changes. It should evaluate governed metrics and business conditions after the relevant data has arrived and passed trust checks.

## 5.1 Monitor types

| Monitor type | What it detects | Example |
|---|---|---|
| Threshold | Metric crosses an approved boundary | Work orders exceed the approved critical backlog threshold. |
| Target gap | Current performance deviates from plan | Leasing pace remains 1.5 pp below the approved term curve. |
| Trend/slope | Direction or speed of movement changes | Renewal conversion declines for three checkpoints. |
| Persistence | A condition remains unresolved | Make-ready blockers persist beyond the allowed window. |
| Change point | A material shift from the previous pattern | Lead volume drops abruptly compared with the normal seasonal curve. |
| Peer outlier | A property differs materially from its valid cohort | Turn time is materially above comparable properties. |
| Composition shift | The mix changes in an adverse way | A growing share of work orders is high-priority or overdue. |
| Funnel conversion | A stage conversion or progression changes | Application-to-executed-lease conversion falls below expected range. |
| Cohort drift | A group progresses differently from comparable prior cohorts | Renewal cohort acceptance is deteriorating at the same days-to-expiration point. |
| Aging/deadline | An item is near or beyond a due date | P3 deliverable or work order is due with no owner or completion. |
| Cross-metric consistency | Related values do not reconcile or appear contradictory | Lease status and availability snapshot disagree. |
| Data trust | A dataset is stale, incomplete or unreconciled | Leasing extract has not updated within its expected cadence. |

## 5.2 Monitor evaluation frequency

Do not evaluate every monitor at every chart refresh.

Use:
- event-driven or short micro-batch evaluation for important status changes, move-in risks and overdue operational work;
- 15–60 minute scans for time-sensitive queues where the source refresh supports it;
- daily evaluation for leasing pace, collections aging, backlog and data freshness;
- weekly cohort/trend analysis for marketing, vendor and property comparisons;
- period-complete/monthly evaluation for financial and asset reporting;
- deadline-based scans for contracts, projects, university obligations and reporting calendars.

The monitor's evaluation schedule must not imply source freshness that the ingestion source cannot provide. Entrata API polling, Data Share refresh and other feeds may have different latency. Display the actual source-as-of timestamp.

## 5.3 Finding lifecycle and noise reduction

Each persistent finding should have:
- stable identity and parent/child correlation;
- severity/priority from governed rules, not LLM judgment;
- first observed and last evaluated timestamps;
- affected entities and data scope;
- supporting evidence and calculation versions;
- current owner and due date where action is needed;
- acknowledgement and activity history;
- suppression reason if muted;
- recovery condition and re-open/recurrence logic.

Use persistence thresholds, hysteresis, cooldown and deduplication. If the metric moves a tiny amount around a boundary, the system should not repeatedly create and close findings.

## 5.4 What belongs on the chart

Useful overlays:
- target and tolerance band;
- forecast band;
- approved peer range;
- Mycroft finding marker at first detection;
- action marker where an intervention started;
- resolution marker;
- annotations for academic-calendar or business events;
- freshness/coverage badge.

Do not show every raw CDC event. Show only meaningful business events or selected annotations.

---

# 6. Winston: the investigation and recommendation engine

## 6.1 Winston should understand chart semantics, not just see a screenshot

When Winston is invoked from a chart, it should receive a structured chart-context object from the application/API. Do not rely on an LLM trying to infer values from chart pixels.

Minimum chart context:
- chart identifier and version;
- persona and authorized scope;
- metric identifier and definition version;
- unit, denominator, date basis and grain;
- chart type;
- filter state and selected point/series;
- displayed values and comparison series;
- target and benchmark definitions;
- source timestamps, freshness and completeness;
- data quality and sample size;
- any linked Mycroft findings and actions;
- user permissions and allowed operations.

## 6.2 Winston's bounded chart tools

| Tool/capability | Purpose |
|---|---|
| `GetChartContext` | Retrieve the current authorized chart state and metric definition. |
| `ExplainObservation` | Produce a plain-language explanation of the exact selected value/gap. |
| `DecomposeMetric` | Break a metric into approved components or segments. |
| `CompareCohorts` | Compare the selected property/group with a valid peer cohort or prior term. |
| `RetrieveEvidence` | Get permitted records contributing to a value or finding. |
| `InvestigateContributors` | Rank potential contributors and identify missing evidence. |
| `ForecastApprovedMetric` | Call an approved model or forecast service with explicit assumptions. |
| `GetRecommendedPlaybooks` | Retrieve approved workflows for this type of condition and persona. |
| `DraftAction` | Prepare a task, review request or escalation with evidence and proposed owner. |
| `CreateActionAfterConfirmation` | Persist the action only after permission and confirmation checks. |
| `WatchFinding` | Subscribe to or configure a supported governed monitor. |
| `AssessOutcome` | Compare the metric after an intervention and report whether it recovered. |

No unrestricted natural-language-to-SQL tool should be necessary for routine chart behavior. The tools should use certified semantic APIs and enforce the same authorization as the UI.

## 6.3 Recommendation contract

Every action recommendation should contain:

| Field | Meaning |
|---|---|
| `recommendationId` | Stable recommendation identity for feedback and history. |
| `observation` | Exact measured fact and period. |
| `significance` | Target gap, peer gap, threshold or materiality explanation. |
| `evidence` | Metric IDs, source records and calculation versions. |
| `hypotheses` | Candidate explanations, explicitly labeled as unconfirmed unless independently verified. |
| `recommendedAction` | Specific investigation or business step. |
| `ownerPersona` | Role best suited to own it. |
| `suggestedOwner` | Optional named user, only if directory/access rules permit. |
| `dueDate` | Suggested due date and the reason it is time-sensitive. |
| `expectedKpi` | Measure to watch after action. |
| `expectedOutcome` | Expected result only when a supported model or approved rule can estimate it. |
| `confidence` | Data/model confidence and main limitations. |
| `approvalRequired` | Human decision/approval required before action. |
| `status` | Available, needs data, draft, assigned, blocked, completed or verified. |

The recommendation engine should distinguish:
- **Known:** supported by source data.
- **Indicated:** consistent with a measured relationship, but not proof of cause.
- **Possible:** a hypothesis to investigate.
- **Unknown:** the source data does not answer the question.

## 6.4 Recommendation quality test

A recommendation is not good enough if it only says:
- “Look into this.”
- “Improve leasing.”
- “Review the property.”
- “Consider contacting the vendor.”
- “Start with the biggest mover.”

A strong recommendation specifies:
- which property, cohort, stage, category or record to inspect;
- why it was selected;
- what evidence supports the next step;
- which persona should own it;
- what action is being proposed;
- what metric will show whether it worked.

---

# 7. Detailed design of the current leasing-pace example

The supplied screenshot is an excellent candidate for the first upgraded chart-action engine.

## 7.1 What the chart appears to show

At the selected latest checkpoint:
- This term: 95.0%.
- Last term: 96.0%.
- The current term is therefore 1.0 percentage point behind the prior term at that checkpoint.

The panel also shows a `+1.0 pp` change for the current term and `0.0 pp` for last term. The UI should state exactly what that change is measured against—for example, “change since prior checkpoint” or “change since last month.” It must not be confused with the `-1.0 pp` gap vs last term.

## 7.2 Better observation card

Suggested copy, assuming the +1.0 pp is the period-over-period movement:

> **This term is 1.0 percentage point behind last term at the December checkpoint.** This term improved 1.0 pp since the prior checkpoint, while last term was unchanged over the same interval. The gap remains, but the current trend is improving.

This gives the user both the comparative status and the trend direction. It avoids treating an improvement as a failure or assuming that a one-point gap is automatically material.

## 7.3 Suggested next steps upgraded into actual decision support

**1. Find where the term gap is concentrated.**  
Break the 1.0 pp portfolio gap down by property and region. Rank the absolute contribution to the portfolio gap and show the property denominator. Offer a small-multiples view and a drill-down to the largest contributors.

**2. Identify which leasing stage needs attention.**  
For the highest-contributing properties, compare lead response, tour conversion, application completion, approval-to-lease execution, renewals and cancellations. Show stage conversion and aging, not only totals.

**3. Compare like-for-like inventory.**  
Check whether the term comparison is affected by differences in available beds, bed types, inventory changes, property timing or move-in dates. Flag any incomplete or non-comparable cohort.

**4. Create a regional review action.**  
Prepare a task for the relevant regional manager or leasing operations owner: review the identified properties and confirm whether the gap is attributable to pipeline, conversion, inventory or another validated factor. User confirms owner and due date.

**5. Monitor the recovery.**  
Create/link a Mycroft finding with an agreed tolerance and evaluation cadence. Track whether the gap narrows at the next comparable checkpoint.

## 7.4 What the chart should reveal when a user clicks the gap

Clicking the latest comparison should expose:
- exact current/prior values;
- absolute gap in percentage points;
- relative percentage difference (only if useful and clearly labeled);
- current-term change vs prior checkpoint;
- target gap;
- properties contributing to the gap;
- bed/lease denominator;
- whether the comparison is like-for-like;
- data-as-of time;
- existing findings and actions.

The key point: **the chart should make it easy to go from a portfolio-level gap to the properties and leasing stages that can explain it.**

---

# 8. Persona-specific chart and action design

The chart family may be shared, but the decision workflow is persona-specific.

| Persona | Most useful chart families | Mycroft emphasis | Winston action engine |
|---|---|---|---|
| **P01 Executive Leadership** | KPI/bullet, line, ranking bars, stacked composition, waterfall, heat map, scenario charts | Materiality, persistent portfolio risk, NOI/forecast deviations and concentration | Executive brief, decision options, intervention ranking, capital/strategy decision register |
| **P02 COO / Portfolio Operations** | Property ranking, heat map, small multiples, timeline, line, Pareto | Cross-property execution, readiness, service backlog, repeat issues and overdue actions | Route operating exception, assign regional intervention, prepare operating-review pack, verify recovery |
| **P03 CFO / Controller / FP&A** | Waterfall, line, bar, stacked composition, distribution, reconciliation matrix | Reconciliation failure, variance materiality, cash/AR movement and forecast drift | Trace variance to accounts/records, prepare reconciliation action, draft approved commentary |
| **P04 Asset Manager / Investment** | Line, scatter/bubble, waterfall, small multiples, cohort, scenario sensitivity | NOI drivers, asset-plan deviation, capex exposure, peer outliers | Investigate asset drivers, compare underwriting, prepare hold/renovate/reposition analysis |
| **P05 Regional Manager** | Ranked bars, heat map, small multiples, line, action aging | Property outliers, leasing pace, turn risk, collections and overdue recovery actions | Create property recovery plans, assign owners, prepare weekly review, monitor coaching outcomes |
| **P06 Property Manager** | KPI cards, timeline/calendar, readiness status, funnel, work-order age distribution | Move-in risk, aged blockers, service priority and property-level exceptions | Open affected records, prepare daily action list, hand off to leasing/maintenance, update field status |
| **P07 Leasing Operations Manager** | Pace lines, funnel, stage aging, cohort, stacked mix, ranking bars | Pace gap, stage conversion, renewal cohort risk, cancellations and inventory mismatch | Create stage-specific follow-up, renewal queue, leasing recovery checklist, monitor next checkpoint |
| **P08 Leasing / Business Data Analyst** | All common chart types, especially cohort, scatter, waterfall, distribution and small multiples | Metric anomalies, data quality, forecast bias and cohort breaks | Explain definitions, reproduce calculations, investigate contributors, generate report/analysis |
| **P09 Marketing Analyst** | Funnel, stacked source mix, cohort, scatter, map, cost-per-stage bars | Lead quality, tracking failure, channel conversion and spend anomalies | Investigate attribution, allocate budget for approval, run campaign test, monitor lease conversion |
| **P10 University Partnership / P3 Manager** | KPI/bullet, milestone timeline, obligation calendar, heat map, waterfall | Upcoming deliverable, partner KPI deviation, milestone slippage and disclosure readiness | Prepare partner brief, assign obligation owner, escalate late milestone, assemble evidence package |
| **P11 Facilities / Maintenance Leader** | Work-order aging distributions, priority bars, heat map, Pareto, timeline, line | SLA breach, repeat failure, readiness backlog, safety priority and vendor delay | Create prioritized work queue, route repeat failure, escalate blocked turn, track readiness recovery |
| **P12 Procurement / Vendor Manager** | Spend bars, Pareto, scatter cost-vs-performance, contract timeline, waterfall | Duplicate/unusual spend, vendor SLA drift, contract expiry and supplier concentration | Prepare vendor remediation, source/bid review, contract renewal task and savings validation |
| **P13 Development / Capital Projects Leader** | Gantt/timeline, budget waterfall, burn-up/burn-down, risk matrix, scatter | Critical-path slippage, cost-to-complete, change-order risk and unowned dependencies | Escalate dependency, prepare change request, revise forecast for approval, verify handoff readiness |
| **P14 Investor / Ownership Reporting** | KPI/bullet, line, waterfall, composition bars, period matrix | Reporting deadline, unexplained financial movement, data reconciliation and approval status | Prepare restricted report package, resolve missing evidence, route approvals, log delivery |
| **P15 CIO / Data / Platform Administrator** | Pipeline time series, freshness heat map, error bars/distribution, SLA bars, event-volume charts | Source freshness, API quota, extraction failures, CDC lag, mapping drift and platform SLO breaches | Retry/replay, open integration incident, adjust approved schedule, certify or quarantine data |
| **P16 Legal / Risk / Compliance** | Obligation calendar, deadline bars, risk matrix, evidence-completeness heat map, aging timeline | Missed deadlines, access exceptions, contract obligations, AI-use approvals and retention state | Assign remediation, request evidence, escalate for counsel review, prepare audit package |

---

# 9. Recommended Winston design patterns by persona

## 9.1 Executive and COO: from chart to decision brief

A portfolio chart should let the user:
- select the material movement;
- see its contribution to portfolio results;
- view the affected regions/properties;
- inspect open findings and actions;
- compare intervention options;
- create an executive/operating decision record.

Winston should generate a decision brief containing:
- decision required;
- what changed;
- evidence and source dates;
- estimated exposure, if supported;
- options and trade-offs;
- recommended owner;
- required approval;
- review date and success measure.

## 9.2 Finance and asset management: from variance to investigation

A waterfall or trend should let the user:
- select a material contribution;
- drill through to accounts/properties/transactions;
- compare it with budget, prior forecast and historical range;
- distinguish timing, volume, rate and mix effects when supported;
- prepare a reconciliation or asset review action;
- retain the explanation and approval trail.

Winston should not simply write “expenses increased because maintenance was higher.” It must show the maintenance-account evidence and say whether it is an observed contribution, a plausible driver or a confirmed cause.

## 9.3 Regional and property teams: from exception to work queue

A heat map, timeline or daily KPI should let the user:
- select one affected property or task group;
- see the underlying work records;
- know priority, deadline, owner and dependencies;
- prepare an action or handoff;
- update the status from mobile;
- verify that the issue cleared.

Avoid requiring property teams to re-enter transactions that are already maintained in Entrata or another system of record. Campus Insights should track intelligence, assignments and follow-up, not create a shadow PMS.

## 9.4 Leasing and marketing: from conversion gap to targeted intervention

A funnel or cohort chart should let the user:
- identify the stage and cohort where the gap starts;
- see count and conversion rate;
- compare mature cohorts and matched properties;
- inspect authorized lead/application activity;
- create a specific follow-up or campaign test;
- measure whether conversion changed.

Winston should not automatically recommend lowering rents or increasing marketing spend merely because conversion is down. It should first identify which stage, audience, inventory and property cohorts are affected.

## 9.5 Specialist functions: from calendar/risk to controlled obligation

P3, procurement, development, investor reporting and legal charts should turn deadlines, milestones and missing evidence into durable obligations and approval tasks. The chart should not be treated as the legal or contract source of truth; it should link back to the authorized agreement/document and retain its effective date and approval history.

---

# 10. Interaction details: what users should be able to do from a chart

These interactions should be standardized across chart families, with only relevant actions offered in each context.

## 10.1 Select and inspect

- Select a data point, bar, heat-map cell or funnel stage.
- Pin a comparison point.
- View underlying count and denominator.
- Show data-as-of time and source.
- Open allowed underlying records.
- Compare with target, last period, same point last term or peer cohort.

## 10.2 Ask Winston

Suggested contextual prompts:
- “Why did this move?”
- “What properties contributed most?”
- “Is this unusual for this point in the academic cycle?”
- “Compare the affected properties with similar properties.”
- “Which stage is causing the largest measurable drop-off?”
- “What evidence do we have, and what is missing?”
- “What should I review first?”
- “Create a follow-up for the appropriate owner.”

Winston should pre-fill the chart's metric, selected period, filters and series into the question so the user does not have to restate the context.

## 10.3 Create action

Action creation should support:
- action type (investigate, review, contact, reconcile, inspect, prepare report, escalate, monitor);
- affected entity/property/cohort;
- suggested owner persona and permitted user;
- due date and priority;
- evidence references;
- expected KPI/outcome;
- required approval;
- comments and status.

The action should link back to the chart, observation and Mycroft finding.

## 10.4 Monitor

“Monitor this” should:
- create or subscribe the user to an approved monitor;
- show the monitored metric and scope;
- display threshold/target and evaluation cadence;
- show data freshness limitations;
- identify who owns the monitor;
- allow authorized changes or removal;
- link future findings to this chart.

Avoid allowing arbitrary users to create noisy one-off alerts with no governance.

## 10.5 Verify

After an action is completed, Mycroft should:
- re-evaluate the relevant metric;
- compare against the pre-action baseline;
- use an agreed observation window;
- identify whether the condition recovered;
- note if other factors also changed;
- capture user feedback about whether the recommendation was useful.

A task marked “completed” does not necessarily mean the business condition recovered. Keep action completion and condition resolution separate.

---

# 11. Technical design: chart context, findings and actions

## 11.1 Suggested chart context contract

The API should provide Winston with a typed object equivalent to:

```json
{
  "chartId": "leasing-pace-vs-prior-term",
  "chartVersion": "1.2",
  "persona": "P07",
  "scope": {
    "portfolio": "authorized-scope",
    "region": null,
    "property": null
  },
  "metric": {
    "metricId": "LeasingPace",
    "definitionVersion": "2026.2",
    "label": "Leasing pace",
    "unit": "percentage",
    "denominator": "eligible beds",
    "dateBasis": "academic-term-relative"
  },
  "visualization": {
    "type": "line",
    "grain": "month",
    "selectedSeries": ["current-term", "prior-term"],
    "selectedPoint": "2026-12"
  },
  "filters": {
    "term": "current",
    "comparison": "prior-comparable-term"
  },
  "dataTrust": {
    "asOf": "2026-12-12T00:00:00Z",
    "status": "current",
    "completeness": "validated",
    "sampleSize": 0
  },
  "findings": [],
  "actions": []
}
```

This is illustrative contract shape, not production data. Values such as `sampleSize` should be populated from the actual data contract, not hard-coded.

## 11.2 Suggested recommendation response contract

```json
{
  "recommendationId": "rec-public-guid",
  "observation": {
    "text": "Current term is 1.0 percentage point behind the comparable prior-term checkpoint.",
    "period": "2026-12",
    "comparisonBasis": "same academic-term-relative checkpoint"
  },
  "significance": {
    "type": "comparison-gap",
    "value": -1.0,
    "unit": "percentage-point",
    "target": null
  },
  "evidence": [],
  "hypotheses": [],
  "recommendedActions": [
    {
      "type": "investigate-contributors",
      "title": "Identify the properties contributing most to the gap",
      "ownerPersona": "P05",
      "expectedKpi": "Leasing pace gap",
      "approvalRequired": true
    }
  ],
  "limitations": [
    "The chart alone does not establish the cause of the gap."
  ],
  "status": "ready-for-user-review"
}
```

The example uses placeholder IDs and empty evidence arrays. The live service must provide actual, authorized evidence and never fabricate a record.

## 11.3 Action linkage model

An action should maintain links to:
- one or more chart observations;
- one or more Mycroft findings;
- metric and definition version;
- source record references;
- user who created/approved it;
- assigned persona/user;
- due date and status transitions;
- expected KPI;
- resolution criteria and review window;
- outcome measurement;
- audit history.

A single finding can have multiple actions. A single action can address multiple related findings. Use a durable relationship model rather than embedding action details only in Winston text.

## 11.4 Permissions

Authorization must be enforced server-side for:
- chart aggregate data;
- drill-through records;
- comparison cohorts;
- action creation/assignment;
- exported data;
- Winston tool calls;
- finding audiences;
- external partner/investor reporting.

A chart's filters do not grant a new scope. A user should never access unauthorized properties by asking Winston to investigate a chart.

---

# 12. Chart action recommendation examples

## 12.1 Leasing pace line chart

**Observation:** Current term is behind the equivalent prior-term checkpoint.

Mycroft:
- compare term-relative pace;
- watch persistence and target gap;
- consolidate property contributions;
- detect whether gap is widening or recovering.

Winston:
- identify properties contributing to the gap;
- inspect funnel stage conversion in those properties;
- verify like-for-like inventory;
- draft regional review action;
- watch the next checkpoint.

## 12.2 Leasing funnel

**Observation:** Application-to-executed-lease conversion is below its approved range.

Mycroft:
- measure conversion by mature cohort;
- detect stage aging and property/source concentration;
- identify unusual changes in incomplete applications or cancellation rates.

Winston:
- show the largest affected cohort;
- retrieve aged applications/leases where authorized;
- suggest a workflow review or follow-up queue;
- draft a leasing operations task;
- verify conversion after the intervention window.

## 12.3 Property heat map: turn readiness

**Observation:** Several properties have higher-than-normal numbers of units not ready before move-in.

Mycroft:
- identify property × date clusters;
- group linked work orders and inspection blockers;
- escalate only persistent/critical clusters.

Winston:
- show the affected units and readiness stages;
- separate missing data from genuine blockers;
- summarize common blocker categories;
- propose regional maintenance coordination;
- assign a property or facilities follow-up.

## 12.4 Maintenance age distribution

**Observation:** Median ticket age is stable, but the 90th percentile is rising.

Mycroft:
- monitor upper-percentile aging and critical ticket count;
- detect repeat failures or vendor concentration;
- compare by property and job class.

Winston:
- expose the long-tail tickets;
- classify blockers (parts, access, approval, vendor, staffing) only if data supports it;
- prepare targeted remediation;
- monitor backlog tail and SLA outcome.

## 12.5 NOI waterfall

**Observation:** Actual NOI is below budget, with two expense categories contributing most to the variance.

Mycroft:
- detect a material unexplained variance;
- require reconciliation and source freshness;
- watch recurring account/category movement.

Winston:
- drill into accounts and properties;
- distinguish volume/rate/timing effects where supportable;
- prepare controller/asset-manager investigation;
- draft variance commentary for approval;
- track whether the variance was explained or corrected.

## 12.6 Marketing scatter plot

**Observation:** One channel produces many leads but a low executed-lease conversion rate.

Mycroft:
- detect unusual lead-quality or conversion relationship;
- identify tracking/integration anomalies;
- avoid calling the channel ineffective before cohorts mature.

Winston:
- compare qualified-lead and lease conversion;
- inspect attribution completeness;
- prepare a campaign test or reallocation recommendation for approval;
- measure downstream lease results.

## 12.7 Vendor performance scatter

**Observation:** A vendor has above-peer cost and below-peer SLA attainment.

Mycroft:
- detect a persistent vendor outlier with adequate job mix and sample size;
- incorporate contract/SLA expectations if connected.

Winston:
- open the jobs and cost evidence;
- compare similar work types;
- prepare a vendor review;
- draft a remediation task;
- track performance after the review.

## 12.8 Development Gantt

**Observation:** A critical milestone is forecast to slip and blocks downstream commissioning.

Mycroft:
- monitor baseline vs forecast date;
- detect dependency delay and unowned tasks;
- determine whether the critical path is affected.

Winston:
- identify dependent milestones;
- prepare an escalation brief;
- draft a recovery action;
- route a change request for approval;
- follow the revised schedule and actual completion.

---

# 13. Design rules for trustworthy action recommendations

1. **Never infer cause from a chart alone.** Show a hypothesis and the supporting evidence, or say the cause is unknown.
2. **Do not recommend an action solely because a line moved.** Evaluate magnitude, persistence, seasonality, sample size, target and operational context.
3. **Treat data quality as part of the insight.** Stale or incomplete data should suppress, qualify or downgrade recommendations.
4. **Respect student-housing seasonality.** Compare equivalent academic-cycle points and mature cohorts.
5. **Avoid alert fatigue.** Consolidate property-level events into parent findings and rank only the material items.
6. **Make the action specific.** Identify the property, cohort, stage, account or vendor and why it matters.
7. **Give recommendations an owner.** Route to the right persona and let authorized users assign a person.
8. **Measure an outcome.** Every action should state which KPI or business condition will be rechecked.
9. **Separate task completion from business recovery.** A task may be completed while the underlying metric remains adverse.
10. **Show uncertainty honestly.** Confidence should reflect evidence completeness and model reliability, not LLM tone.
11. **Do not over-automate.** Early releases should observe, recommend and prepare; execution should remain human-approved.
12. **Never expose hidden data.** Chart context and Winston tools must inherit server-side scope and permissions.

---

# 14. Suggested product roadmap for chart-to-action capability

| Release | Capability | What users experience |
|---|---|---|
| **R1 — Contextual observations** | Exact-value explanations, comparison gaps, target labels, data freshness and improved next-step language | Users understand what the chart says and the basis for each observation. |
| **R2 — Guided investigation** | Drill-down by property/cohort/stage/category, evidence links, comparison and contribution analysis | Users can investigate why the chart moved without manually building multiple reports. |
| **R3 — Mycroft findings on charts** | Persistent finding markers, threshold/trend monitors, linked findings and resolution status | Charts become a window into the continuously monitored business. |
| **R4 — Recommendations and actions** | Role-aware playbooks, action drafts, owners, due dates, approval and audit | Users can turn an insight into accountable follow-up. |
| **R5 — Outcome verification** | Baselines, post-action measurement, recovery detection, feedback and recommendation quality metrics | Campus can tell whether recommendations actually improved outcomes. |
| **R6 — Predictive and specialist agents** | Approved forecasts, scenario services and narrow agent investigations/actions | More complex decisions receive proactive support, with human authority retained. |

## 14.1 Recommended first implementation

Use the current leasing pace chart as the first end-to-end exemplar. Do not attempt to upgrade every chart type simultaneously.

Deliver:
1. a precise chart context contract;
2. explicit labels for comparison gap vs period-over-period change;
3. target and matched-term context;
4. a property contribution drill-down;
5. a leasing funnel investigation;
6. a Winston recommendation panel;
7. a human-reviewed action draft;
8. a Mycroft monitor to follow the gap;
9. outcome verification on the next comparable checkpoint.

Once that pattern is proven, reuse it for the funnel, turn-readiness heat map, maintenance aging distribution and NOI waterfall.

---

# 15. Measurement: how we know the charts became action engines

Measure the quality of the entire decision loop, not only chart usage.

| Metric | What it measures |
|---|---|
| Chart insight engagement | Percentage of chart sessions where users open an observation or evidence detail. |
| Investigation completion | Percentage of initiated investigations that reach a useful result or a clear “insufficient data” conclusion. |
| Recommendation acceptance | Percentage of recommendations accepted, edited or dismissed, with reason codes. |
| Action conversion | Percentage of relevant findings that result in an assigned action. |
| Time to acknowledge | Time from a material finding to an authorized user acknowledging it. |
| Time to resolution | Time from finding creation to condition recovery or reasoned closure. |
| Recovery rate | Percentage of findings whose governing metric returns to the defined recovery range. |
| Recurrence rate | Percentage of resolved findings that recur within the monitoring window. |
| False-positive rate | Percentage of findings users or validation rules classify as immaterial/incorrect. |
| Unsupported-cause rate | Frequency with which Winston presents a cause that is not backed by source evidence; target should be zero for asserted facts. |
| Recommendation usefulness | User feedback and proportion of recommendations that lead to a useful decision/action. |
| Data trust incidents | Number of findings/recommendations affected by stale, incomplete or unreconciled data. |

Do not treat recommendation acceptance as success by itself. The action must improve a relevant business condition or produce a useful, well-supported investigation result.

---

# 16. Final recommendation

The strongest opportunity is to make the chart the **entry point to a persistent business decision workflow**.

Your current Winston card is a good first step because it already compares series, identifies observations and suggests next steps. The next step is not to put a longer AI explanation under every chart. It is to give Winston access to structured chart context and approved analytical tools, while Mycroft continuously monitors the governed business conditions behind those charts.

I would standardize the product around this model:

- **Charts reveal.**
- **Mycroft watches.**
- **Winston investigates and recommends.**
- **People decide and act.**
- **Campus Insights verifies the outcome.**

The best initial proof is still the leasing-pace example: show the exact term gap, identify where it is concentrated, examine the relevant leasing funnel, create an accountable regional review and monitor whether the gap narrows. It is a clear student-housing decision journey, it can begin read-only, it demonstrates shared value to leasing, property, regional and executive personas, and it establishes a reusable pattern for nearly every other chart family.

**That is the difference between a dashboard with an AI summary and an operating-intelligence product.**

---

# Appendix A — Source and validation notes

This design uses:
- The supplied screenshot of the live Campus Insights chart experience.
- The public page `https://campus-insights-nine.vercel.app/about/charts`. At the time of review, the text-accessible page returned the application shell and “Loading…” rather than the full interactive charts. Accordingly, the detailed UI assessment is grounded in the screenshot, not an assertion that every live page control was independently tested.
- The established 16-persona model and their daily/weekly/monthly journeys.
- The 192-feature persona catalogue.
- The Mycroft implementation principle that deterministic monitoring, evidence, audience resolution and finding lifecycle belong to Mycroft, while Winston explains, investigates and prepares actions for authorized humans.

Validate:
- Actual data and series definitions for each chart.
- Whether `Change +1.0 pp` is checkpoint-over-checkpoint or another comparison.
- Source freshness and denominator display.
- Which charts already support drill-through, linked findings or actions.
- Which Entrata fields/endpoints support each proposed investigation.
- Whether external finance, marketing, procurement, project and agreement sources are available.

No recommendation in this document assumes that a chart alone proves the cause of a business outcome.


---

# Appendix B — Review notes (added December 14, 2026)

These notes compare the design with what the demonstration already does. The build plan is `docs/charts-action-engines-plan.md`.

## B.1 Where I agree, and what is already built

The division of responsibility in section 1.1 is the right one and it is already how the code is split. Several things the document treats as future work exist today:

| Design asks for | Today |
|---|---|
| Observations with a drill-down and next steps (R1, R2) | `chartInsight.ts`, `chartNextSteps.ts`, `InsightDetail.tsx`: observations, the points behind them, up to three suggestions |
| A typed chart context to Winston (6.1, 11.1) | `winstonHandoff.ts` and `AiChartRules`: display text and a registry metric code only, 422 otherwise |
| Bounded, governed tools (6.2) | nine fixed read-only tools, enum arguments, scope from the caller (`AiToolbox`) |
| Draft an action, create it only after confirmation (6.2, 10.3) | proposals (`WinstonProposals.cs`): Review writes nothing, Confirm calls the ordinary endpoint |
| Durable findings with lifecycle and audience (5.3) | Mycroft M3 to M6: findings, evidence, history, audience, trust gate, baseline, hysteresis |
| Action outcomes (10.5) | ACT-007 records an actual outcome amount when an action completes; follow-through and snapshots exist |
| Term-relative comparison (4.3) | pace and "same point last year" exist; a prior-term comparator on the pace chart is the one the document uses |

So the real gap is narrower than the document suggests. It is the **links** (observation, finding, action, outcome are four unconnected records), the **comparison wording**, the **contribution drill-down for a gap**, and **verification**.

## B.2 What I would change in the design

1. **Do not add a second "chart context" with ids.** The JSON in 11.1 has `persona`, `scope`, `chartId`. We already take scope from the signed-in user and send only display text and a registry code. Keep that rule: the server rebuilds scope, persona and permissions, and re-reads the widget itself. The context contract grows by *what was selected* (point, comparison basis, series roles), not by identifiers.
2. **"Monitor this" must subscribe, not create.** Section 10.4 hints at letting a user request a watch condition. Mycroft's rules are governed data (`mycroft.MonitorRule`, a first-evaluation baseline, a trust gate). The chart control should only *follow* an existing monitor, or ask a data administrator to add one. A user-built monitor is a noise and governance risk and should stay out of scope.
3. **Gap and change are two different numbers, so draw them as two labelled lines, not one panel row.** The "+1.0 pp" confusion in 7.1 comes from `readoutAt` giving one delta against the pinned point and the panel offering another. We should state the basis in words every time ("behind last term at this checkpoint", "up since the previous checkpoint") and never show a bare "Change".
4. **A recommendation needs a rule, not a prompt.** Section 6.3 lists fields Winston fills. The honest version is that playbooks are *data* (condition kind, persona, step text, expected KPI), chosen by code. Winston may word and rank them; it may not invent the step. This keeps the "unsupported-cause rate" at zero by construction, and it means the offline assistant can do the same thing as Claude.
5. **Expected outcome should usually be empty.** 6.3 allows an expected KPI move "when a supported model estimates it". We have no such model. Say what will be re-measured and when, and leave the size of the improvement blank. A made-up uplift would be the most damaging number in the product.
6. **Action completion and recovery are separate states, and the second belongs to Mycroft.** The document says it in 10.5 and rule 9. We should make it structural: an action never closes a finding, and a finding never closes an action. A recovery needs the monitor's own recovery condition.
7. **Start read-only and in the existing screens.** The first release adds no new page. It extends the Show me panel and the Winston sheet, which people already use.
8. **Real vendors in the document.** The appendix names Entrata endpoints and Data Share. In this demonstration they stay as integration partners in the docs only; nothing here connects to them and no claim is made about a company's own data.

## B.3 Risks the document under-weights

- **Synthetic data has no true cause.** The seed tells each property a story (`#Prof`), so a contributor drill-down will look right, but "indicated" versus "confirmed" cannot be tested against reality. The evaluation set has to be built from seeded stories, and the plan must not claim measured recommendation quality.
- **Term-relative alignment needs data.** The prior-term comparator on the pace chart uses the same checkpoint of last year. A true "weeks before move-in" axis needs the term calendar per property; the seed has terms but the readiness of this index must be checked before promising it (plan C2).
- **Alert fatigue returns through the chart.** Finding markers on every chart will multiply what a person sees. Markers show only findings the person is already in the audience of, and only on the chart whose metric the monitor watches.
- **Seasonality in persistence rules.** A "two consecutive checkpoints below tolerance" rule fires in every August. Rules must compare like with like, which is what the term-relative gap measure is for.
- **Measurement of the loop needs counts, not content.** Section 15 metrics should be stored as counts and reason codes, in the same way as `ops.AiUsage` and `app.WinstonOutcome`, never the text of a recommendation or a record.
