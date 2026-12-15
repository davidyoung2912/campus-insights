# Runbook: Campus Family, Crew, Leasing and Connect

Applies to the four outside-audience apps (ecosystem plan). Synthetic demonstration; the steps are what to do in the demonstration and the shape of what a real support model would need. Owners are in `docs/ecosystem-owners.md`.

## 1. Switch an app off, or back on

1. Sign in as the platform administrator. Open Mycroft, Configuration, Campus apps.
2. Choose Switch off (or Switch on) beside the app. A warning banner shows while any app is off.
3. Check: the app's people get "This app is switched off for now" within a few seconds; Campus Insights staff still work; the audit trail shows the change.
4. Nothing is deleted. Switching on restores the app as it was.

## 2. Symptoms and first checks

| Symptom | First checks | Next step |
| --- | --- | --- |
| Everyone in one app sees "switched off" | Configuration, Campus apps (and `Apps:<App>:Enabled` in the server configuration) | Switch on if unintended |
| One person cannot sign in or sees no pages | Access screen: their domain, relationship, invitation state, grant end dates | Re-offer the invitation or fix the grant; family and partner accounts are never given staff roles |
| Family invitation link will not work | Invitation expired or revoked (Access, Family invitations) | Revoke and offer a new one |
| Crew worker sees no jobs | Company or worker suspended, or a document end date passed (Campus Crew directory) | Clear the block or ask the vendor to renew; do not reassign a job with a visit started |
| Leasing page empty or "unknown" beds | Availability freshness (LPF-007), the property's occupancy snapshot | Treat as stale data (see `stale-feed.md`); unknown is never shown as 0 |
| Leasing lead form refused | Daily cap per email, bot check time token | Ask the person to wait; a repeat lead gets the same words by design |
| Connect partner sees too little | Small-number suppression (by design); agreement entitlement and end date | Check the agreement's data products before changing anything |
| Wrong data seen across audiences | Treat as an incident: switch the app off, then follow `data-scope-or-export-incident.md` | Preserve the audit events |

## 3. Wrong-person or wrong-agreement exposure

1. Switch the app off (section 1).
2. Follow `data-scope-or-export-incident.md`; the audit records show who read what by code, never content.
3. Revoke the grant or relationship involved; run the periodic access review (Access screen).
4. Switch the app on only after the owner role confirms the cause is fixed.

## 4. Data problems behind the apps

The apps read the same warehouse and `app.*` tables as Insights. API down, SQL down, stale feeds and backups use `api-unavailable.md`, `sql-unavailable.md`, `stale-feed.md` and `backup-restore.md`.

## 5. Not drilled

None of these steps has been exercised by the owner yet; the first drill should switch each app off and on once and record the result here.
