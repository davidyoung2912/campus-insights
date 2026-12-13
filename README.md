# Campus Insights

Operating intelligence for student housing: leasing, occupancy, finance and operations for 16 role-based personas, built on one certified set of KPIs. A mobile-first, installable web app (PWA) over a C# API and a SQL Server database.

> **Demonstration data only.** Every property, university, person and figure in this product is fictional (a made-up operator called Northstar Student Living). The product is standalone and is not connected to any real company's systems or data. The sign-in is a demonstration sign-in.

## Status

Phase 0 (scaffold, decisions, document scrub) is done. The API and database arrive in the phases listed in [`docs/implementation-plan.md`](docs/implementation-plan.md), which is the build order.

## Stack

- Front end: Vite, React, TypeScript, plain CSS, Oxlint, Vitest (the same approach as the sibling `princess` project).
- Back end (from Phase 2a): ASP.NET Core 9, Dapper, JWT bearer auth, in `server/`.
- Data (from Phase 1): SQL Server 2022, database `CampusInsights`, scripts in `db/`.

## Run the front end

Needs Node.js 22 or newer.

```
npm ci
npm run dev          # dev server
npm run lint
npx tsc -b
npm run test
npm run build
npm run bundle:check # after a build
```

On Windows, `run_ui.bat` copies the UI to `C:\dev\campus-insights-ui` and starts the dev server there.

Copy `.env.example` to `.env.local` for local settings. Secrets never go in git.

## Where things are

| Path | What |
| --- | --- |
| `docs/implementation-plan.md` | Phased plan, decisions and exit gates |
| `docs/adr/` | Architecture decision records |
| `docs/00_README_...` to `03_...` | Business information model, KPI dictionary, synthetic enterprise and scenarios |
| `docs/CampusInsights_*` | Requirements, architecture, API guide, OpenAPI contract, wireframes, SQL scripts |
| `docs/implementation/PNG/` | Persona wireframe images |
| `src/` | The PWA (`app`, `features`, `shared`, `domain`, `gates`) |
| `CLAUDE.md` | Working rules for Claude Code |
