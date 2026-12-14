# Mycroft events or checks backing up (Mycroft)

**You know:** Events stay "Waiting", checks are queued but not run, findings are late, or a worker says "Stalled" on the Mycroft page.

**Check**
1. Mycroft, Overview: each worker's heartbeat age and last error. A worker that has not reported for several intervals is stalled; the last error says why.
2. Mycroft, Configuration: is the Planner or Evaluator paused?
3. Mycroft, Events: how many are waiting, and the status of the newest. FAILED and POISON events have a Replay button.
4. Mycroft, Delivery: is anything waiting to be delivered, and how old is it?

**Do:** resume any paused stage. For a failed or poisoned event, read why (Events, the last error in Activity), fix the cause, then Replay it. Replay puts it back for another pass and re-plans the checks it can change; it sends no notification itself (a notification is written only for a person newly added to a finding's audience). If a worker keeps failing, restart the API: leases expire after 30 seconds and another instance takes the work.

**Confirm:** the waiting count falls to zero, workers report within their interval, and the audit trail shows EVENT_REPLAYED for each replay.

**Practice:** pause the Evaluator, run a Simulator scenario, watch the queue build, then resume.
