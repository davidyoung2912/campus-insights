# Runbook: Campus Living

For the resident app. Synthetic demonstration; the steps are what to do here and the shape of what a real support model would need. No owner or on-call rota is assigned.

## 1. Symptoms and first checks

| Symptom | First checks | Next step |
| --- | --- | --- |
| A resident cannot sign in, or is told the account belongs to the other app | The sign-in page they used (`/living/sign-in`), the account's domain (`RESIDENT`), seed `09-living.sql` | Send them to the right sign-in; never give a resident a staff role |
| Home says it could not load | API health (`api-unavailable.md`), then `app.ResidentProfile` for the account | Restore the API or re-run the seed on a test database |
| Wrong tabs for the date | The lease dates on Me; the lease phase is worked out on the server from them and the milestones | Demonstration residents: Move to the next phase, or re-run seed 09 |
| A page is empty | Whether the seed for that area ran (`db/reset-manifest.json` lists them in order) | Run the missing seed |
| "Download my data" fails | The API log by correlation id | The download is read-only; retrying is safe |
| A resident says they see someone else's data | Treat as an incident | Follow `data-scope-or-export-incident.md`; preserve audit events |

## 2. Switching it off

There is no per-app switch for Campus Living. To take it offline, deactivate the resident accounts or revoke `LIVING.USE` from the `RESIDENT` role; Campus Insights is unaffected.

## 3. Board posts

Staff moderation is not built. A post stays pending until approved, two reports hold it, and only a demonstration control approves. To remove a post, hold or delete the row in `app.BoardPost` on the database.

## 4. Load

`npm run load:test -- --profile living` (needs `LOAD_TEST_PASSWORD`) reads the resident endpoints. Not yet run.

## 5. Not drilled

None of these steps has been exercised by the owner yet.
