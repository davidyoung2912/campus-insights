# Campus apps: owners, escalation and success measures

For Campus Family, Crew, Leasing and Connect (ecosystem plan CE5; Appendix C items 11 and 15). Everything here is a synthetic demonstration: the roles are demonstration roles, no real person or company is named, and the success measures are **proposed starting points, untuned and not approved**. Replace the roles with named people before any real use.

## Owners and escalation

| App | Product owner (role) | Day-to-day support | Escalates to | Switch |
| --- | --- | --- | --- | --- |
| Campus Family | Resident experience lead | Property team, then the platform administrator for invitations and access (`ADMIN.ACCESS`) | Resident experience lead, then platform administrator | `apps.family.enabled` |
| Campus Crew | Facilities operations lead | Property maintenance manager; vendor status by the platform administrator | Facilities operations lead | `apps.crew.enabled` |
| Campus Leasing | Leasing operations lead | Property leasing team (`LEASING.MANAGE`) | Leasing operations lead | `apps.leasing.enabled` |
| Campus Connect | University partnerships lead | Partnership manager (`PARTNER.READ` and an agreement grant) | University partnerships lead, then legal reviewer | `apps.connect.enabled` |

A person who cannot be helped inside an app is handed to a human, never to an automated answer (plan rule 2.7). The platform administrator holds every switch.

## The per-app switch

- Where: Mycroft, Configuration, **Campus apps** (`ADMIN.DATA` to see, `MYCROFT.ADMIN` to change). Each change is audited.
- What it does: the app's own signed-in audience gets a 503 with a plain message from `PermissionFilter`; Campus Leasing's anonymous public routes get the same from `AppSwitchMiddleware`. Staff in Campus Insights are never affected, so an administrator can still read the data and switch it back on. Nothing is deleted or rewritten.
- Server configuration: `Apps:Family:Enabled`, `Apps:Crew:Enabled`, `Apps:Leasing:Enabled`, `Apps:Connect:Enabled` (default on). An administrator's change wins; removing it returns to the configured value. An unreadable value leaves the app on, and so does a failing settings table (the last known values stay).
- Not covered: a page already loaded in a browser keeps its last data until its next call; the install manifest and the About pages stay reachable because they hold no data.

## Success measures (proposed, untuned)

| App | Measure | Source today |
| --- | --- | --- |
| Family | Share of invitations activated; guarantor tasks done before their due date | `app.Invitation`, `app.FamilyTask` |
| Crew | First-time fix, SLA and rework share (CRW-001..007) | Campus Crew performance |
| Leasing | Lead response within 24 hours, lead to tour, lead to application (LPF-001..008) | Prospect funnel |
| Connect | Packages approved on time; obligations complete with evidence (P3-001) | Connect packages and obligations |

Approving these, and the targets, is a decision for the owner roles above. Until then Appendix C item 15 is **part**, not yes.
