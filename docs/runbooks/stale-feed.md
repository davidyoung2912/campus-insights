# Stale, partial or unavailable data (SCN-010)

**You know:** a dashboard banner says STALE, PARTIAL or UNAVAILABLE. Me, Data health lists every dataset with its status, last refresh, rows and a plain-words meaning.

**Check**
1. Data health, Datasets: which dataset, and the last run's note.
2. Refresh history: did the last run fail or reject rows? Data quality rules: which rule failed and how many records.
3. Metric certification: does the metric's recorded certification still agree with the code?

**Do:** fix the source feed or load, then re-run the load. Until it is recovered, tell dashboard users the figures are as of the last good load: the label already says so; do not edit the number. In the demonstration, **Recover** on Data health records a successful reload (synthetic data only, audited).

**Confirm:** the dataset shows Current, the dashboards' banners clear, and the audit log has a `DATA_FEED_RECOVERED` event.

**Practice:** `docs/demo-script.md` and the Phase 15a notes in `docs/phase-13-15-plan.md` walk through starting and recovering a stale feed.
