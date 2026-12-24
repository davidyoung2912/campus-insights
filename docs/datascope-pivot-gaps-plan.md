# DataScope: closing the pivot reporting gaps

Source: `Campus_One_DataScope_Self_Service_Pivot_Reporting.md`. Builds on `datascope-plan.md` (complete, running and passing).

## Status

| Phase | Scope | You run | Status |
| --- | --- | --- | --- |
| P1 | Demonstrable: screen-only gaps | None | Built 23 December 2026; web checks pass |
| P2 | Trust: freshness, export context, exclude filters | `dotnet` | Built 23 December 2026; web checks pass, builds and runs |
| P3 | Reports: description, notes, team sharing, measure catalogue | `dotnet`, SQL | Built 23 December 2026; web checks pass, builds and runs |
| P4 | Data and depth: new figures, column subtotals, numeric filters | `dotnet`, SQL | Built 23 December 2026; web checks pass, builds and runs |
| P5 | Connected: Mycroft link, Winston summary | `dotnet` | Winston summary built 23 December 2026; web checks pass, builds and runs. Mycroft link not built |
| P6 | Scheduled reports: run a saved analysis on a schedule and deliver the file in the app | `dotnet`, SQL | Built 23 December 2026; web checks pass, builds and runs |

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

## P4 design (started 23 December 2026)

| Part | Build | Status |
| --- | --- | --- |
| P4a | Gross potential rent (new, REV-013) on Occupancy; a Lease cancellations dataset (LEA-015, LEA-008). KPI dictionary and fixtures first | Built |
| P4b | A subtotal column for each member of the first column field when there are two; none when columns are cut to the limit | Built |
| P4c | Keep rows by a figure's value (at least, at most) on the first row field; rows left out go into "Other", as with Top, so totals do not change | Built |

- **Gross potential rent:** the month's rentable beds x the property's rate-card rate per bed (weighted by its rentable beds per floor plan) for the academic year of the month. Needs `FINANCE.READ`. A group holding a property-month with no rate card is unavailable, never a partial sum.
- **Cancellations:** its own dataset, as Leases and renewals leaves cancelled leases out. Same rule as LEA-015: only agreements whose 30-day window has passed are in the rate.

### What shipped in P4

As designed, with these choices.

- Gross potential rent applies today's floor plan mix to every month, and is unavailable for a month whose academic year has no rate card for every floor plan. The rate card is derived from the leases, so older months may have none.
- The Lease cancellations dataset counts beds by agreement cancelled, not the pace snapshot's LEA-008, and neither of its figures names a metric, so Dig in does not lead to it: the Leasing page reads by academic year and term, not by date signed.
- Subtotal columns are left out when the columns are cut to 24, and are not drawn in charts.
- Up to 3 figure filters (untuned), on the first row field, against the figure for the whole period. Not offered with a lens, or on datasets that hide small groups. Methods, record drill-through, explain and watches ignore them.

**P4 run list:** `db/01-schema.sql`, then `db/02-verify.sql` (new checks `DsRateCardThisYear`, `DsCancellationsSeeded`); no seed change. Then `dotnet build server/CampusInsights.sln` and `dotnet test server/CampusInsights.sln`. Run on 23 December 2026: it builds and runs.

## Testing P4 by hand

Written from the code and the seed; not yet walked through in a browser. All data is synthetic. Before starting: `db\reset-db.ps1` (**destroys all data** in `CampusInsights`), every `02-verify.sql` check PASS, `dotnet build` and `dotnet test` pass, API and web app running. Sign in as `demo.analyst` (password in `demo-accounts.md`) and open DataScope.

| # | Do | Expect |
| --- | --- | --- |
| 1 | Dataset **Occupancy**. Under Figures, tick **Gross potential rent** | A money figure per property. Its definition is under "What these figures mean" |
| 2 | Press the Gross potential rent figure for one property, then **Show the records** | The month-end rows behind it, with rentable beds and the rent |
| 3 | Set Rows to **Month** only, and From to 1 January 2024 | Months with no rate card show no value, never 0 or a partial total; the total for such a group is blank too |
| 4 | Dataset **Lease cancellations** | Cancellation rate, leases and beds cancelled by property |
| 5 | Add **Still inside the window**, and set Rows to **Month** | Recent months have leases still inside 30 days; they are not in the rate. A month with none past the window has no rate |
| 6 | Dataset **Maintenance work**, Rows **Category**, Columns **Priority** then **Status**, figure **Work orders** | A total column after each priority's status columns. It equals the sum of them |
| 7 | Press **Chart**, then back to the table | The total columns are not drawn |
| 8 | Take Columns out. Under **Keep rows by figure**, choose Work orders, **At least** a number between the smallest and largest row | The other categories become one **Other** row, a note says how many, and the grand total does not move |
| 9 | Press **Export** (CSV) | The notes name the figure filter and how many rows it left out |
| 10 | Press **Save**, open the saved item from a new tab | The figure filter is still applied |
| 11 | Dataset **Resident service requests** | No **Keep rows by figure** section, as small groups are hidden |
| 12 | Sign in as a person without finance access (`demo.pm.e001`), open Occupancy | Gross potential rent is not offered |

For 1 and 2, check one property by hand: its rentable beds at the month end times its rate-card rate weighted by rentable beds per floor plan (section 122 of `kpi-fixtures.md`).

## Recurring reports from DataScope

**DataScope cannot schedule a report.** Nothing produces or delivers an analysis file on a timetable. The Reports area does have weekly, monthly and quarterly schedules, but only for dashboard tables; a DataScope analysis is not one of the things it can export (DS8 decision), and P4 does not change that.

What you can do today:

| Need | How | Limits |
| --- | --- | --- |
| The same question at every regular meeting | Save the analysis, set **Who can open it** so the others can, then **Add to a meeting** and choose a pack (create one at `/me/meetings`, weekly, monthly or quarterly) | The agenda holds a link. Each reader opens it and it runs then, with their own access. Nothing is sent |
| Be told when a figure crosses a limit | **Watch this** on the result (as `demo.regional.east`), then another person switches it on at `/work/automations` (`demo.coo`) | It drafts an action, at most once a property a month, for the latest whole month. It is not a report. It checks hourly, first about 30 seconds after the API starts |
| A file each month | Open the saved analysis and press **Export** | By hand |

For a saved analysis to move forward with time, leave From and To unset before saving (no quick period, no typed date). It then reads the default period up to the current date. Chosen dates stay fixed.

Watch is a poor fit for the cancellation figures: most of the latest whole month is still inside the 30-day window, so the rate there rests on few leases or has no value.

Scheduled DataScope reports came with P6 below: open a saved analysis and press **Schedule**.

## P5: Winston summary (built 23 December 2026)

Only the Winston half of P5 was built. **Open DataScope from a Mycroft signal** is not built.

- "Winston summary" card under a pivot: **Summarise this result**. `POST /datascope/summary` takes the spec, runs it again under the caller's access and returns sentences, filter names, freshness and the period. Nothing is stored; the call is audited.
- `Domain/DataScope/Summary.cs` writes fixed sentences (totals for up to 3 figures, highest and lowest of the first row field, largest difference where compared). This is the answer without a key.
- With a key, `AI.USE`, Winston switched on and budget, `Services/Ai/ResultSummariser.cs` words the same facts in one call with no tools (use case `AI-UC-08`, counted in `ops.AiUsage`). Wording with a number not in the facts, or claiming a cause or outcome, is replaced by the fixed sentences. The check cannot tell a right number set beside the wrong name, so the card says to check the table.
- Limits (3 figures, 15 rows, 900 characters) are untuned.
- Pivot only: methods, stories and the team apps have no summary.

**P5 run list:** no SQL. `dotnet build server/CampusInsights.sln`, then `dotnet test server/CampusInsights.sln`. Run on 23 December 2026: it builds and runs.

**To try:** as `demo.analyst`, open DataScope, set Rows to a field, press **Summarise this result**. Compare the sentences with the table. Change a filter: the old words go.

## Demonstration walkthrough (P5 summary and P6 scheduled reports)

Written from the code; not yet walked through in a browser. All data is synthetic. Passwords are in `demo-accounts.md`.

### Before the demonstration

- API and web app running, on a database that has `db/01-schema.sql` applied. Scheduled and queued files are made by a runner inside the API, so the API must stay running. It looks every 5 seconds.
- A schedule's first run is the next 06:00 in the browser's time zone, so nothing arrives by itself during a meeting. Show a file at once with **Run export** (part C), and use the SQL in part D to show a real scheduled run.
- Winston's own wording needs a model key and Winston switched on. Without them the summary is put together by fixed rules, which is also a fine demonstration.

### A. Summarise a result (`demo.analyst`)

1. Open **DataScope** (Home, or `/datascope`).
2. Set **Dataset** to **Maintenance work**, **Rows** to **Category**, figure **Work orders**. Leave the dates unset, so the report in part B moves forward with time. Below 1024px wide, these are under **Change view**.
3. Below the table, in **Winston summary**, press **Summarise this result**.
4. Point out the total, the highest and lowest category, the period, the filters and the data freshness. Check one number against the table. The last line says whether Winston or fixed rules wrote it.
5. Add a filter, or compare with the year before under **Set against or show as**. The old words disappear. Summarise again; with a comparison it also names the largest difference.

### B. Schedule it (`demo.analyst`)

1. Press **Save**. Name it `Demo work orders`, set **Who can open it** to **Anyone with the link** (needed for recipients in part E), press **Save**.
2. A **Saved: Demo work orders** card appears. Press **Schedule**.
3. Choose **Repeat** (Daily, Weekly, Monthly or Quarterly) and **Format** (CSV, Excel or PDF), then press **Schedule**.
4. The dialog shows **Scheduled. Next run** with the date and time. Close it.

If the dialog asks to "Repeat the same period each time", the analysis has chosen dates. Clear them and save again, or tick the box.

To come back to it later: DataScope, **Saved**, open `Demo work orders`, **Schedule**. **Change schedule** and **Stop schedule** are there.

### C. Get a file straight away

1. Open **Reports and views** (`/me/reports`).
2. Under **My reports**, find `Demo work orders`. It shows its next run.
3. Choose a format and press **Run export**.
4. Under **Recent exports** it goes from Queued to **Ready** within a few seconds. Press **Download**.
5. Open the file. The notes name the saved analysis, when it was last changed, the period, filters, freshness and each figure's formula.

### D. Show a scheduled run

To avoid waiting for 06:00, make the schedule due now. Demonstration database only:

```sql
UPDATE s SET NextRunAtUtc = SYSUTCDATETIME()
FROM app.ReportSchedule s
JOIN app.ReportDefinition r ON r.ReportDefinitionKey = s.ReportDefinitionKey
WHERE r.ReportName = N'Demo work orders' AND s.IsEnabled = 1;
```

Expect one row updated. Within about 10 seconds:

| Where to look | What you see |
| --- | --- |
| Notifications | **Your report is ready**, which opens Reports |
| `/me/reports`, **Recent exports** | A new **Ready** line with **Download** (reload the page if it is not there) |
| DataScope, the saved item, **Schedule** | **Last run: Ready** with **Download**, and the next run moved on |

A finished file is kept for 24 hours. Downloading checks access again and reads the data as it is at that moment.

### E. Optional: deliver to someone else

1. `demo.analyst`: in the schedule dialog (or on the report's row in Reports), open **Share, notes and follow-up**, choose `demo.coo`'s name under **Add a recipient**, press **Ask for this recipient**.
2. `demo.dataadmin`: open `/me/access`, and under **Report recipients waiting for approval** approve it. The person who asked cannot approve it.
3. Run the SQL in part D again.
4. `demo.coo`: **Reports and views**, **Recent exports**, **Download**. The file is read under the COO's own access.
5. `demo.analyst`: **Delivery record** in the same section shows what happened.

If a run makes no file (for example the analysis was changed to **Only me**), the schedule's owner gets **A scheduled report was not produced** with the reason.

## P6: scheduled DataScope reports (built 23 December 2026)

Run a saved analysis on a schedule under its owner's access and deliver the file in the app. Sending stays simulated: nothing leaves the product.

**What the code does today**

- A schedule belongs to a report definition, one per report (`app.ReportSchedule`, `db/01-schema.sql:841`), and a definition names a dashboard and widget (`server/CampusInsights.Api/Domain/ExportRules.cs:121`).
- `ExportJobRunner` queues due schedules (`Services/ExportJobRunner.cs:41`), and gives each approved recipient a job run under the recipient's own access (`:56`).
- A DataScope file is built on request only, under the caller's access (`Services/DataScopeExportService.cs:18`).

**Proposals**

1. A report definition may name a saved analysis instead of a dashboard and widget, so the existing scheduler, jobs, downloads and recipient approval are reused.
2. Weekly, monthly or quarterly, as the existing schedules are. CSV, Excel or PDF.
3. Each run reads the analysis as it stands, under the access of the person the file is for, with scope and small-group suppression applied as on screen.
4. A saved analysis with no chosen dates rolls forward. One with fixed From and To is refused, or confirmed as repeating the same period.
5. A run that cannot happen (analysis removed, no longer shared, permission lost) produces no file and tells the schedule's owner why.

| Part | Build | You run |
| --- | --- | --- |
| P6a | Definition and job for a saved analysis, the run under access, tests | `dotnet`, SQL |
| P6b | "Schedule" on a saved analysis, its state and last run, stop it; recipients | `dotnet` |

**Risks:** a file kept after access is taken away (keep the existing expiry, and check access again on download); a changed analysis silently changing what recipients get (say in the file which saved version was run); a fixed period sent as if new.

**To decide before building**

1. Own schedule only first, or approved recipients too? Proposed: own only in P6a, recipients in P6b.
2. Stories and method views: proposed left out, as export covers the pivot only.
3. Should a scheduled file be available for team-shared analyses the person did not write? Proposed: yes, under their own access.

### What shipped in P6

Both parts together, with the proposed answers to the three questions: a person's own schedule, with recipients through the existing approval; no stories or method views; team-shared and link-shared analyses can be scheduled by anyone who can open them, under their own access.

- A report definition is `{"dashboard":"datascope","widget":"analysis","filters":{"analysisId"}}`. It is an ordinary report: same scheduler, jobs, downloads, recipients and delivery record. No new endpoint.
- `Services/ScheduledAnalysisService.cs` reads the analysis for the person the file is for, on save, on every run and on every download. `SavedRules.ToSpec` turns the kept address into the query.
- Chosen end date: `fixedPeriod: CONFIRMED` in the definition, ticked in the dialog. An analysis changed to chosen dates later makes no file until scheduled again.
- The schedule now keeps a format (`app.ReportSchedule.ExportTypeCode`), for every report; before this every scheduled run made CSV.
- The file says the analysis name and when it was last changed, not a version number. A download runs the analysis again, so it shows it as it is then (as other exports do).
- A run that makes no file sends the report's owner an `EXPORT_FAILED` notice.
- The dialog is `features/reports/ui/ScheduleDialog.tsx`, supplied to DataScope by the app layer.

**P6 run list:** `db/01-schema.sql` (adds one column; no seed or verify change). Then `dotnet build server/CampusInsights.sln` and `dotnet test server/CampusInsights.sln`. Built and run on 23 December 2026. To demonstrate it, see **Demonstration walkthrough** above.

### Testing P6 by hand

Not yet walked through in a browser. Sign in as `demo.analyst`.

| # | Do | Expect |
| --- | --- | --- |
| 1 | In DataScope, arrange a table, **Save**, then **Schedule** | Weekly and CSV offered. After **Schedule**, a next run time |
| 2 | Under Reports and views | A report with the analysis's name; **Run export** gives a file naming the analysis |
| 3 | Back in the dialog | Last run shows Ready, with **Download** |
| 4 | Save one with a From and To date, then **Schedule** | The button waits until the same-period box is ticked |
| 5 | Remove a scheduled analysis, then **Run export** on its report | Failed, and a notice says why |
| 6 | Open a story, or an analysis showing a method | No **Schedule** button |

## Risks

- A quick period read as rolling: label the dates that result.
- Update saved on a shared item changes it for everyone with the link: say so on the button's confirmation.

## Open decisions

1. Should record drill-down need its own permission? Assumed no (unchanged).
2. Team sharing: **by role** (decided 23 December 2026). No list of named people.
