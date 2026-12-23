# DataScope demonstration (about eight minutes)

All data is fictional and synthetic. Say so at the start. Nothing here describes a real company.

This script is written from the code and the seed. It has not been walked through in a browser or against a reset database, so rehearse it once and correct anything that reads differently on screen.

## Before you start

1. Reset the database: `./db/reset-db.ps1`. **The reset destroys all data in the `CampusInsights` database.** Every check from `02-verify.sql` must say PASS.
2. Start the API and the app. Accounts and the password are in `docs/demo-accounts.md`.
3. Sign in as `demo.analyst` (Analyst has operating results, leasing and maintenance, and may publish). Keep a second browser profile for `demo.regional.south`.
4. No model key is needed. "Ask in words" reads questions with fixed rules.

## Steps

| # | Do | What to say |
| --- | --- | --- |
| 1 | Open DataScope from Home quick tasks. Press **Questions**, then **Why did operating expense differ from budget?** | It opens on a question and an answer. Every figure is computed on the server, under this person's access. |
| 2 | The explanation is open. Read the property field, then **Step in** on Lakeside Exchange (S-003). Point at the **Ties out** line under the dates, if shown. | It says where a change is concentrated, never why. Ties out compares the total with the Finance page. |
| 3 | Press **Explain this number** again. **Step in** on the utilities category, then set Rows to Month (add Month from Fields, remove Account if it is there). | Utilities leads, and the step starts in June 2026. |
| 4 | Press **Chart**. Choose a view that shows months side by side. | Only the views that read honestly for this data are offered. |
| 5 | Type `Work orders by vendor since June` in **Ask in words** and press **Ask**. | The reading is shown as chips. Back undoes it. |
| 6 | Press **Questions**, then **Which vendor is slow, and on which trade?** Then in Fields, **Property**, **Filter**, and tick Northgate (C-002) and Copperfield House (S-004). | Cedarline Plumbing Partners is slow on plumbing at these two properties and not elsewhere. Neither vendor nor trade alone shows it. |
| 7 | Press the figure for Cedarline under plumbing. Read the **X-ray**, then **Show the records**. | The formula, the parts, the dates, and the work orders behind the figure. |
| 8 | Press **Trail**, then **Make a story**. Keep three steps, give each a caption, **Save the story**, then **Present the story**. | Each step runs again as the presenter. A story holds the arrangement, never figures. |
| 9 | Press **Start over**, choose **Which vendor is slow, and on which trade?**, press **Save**, set **Who can open it** to **Anyone with the link**. Copy the address and open it as `demo.regional.south`. | Same analysis, their properties. Sharing a link gives no access. |

## If there is time

| Show | Where |
| --- | --- |
| A turn-time average hiding slow turns | **Questions**, **Is the average hiding slow turns?** |
| A weaker renewal cohort | **Questions**, **Whose renewals have slipped?** |
| What-if | **Dataset** Leasing funnel, **Method** What if. Labelled hypothetical; nothing is saved. |
| A team's own data | Sign in to Campus Leasing as `demo.leasing.manager`, then **Explore your data** on Home. |

## The planted stories

See `db/seed/126-datascope-stories.sql`. Utilities at S-003 from June comes from the base seed.
