# C6: incident command and resident notices

Parent plan: `docs/collaboration-requirements-plan.md` (section 9, row C6; requirements 4.20 INC and 4.21 RES; SLK-055; section 6.5 events). This file is the checkpoint: a fresh session can resume from it.

| Part | Scope | Status |
|---|---|---|
| C6a | Schema (`app.Incident` and children, columns on `app.ResidentBroadcast`), pure rules and tests, events, data classification | written (not compiled, SQL not run) |
| C6b | Incidents: declare, roles and hand-over, situation reports, task board, log, "reachable and safe", conversation, sweep (INC-01..05) | written (not compiled) |
| C6c | Status line and after-action review (INC-06, 07) | written (not compiled) |
| C6d | Resident and family notices (RES-01..05) | server written (not compiled); the reply link is part of C6g |
| C6e | Temporary Slack incident channel (simulated) and cards | written (not compiled) |
| C6f | OpenAPI, API reference, generated types | built; api:check and api:gen:check pass |
| C6g | Screens | built; test, lint, tsc and build pass; not seen in a browser |
| C6h | Seed 92, Winston pages, About labels, code map, `db:gen`, `db:check` | built; `db:check` passes (seed 92 not run) |

## Summary

Someone declares a storm, leak or outage once. Named people hold the four roles, a playbook gives the first tasks, situation reports are asked for on a rhythm and everything is logged. Residents read one approved status line and approved notices in Campus Living. The app is not an alarm system and says so on screen.

## What the code does today

- Announcements, one composer with approval: `app.Announcement` (`db/01-schema.sql:4995`), `Data/AnnouncementStore.cs`.
- Resident sends from fixed templates to unit, building, lease phase or property, second person above a threshold: `app.ResidentBroadcast` (`db/01-schema.sql:2882`), `Domain/ResidentCommsRules.cs`, `Data/ResidentCommsStore.cs`.
- Family property notices: `app.FamilyPropertyNotice` (`db/01-schema.sql:2270`).
- Weather and emergency history is a read-only review (`dw.FactEmergencyEvent`, `db/01-schema.sql:5374`), not a live incident.
- Events through `Data/CommHub.cs` and `Domain/CommCatalog.cs`; Slack routing `Domain/SlackRules.cs`, `Data/SlackPlanner.cs`, seam `Services/Slack/ISlackApi.cs` (no channel create or archive yet).
- Conversations: `comm.Thread`, `Domain/ThreadRules.cs`.

## Proposals

- **Who:** a new permission `INCIDENT.MANAGE` (COO, regional, property manager, facilities roles) declares, at properties the person can reach. All staff with an affected property can read the incident, add to its conversation and answer the check.
- **Types** storm, flood, fire, heat, winter, power, water leak, utility outage, other. **Severity** critical, serious, minor; it sets the report rhythm.
- **Roles** lead, operations, communications, records, filled from the responsibility map with the declarer as the fallback. A hand-over is offered and accepted; until then the holder stays.
- **Playbooks** are pure C#: a short task list per type. Tasks can be added. The log is append only and written by every change.
- **States**: open, stood down (status line removed, review due), closed (review recorded).
- **Reachable and safe** is one tap. No location, no reason, no history per person beyond this incident.
- **Status line**: communications writes a plain line of at most 160 characters; a different person approves it before residents see it. Staff see their own line at once.
- **Resident notices** are their own table (`app.ResidentNotice`) using the audience rules and delivery of `app.ResidentBroadcast`: templates for entry, outage, move-in, deposit, renewal and incident, each with required parts the server composes into the text. Every composed notice needs a second person. Channels other than in-app say "recorded, not sent".
- **Family**: nothing by default. A notice for a whole property may be copied to the family property notices, which keep their relationship rules. Notices for a unit, building or phase are never copied.
- **Replies** (RES-05): a notice links to the request form with its topic filled in.
- **Slack**: one temporary channel per incident, created and archived through the seam, never the only route (the bell always has it). Cards carry type, severity, property and reference only.
- INC-07's playbook change is recorded as text; playbooks are code.

## Phases

The parts in the table, back to back; then stop for the database scripts, `dotnet` and a look at the screens.

## Risks

- Mistaken for an emergency system: a standing line on every incident screen and the declare form.
- Staff-typed text reaching residents: templates, length limits, second person.
- C0 onward has not all been run against a database.

## Open decisions

None blocking. To confirm later: whether family should need their own consent topic for incident notices (today only property-wide copies are possible).

## Starting values (untuned)

Situation report every 2 hours (critical), 4 hours (serious), 24 hours (minor); title 80; status line 160; report field 400; log entry 300; review field 600; notice part 120, at most 400 composed.

## Changed from the plan

- Resident notices are `app.ResidentNotice`, not new columns on `app.ResidentBroadcast`.
- A notice links to the repair report form; it does not fill in a topic, because a notice type does not map to one repair category.
- Family copies only come from whole-property notices, into the family property notices.
- The Living team reads the incident list, status lines and the check; it has no incident detail page or conversation.
- Staff status lines show on Home and The day, not on place pages. Crew, Connect and Leasing show none.
- A role hand-over is logged and notified; there is no reminder for one left unaccepted.
- Incidents are not linked to the V3e emergency history (read only in `dw`).
- The playbook change from a review is recorded text; playbooks are code.
- Situation reports have no separate Slack wording: only declared, report late, resident safety and stood down make cards.
