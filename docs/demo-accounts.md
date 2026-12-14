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

The hash in the seed is PBKDF2-HMAC-SHA512 with 600,000 iterations in the API's `pbkdf2$iterations$salt$hash` format; a unit test checks that it verifies against this password.
