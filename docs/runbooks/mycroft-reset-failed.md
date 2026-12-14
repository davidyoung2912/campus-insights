# A demonstration reset failed (Mycroft)

**You know:** the reset page names a failed step, or the app answers "being rebuilt" (503) long after a reset started.

**Check**
1. The failed step and its message are on Mycroft, Simulator, "Reset the demonstration". A restarted API forgets a failed reset, so note it first.
2. Is this the demonstration database? A reset is refused unless the database is named CampusInsights or carries the CampusInsightsDatabase mark, and only runs when `Demo:ResetEnabled` is true.
3. Did SQL Server run out of rights (DROP, CREATE) or stop? The in-app reset runs the same scripts as `db/reset-db.ps1`.

**Do:** run `db/reset-db.ps1` by hand; it prints each step with its time and is the way back. Once the schema and seed are in, restart the API so the maintenance answer ends. A failed reset on a database that holds anything but synthetic data is a data incident: follow `data-scope-or-export-incident.md`.

**Confirm:** `GET /demo/status` says IDLE, sign-in works, and Mycroft shows workers running with no findings (they are raised again by the first scan, as a fresh baseline).

**Practice:** the failure drill under "Run this (M7)" in `docs/mycroft-plan.md`, on a disposable database only.
