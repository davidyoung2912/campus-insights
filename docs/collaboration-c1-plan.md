# C1: communication hub, one inbox, attention, response targets, cover, live hub

Parent plan: `docs/collaboration-requirements-plan.md` (section 9, row C1; requirements 4.1, 4.2, 4.3, 4.16, 4.17, 8.4). This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| C1a | `comm` schema, `app.Absence`, `app.Mute`, seed 61; pure rules and tests: event catalogue (HUB-01), routing (HUB-03, ATT-01, 03, 04), response targets (RSP-05) | built (C# tests and SQL not run) |
| C1b | Publisher in the writer's transaction (HUB-02, 04, 05, 08); ownership, exception, action and finding writers moved (HUB-06); missed-target escalation | built (not compiled; C# tests not run) |
| C1c | Inbox API: four lanes, row actions, remind, cover, preferences, delivery activity, measures (MYW-01..08, HUB-07) | built (not compiled; C# tests not run) |
| C1d | `/hubs/live` and the change cursor (LIV-01..03) | built (not compiled; C# tests not run) |
| C1e | Screens: inbox, preferences, cover, coverage of targets | built (not checked in a browser; C# catalogue entry not compiled) |
| C1f1 | Cross-app hand-off and Living and Leasing staff inboxes (RSP-08, MYW-09) | built (not compiled; SQL not run; not checked in a browser) |
| C1f2 | Constituent Updates lists (MYW-10) | built (not checked in a browser) |

### C1f split (checkpoint)

- **C1f1 (RSP-08, MYW-09):** table `app.DutyHandoff`. Any staff app sends an item to a duty at one of the sender's properties; it goes to the first person the responsibility map names (refused when nobody is named). States SENT, ACCEPTED, DONE, RETURNED. The sender sees the state and who has it, never the other app's screens. Routes: `/handoffs` (Insights), `/living/team/inbox` and `/leasing/team/inbox`, one service. The two team inboxes reuse `InboxRules` over that audience's own records.
- Only Insights staff can hold a duty (`app.fnDutyCandidates` needs `PORTFOLIO.READ`), so Living and Leasing staff send and follow hand-offs but do not receive them.
- **C1f2 (MYW-10):** an Updates list for each constituent app without one (Family, Crew, Leasing prospect, Connect, Household). Living already has Updates.

## Summary

Every business event is written once, in the same transaction as the change, to `comm.Event`. Pure rules decide who hears, how and why, and `comm.Delivery` records it. `app.AppNotification` stays the bell's table. The inbox is read from the live records, not from messages. Nothing leaves the app: email, text and push are recorded as simulated.

## What the code does today

- Fourteen stores insert `app.AppNotification` directly: `Data/{AccessStore:214, ActionStore:442, CollaborationStore:70/208/262, ExceptionRuleStore:408, FollowThroughStore:87, MycroftFindingReadStore:329, PropertyStructureStore:172, ReportStore:268, ReportCollaborationStore:157, ResponsibilityStore:375, TeamworkStore:108/339}.cs` and `Mycroft/Findings/MycroftFindingStore.cs:170`.
- Exception notices are planned by `Domain/ExceptionNotices.cs`; owners by `Domain/ResponsibilityRules.cs`.
- Channels and outcomes exist for Campus Living in `Domain/NotificationRules.cs` (reused: `NotificationChannels`, `DeliveryOutcomes`, `QuietHours`).
- Live updates: Mycroft only (`Mycroft/Live/MycroftHub.cs`, `LiveRules.cs`, `HintWorker.cs`; client `shared/mycroft/MycroftLive.tsx`).
- Hosted workers already run exception rules (`Services/ExceptionRuleRunner.cs`): the model for the target sweep.

## Proposals

- The inbox channel is `IN_APP`; `LIVE` is a hint only and is not recorded. Slack rows arrive with SL1.
- Attention: `NOW` (act now), `BY_DATE`, `INFO`. Only `NOW` interrupts.
- Response targets (untuned): critical 4 working hours counting every day; high 1 working day; medium 3 working days; low none. A working day is 09:00 to 17:00 UTC (untuned), Monday to Friday.
- A missed target passes to the next person in the candidate order (backup, then one named person at a time); nobody left shows as a gap.
- Cover: while the owner is away, new work routes to the cover person, only if they already see the place, and says so.
- Snooze and mute share `app.Mute` (`KindCode` MUTE or SNOOZE). Kill switches are `comm.Switch`; a switched-off event is recorded as suppressed, and a `NOW` item cannot be switched off in the app channel.
- Quiet hours hold simulated channels only; the app list always receives.

## Risks

- Moving writers can drop or double bell items: one writer at a time, with a gate listing those still direct.
- C0 has not been compiled or run (`collaboration-c0-plan.md`); C1 builds on it, so its errors surface together.

## Open decisions

None. Working hours and time zone are starting values.

## Changed from the plan

- C1b: every notice writer now goes through `Data/CommHub.cs`; `src/gates/commCatalog.test.ts` keeps it the only one. Rule-raised exception notices, follow notices and export notices are published after the change has committed, not inside it (their writers have no transaction with the change).
- A missed response time ends the assignment as `MISSED` and passes it on as `ESCALATED`; with nobody left the owner keeps it and is told once. The sweep runs on the hourly exception-rule timer.
- Cover applies only to events about a property, where the cover person's sight of it can be checked. Mycroft findings are not covered.
- Seed 61 acknowledges the older seeded assignments away from E-001, so the first sweep does not pass on everything.

- Added `comm.Switch` (HUB-08) and `comm.StaffSetting` (quiet hours) to the indicative tables.
- C1c: preferences cover outward channels and quiet hours only; the app list is always on, so there is no app setting to turn off. Email is the one outward channel until SL1.
- Rows are acted on through each record's own endpoint; approvals open their screen rather than being approved from the row. Cycle steps and outside replies are not inbox sources yet (no cycle steps exist before C7).
- "Days blocked by kind" and "approval and decision age" wait for blockers (C3) and decisions; the other measures of 8.4 that need them are not shown.
- No schema change: reminders use `comm.Event` deduplication, snooze and mute use `app.Mute`. A summary on return is what `comm.Delivery` sent to the cover person.
- C1d: the client connects from the staff frame only; constituent frames connect with their Updates lists in C1f (nothing writes their changes yet). The server already accepts them.
- C1d: `GET /me/changes` is open to every audience (`RequireAnyAudience`), the one exception to the product wall; it returns only the caller's rows.
- C1d: hints cover what the hub publishes (a new notice). A row that changes without a notice is picked up on the next normal read.
- C1d: no schema change.

## C1f as built

- Hand-offs go only to Insights staff (only they can hold a duty), so the team apps send and follow them. Nobody named for a team refuses the send rather than leaving an ownerless item.
- The team inbox is a card on the team Home, not a new tab; rows open the app's own page. No snooze or remind there.
- MYW-10 has no server change: each list is made in `features/constituent/domain/updates.ts` from what that app already loads for the person. Family shows tasks (guarantor), Crew jobs, Connect agreements, Household own tasks, Leasing the application or hand-off. Family supporter, delegate, payer and emergency contact, and Leasing supporter, have no list.
- One demonstration hand-off is in seed 61.

## C1e as built

- Work tab: an Inbox section, first and the default (`/work` with `view` or a draft still opens Actions). Four lanes and Snoozed; row actions call each record's own endpoint.
- `/me/notices` "Notices and cover": outward choices, quiet hours, mutes, cover and what went to cover.
- Action and exception screens: who was told (HUB-07) and mute.
- "Coverage of targets" is read as the 8.4 measures (owned share, acknowledged within target): a card on Responsibilities for `RESPONSIBILITY.MANAGE`.
- Framework-free rules in `features/work/logic/inbox.ts` and `noticeSettings.ts`, tested. No server change.
- Changed: "Hand off" from a row opens the record, where the list of people for that property is.
- Not on screen: the daily and Monday summaries (`/me/inbox/summary`, MYW-07). Bulk action is "Mark all read" only (MYW-08).
