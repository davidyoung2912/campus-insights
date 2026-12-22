# Runbook: Campus Leasing

For the visitor, prospect, applicant, supporter and leasing team pages. Synthetic demonstration; the steps are what to do here and the shape of what a real support model would need. No owner or on-call rota is assigned. Switching the app off, wrong-person exposure and general outages are in [campus-apps.md](campus-apps.md).

## 1. Symptoms and first checks

| Symptom | First checks | Next step |
| --- | --- | --- |
| A team page says it is not allowed | The role's permissions: `LEASINGTEAM.USE` (seed 39) plus one of `.LEADS` (44), `.TOURS` (45), `.MANAGE` (46), `.MARKETING` (47) | Run the missing seed; sign in again so the token carries the permission |
| A team page is empty | The account's property grants (seed 39), then whether seeds 26, 28, 40 and 44 to 47 ran | Run the missing seed; never widen a grant to fill a page |
| Applicant sees only the property and reference | The identity check is not VERIFIED, by design | Report the simulated identity result on the applicant's identity page |
| Application cannot be sent | A co-applicant is invited or unfinished, or the fee is unpaid | The applicant removes the co-applicant or waits; the fee is a simulated payment |
| Invitation link will not work | Expired, revoked or already accepted | The applicant removes the person and invites them again |
| Supporter sees nothing shared | The share names a different email address, has expired or was revoked | The prospect creates a new share to the supporter's account address |
| Self-guided credential not issued | An eligibility check fails | Fix the named check, or give a staffed tour. The credential opens no door |
| Words, a page or a pack cannot be approved | The person signed in wrote it | Sign in as `demo.leasing.reviewer`, the second person |
| Public pages show the wrong words | A marketing version was published; earlier versions are kept | Publish a corrected version with the second person |
| A public lead or tour is refused | Daily cap per email, or the bot check time token | Wait; a repeat lead gets the same words by design |
| Many "Too many requests" | Sign-in and public write limit (10 a minute per address), public browse (120), overall (300 per user) | Expected under load; raise the `RateLimit` settings only on your own machine |

## 2. Data a person asks to have removed

A verified prospect uses Delete my saved details. It does not remove public leads, tour bookings or an application; a real service would need a retention rule for those, and none is defined here.

## 3. Nothing is sent

Messages, reminders, sends, payments, signatures, identity checks and entry events are records only. If someone says they received a real message from this system, treat it as an incident (`data-scope-or-export-incident.md`) and check where it came from: the leasing code has no sender.

## 4. Load

`npm run load:test -- --profile leasing` (needs `LOAD_TEST_PASSWORD`) reads each persona's routes as that persona. Raise `RateLimit__RequestsPerMinute` and `RateLimit__PublicBrowsePerMinute` for the run, or most requests show as throttled. Not yet run.

## 5. Not drilled

None of these steps has been exercised by the owner yet.
