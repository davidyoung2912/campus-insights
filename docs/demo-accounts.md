# Demo accounts

Every account is fictional and exists only in the seeded demonstration database (`db/seed/01-synthetic-seed.sql`). They all share one demo password. This is a public, intentionally weak credential for a demonstration over synthetic data; it must never be reused anywhere real.

- Demo password: `CampusInsights-Demo-2026`
- Sign in with the user name or the email address (`<user name>@campusinsights.local`).

| User name | Persona (role code) |
| --- | --- |
| `demo.ceo` | Executive |
| `demo.coo` | COO |
| `demo.cfo` | Finance |
| `demo.asset.east` | Asset manager, East region |
| `demo.regional.east` | Regional manager, East region |
| `demo.pm.e001` | Property manager, Harborstone (E-001) |
| `demo.leasing` | Leasing manager |
| `demo.analyst` | Business analyst |
| `demo.marketing` | Marketing |
| `demo.partner` | University partnership |
| `demo.facilities` | Facilities |
| `demo.procurement` | Procurement |
| `demo.development` | Development |
| `demo.investor` | Investor reporting |
| `demo.dataadmin` | Data administrator |
| `demo.legal` | Legal and risk |

## Responsibility and exception owners (seed `60-responsibility.sql`)

Same password: `demo.pm.<code>` for every property after E-001 (`e002` to `w004`), `demo.regional.{central,south,west}`, `demo.asset.{central,south,west}`, `demo.facilities.{east,central,south,west}`.

## Campus Living residents

Six fictional residents, one in each lease phase, share the same password. They are in the separate `RESIDENT` access domain: they sign in on the Campus Living page and can reach only Campus Living, and the staff accounts above cannot. Their lease dates move with today, so each stays in its phase.

| User name | Resident | Lease phase |
| --- | --- | --- |
| `demo.living.prearrival` | Maya | Pre-Arrival |
| `demo.living.movein` | Jordan | Move-In |
| `demo.living.daily` | Priya | Daily Routine |
| `demo.living.community` | Mateo | Community |
| `demo.living.renewal` | Chloe | Renewal |
| `demo.living.moveout` | Sam | Move-Out |

## Campus apps (Family, Crew, Leasing, Connect)

Fictional accounts, one relationship each, share the same password (`db/seed/15-constituents.sql` and the later persona seeds). Each is in its own access domain, signs in on its own app's page and reaches only that app. Campus Leasing's visitor needs no account.

| User name | App | Relationship |
| --- | --- | --- |
| `demo.family.guarantor` | Campus Family | Guarantor |
| `demo.family.payer` | Campus Family | Authorized payer |
| `demo.family.emergency` | Campus Family | Emergency contact |
| `demo.family.supporter` | Campus Family | Family supporter (`db/seed/54-family-personas.sql`) |
| `demo.family.delegate` | Campus Family | Move-in delegate (`db/seed/54-family-personas.sql`) |
| `demo.crew.admin` | Campus Crew | Vendor administrator |
| `demo.crew.dispatcher` | Campus Crew | Dispatcher |
| `demo.crew.technician` | Campus Crew | Field technician |
| `demo.leasing.verified` | Campus Leasing | Verified prospect |
| `demo.leasing.applicant` | Campus Leasing | Applicant |
| `demo.leasing.coapplicant` | Campus Leasing | Co-applicant |
| `demo.leasing.supporter` | Campus Leasing | Family supporter |
| `demo.leasing.consultant` | Campus Leasing | Leasing consultant (two properties) |
| `demo.leasing.tours` | Campus Leasing | Tour coordinator (one property) |
| `demo.leasing.manager` | Campus Leasing | Leasing manager (four properties) |
| `demo.leasing.marketing` | Campus Leasing | Marketing manager (East region) |
| `demo.leasing.reviewer` | Campus Leasing | Second marketing manager: approves and publishes (East region) |
| `demo.living.roommate` | Campus Living | Roommate (Maya's home) |
| `demo.living.assistant` | Campus Living | Community assistant (one property) |
| `demo.living.manager` | Campus Living | Community manager (four properties) |
| `demo.living.desk` | Campus Living | Front desk coordinator (one property) |
| `demo.connect.director` | Campus Connect | Housing director |
| `demo.connect.facilities` | Campus Connect | Facilities representative |

The hash in the seed is PBKDF2-HMAC-SHA512 with 600,000 iterations in the API's `pbkdf2$iterations$salt$hash` format; a unit test checks that it verifies against this password.
