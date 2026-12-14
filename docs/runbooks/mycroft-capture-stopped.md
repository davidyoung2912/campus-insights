# Mycroft capture stopped or behind (Mycroft)

**You know:** the Mycroft page says capture is stopped, paused, has a gap or a growing lag, or a monitor says "capture lag". New changes are made but Mycroft does not notice them.

**Check**
1. Mycroft, Overview: the capture badge and agent state. "Simulated capture" is the demonstration; "SQL Server CDC (unverified)" has never run against a live instance.
2. Mycroft, Configuration: is the Capture stage paused? A paused stage shows "Paused" and says so at the top of the page.
3. Mycroft, Overview, Sources: each source's last position and status. A source marked GAP lost changes after its checkpoint (for example, retention ended while capture was off).
4. Mycroft, Events, "Set aside for review": changes that did not match the registry are kept there.

**Do:** resume a paused stage on Configuration, or resume the simulated agent on the Mycroft page. For a GAP, run Re-baseline (type REBASELINE): conditions already present are kept as "There at go-live" and nobody is told. If the capture objects are missing, run `db/mycroft-capture-sim.sql` (owner, by hand).

**Confirm:** the lag falls, the next change appears under Events within a few seconds, and the audit trail (Activity, kind Administrator) shows who resumed or re-baselined.

**Practice:** on a demonstration database, pause Capture on Configuration, change a work order's status, wait a minute, resume, and watch the event arrive.
