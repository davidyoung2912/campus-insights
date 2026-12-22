# Production readiness review (technical architecture section 23)

Date: 2026-12-07. Scope: the Campus Insights demonstration over entirely synthetic data. **It is not production-ready for a real organisation**, and section 23.3 says why: most of its gates need real systems, owners and approvals that a synthetic demonstration does not have. This review records, gate by gate, what the repository can show and what remains open. Statuses: MET (evidence in the repo), PARTLY, OPEN (needs a decision or work outside the repo), N/A (no real counterpart).

Honest caveat: no C# in this branch has been compiled or tested by me; the owner runs `dotnet build` and `dotnet test`. "MET" for back-end items means the code and tests exist, not that they have been seen to pass.

## 23.1 Ready for initial repository implementation

| Gate | Status | Evidence |
|---|---|---|
| Requirements baselines version-controlled | MET | `docs/` |
| Canonical synthetic enterprise agreed | MET | `docs/03_...`, seed |
| BIGINT keys plus GUID PublicId | MET | ADR 002, `check-schema.mjs` |
| API never exposes numeric keys | MET | `IdentifierExposureTests.cs`, `src/gates/identifiers.test.ts` |
| Development identity chosen, production IdP configurable | PARTLY | ADR 003: in-API sign-in. A production IdP is OPEN |
| Schema boundary and migration approach | MET | ADR 010, re-runnable `01-schema.sql` |
| First vertical slice and fixtures | MET | `docs/kpi-fixtures.md` |
| Repo/CI, environments, secrets | MET | `.github/workflows/ci.yml`, user-secrets, `secrets:check`, gitleaks |

## 23.2 Ready for first integrated vertical slice

| Gate | Status | Evidence |
|---|---|---|
| Migrations create tables with correct types/constraints | MET | `db/01-schema.sql`, `02-verify.sql` (run by owner) |
| Repeatable synthetic data with stable GUIDs | MET | `db/seed/` |
| Occupancy and pace pass fixtures | MET (owner runs) | `db/fixtures/*.sql`, `*Tests.cs` |
| Auth with server-side scope policy | PARTLY | JWT bearer, scoped SQL; spec says OIDC, ADR 003 records the decision to use in-API sign-in |
| Public identifiers are GUIDs | MET | gates above |
| Integration tests show access and denial | MET (owner runs) | `*ApiTests.cs`, scope tests |
| PWA at desktop/tablet/phone | MET (by construction) | not browser-tested by rule; accessibility audit lists manual passes still needed |
| Stale/partial/failed states visible | MET | freshness path, Data health screen (Phase 15a) |
| No internal IDs in browser or exports | MET | gates, `CsvWriter` tests |

## 23.3 Ready for production architecture review

| Gate | Status | Notes |
|---|---|---|
| Real source system and data owner matrix | N/A | synthetic only |
| Real accounting, KPI and business definitions approved | OPEN | definitions in the KPI dictionary are assumptions; starting values are named constants flagged untuned |
| Security/privacy/retention classifications approved | PARTLY | `docs/data-classification.md` drafted, not approved |
| Identity/SSO, hosting, networking, DR, support model | OPEN | needs a platform decision |
| Lineage/reconciliation and data quality controls | PARTLY | quality rules, finance bridge reconciliation, Data health. Real-source reconciliation is OPEN |
| Performance tests at realistic enterprise volumes | PARTLY | `scripts/load-test.mjs` (p50/p95/p99 against the 2 s p95 budget) exists; it has not been run by me and the synthetic database is 11,000 beds. A realistic-volume run is OPEN |
| Threat model, penetration review, incident response plan | PARTLY | secure-by-default auth, rate limits, headers, secret and dependency scans, `docs/runbooks/data-scope-or-export-incident.md`. No formal threat model or penetration test |
| Accessibility validation | PARTLY | `docs/accessibility-audit.md`: automated checks pass, manual passes OPEN |
| Forecast and AI governance approved | PARTLY | tools-only AI with a prohibitions test, budgets, labelling, evaluation set (`docs/ai-evaluation.md`), forecast review and publish by a second person. No formal approval |
| Runbooks, monitoring, backups, restore tests, release process | PARTLY | `docs/runbooks/`, `db/backup-restore-drill.ps1` (owner runs), request metrics. Alert routing and monitoring services are OPEN |

## What to do next, in order

1. Run `dotnet build` and `dotnet test`; fix compiler findings (the Anthropic SDK calls are the likeliest).
2. Reset the database and run the fixtures; run the backup and restore drill once.
3. Run the load test against the reset database; record the numbers here.
4. Do the manual accessibility passes.
5. Decide identity, hosting and retention; only then is a real-data review meaningful.

## Mycroft (added 2026-12-14, after M8)

Not production ready; this is a review of the slice, not of real data. Nothing in M1 to M8 has been compiled by Claude: the owner runs `dotnet build`, `dotnet test` and the database steps.

| Gate | Status | Evidence |
|---|---|---|
| Change capture | PARTLY | The simulated capture (`cdcsim`) is the demonstration's; `SqlServerCdcProvider` has never run against a live CDC instance (plan M15) |
| Capture columns are an allow-list with no free text or personal data | MET | `seed/13-mycroft.sql`, `src/gates/mycroftCapture.test.ts` |
| Workers are idempotent, leased and report heartbeats | MET (owner runs) | `MycroftCaptureTests`, `MycroftEngineTests`; heartbeat on Mycroft, Overview |
| A finding reaches only people in its audience, inside their scope | MET (owner runs) | `MycroftFindingApiTests`; scope joined in SQL |
| Hints carry no data and a missed hint loses nothing | MET (owner runs) | `MycroftLiveTests`; change cursor |
| Administrator can see how Mycroft and Winston are configured and what Mycroft did | MET (owner runs) | Mycroft tab (Configuration, Delivery, Activity, Findings, monitor and finding detail) and Winston tab; `MycroftConsoleTests` |
| Settings can be changed without a deployment, audited, and a failing store never switches a stage off | MET (owner runs) | `mycroft.Setting`, `RuntimeSettings`, `MycroftAdminRulesTests` |
| Kill switches for each stage and for Winston | MET (owner runs) | Configuration and Winston, Switches |
| Event replay is audited and sends nothing itself | MET (owner runs) | `MycroftConsoleApiTests` |
| Runbooks for capture stopped, backlog, hub unavailable, reset failed, model over budget | MET | `docs/runbooks/mycroft-*.md`; not drilled |
| Rule thresholds tuned against real data | OPEN | every value is an untuned starting point |
| Rule lifecycle, shadow mode and 4-eyes threshold edits | OPEN | plan M10; thresholds are read-only today |
| Mycroft language-model use | N/A | not built (M9); no payload leaves the server today |
| Load, soak and retention sizing with real CDC | OPEN | plan M15 |
| Accessibility and browser checks of the Mycroft screens | OPEN | not browser-tested by rule; listed in `docs/accessibility-audit.md` for the manual pass |

## Campus Family, Crew, Leasing and Connect (added 2026-12-15, CE5)

Not production ready. Nothing in CE4 to CON6 has been compiled by Claude; the owner runs the schema, seeds 15 to 33, `dotnet build` and `dotnet test`.

| Gate | Status | Evidence |
|---|---|---|
| Each audience has its own access domain, permission and token audience | MET (owner runs) | `AccessRules.AudienceAllows`, `ConstituentApiTests` |
| A person reaches only their own relationship, company or agreement | MET (owner runs) | scoped SQL, `app.fnAllowedAgreement`, per-app rule tests |
| No internal keys, card or bank fields, free-text partner or resident data | MET | `src/gates/identifiers.test.ts`, `constituents.test.ts`; payment is a reference only |
| Partner figures suppress small counts; packages need a second person | MET (owner runs) | `ConnectSuppressionTests`, `ConnectScorecardTests` |
| Per-app switch-off, owner and support playbook | PARTLY | switch in Mycroft, Configuration; `docs/ecosystem-owners.md`, `docs/runbooks/campus-apps.md` (not drilled); success measures not approved |
| Real identity verification, e-signature, payment, insurance, application systems | OPEN | all simulated; every connection is Proposed |
| Wording on money, guaranty and legal status read by a person | OPEN | untuned (plan D10) |
| Accessibility and browser checks | OPEN | listed in `docs/accessibility-audit.md` |

## Campus Living (added 2026-12-21, CL13)

Not production ready. Parts of CL8 to CL13 have not been compiled or run by Claude; the owner runs the schema, seeds, `dotnet build` and `dotnet test`. Feature by feature: `docs/living-requirements-coverage.md`.

| Gate | Status | Evidence |
|---|---|---|
| A resident reaches only their own record, and nothing of Insights; staff reach no Living route | MET (owner runs) | `app.fnResidentSelf`, `PermissionFilter`, `LivingApiTests` |
| No identifier or internal key in Living routes or payloads (a touchpoint's public id excepted) | MET (owner runs) | `LivingApiTests`, `touchpoints.test.ts` |
| Acknowledgement is explicit, versioned and can be disputed; silence is never agreement | MET (owner runs) | `TouchpointTests` |
| A resident can take a copy of their own data | MET (owner runs) | `GET /living/my-data`, `LivingRecordsApiTests` |
| Deletion, correction and retention of resident data | OPEN | no process and no retention period |
| Real sign-in, push, SMS, email, payment, signature, access and insurance | OPEN | all simulated |
| Photo upload with limits and metadata removal | OPEN | sample photos only (D4) |
| Staff handling of requests, disputes, board moderation and extensions | OPEN | partly demonstration controls |
| Reminder and expiry jobs | OPEN | rules are tested, no job applies them |
| Consent and legal wording read by a person; review-prompt rule (D6) | OPEN | untuned |
| Runbook and load profile | PARTLY | `docs/runbooks/campus-living.md`, `--profile living`; neither exercised |
| Accessibility and browser checks | OPEN | listed in `docs/accessibility-audit.md` |

## Winston (added 2026-12-07)

Not production ready. In place: a fixed tool list with no write path, prepared steps that use the existing endpoints under the person's own permission, per-kind and overall switches (`Winston:Enabled`, `Winston:DisabledKinds`), and counts-only measurement. Outstanding: the `dotnet` build and tests for the latest changes, the schema run for `ops.WinstonProposalCount`, any browser or screen reader check, an evaluation with a model key, and a decision on whether a model may read ownership and legal data.
