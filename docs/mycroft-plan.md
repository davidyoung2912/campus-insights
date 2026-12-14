# Mycroft plan

Mycroft is the always-on backend intelligence behind Winston: it watches selected Campus Insights data, decides when a business condition exists, keeps a durable finding with evidence, routes it to the people who may see it, and tracks recovery. This plan covers the design review, the architecture and a phased build. **Nothing here is built.** The inputs are the three documents under `docs/` named below, the CLAUDE.md conventions and the code as it stands today.

## Status

| Part | What | Status |
|---|---|---|
| M0 | Decisions (ADRs), spikes, Claude key plumbing, Mycroft art component | Built, awaiting your `dotnet` and spike runs (spike results then go in D1, D3, D5, D8; ADR-014 to 018 stay Proposed until you confirm the D-numbers) |
| M1 | Database: `mycroft` schema, simulated capture (`cdcsim`), registries, fixtures | Built; you ran the reset, verify and fixture and they pass (see "Shipped (M1)" under M1) |
| M2 | Capture engine, worker host, event inbox, first admin screens (Sources, Events) | Built, awaiting your `dotnet` run (see "Shipped (M2)" under M2) |
| M3 | Rule engine, findings, audience, first two rules, in-app delivery (polling) | Built, awaiting your `dotnet` run and database step (see "Shipped (M3)" under M3) |
| M4 | Admin workspace for the data administrator (Mycroft and Winston tabs), Simulator, Activity; scenarios 1 and 2 | Built, awaiting your database step and `dotnet` run (see "Shipped (M4)" under M4) |
| M5 | SignalR, persona finding screens, Winston briefing and tool, acknowledge, assign, action | Built, awaiting your run |
| M6 | Scenarios 3 to 6, data-trust gate, baseline, Mycroft self-monitoring | Built, awaiting your database step and `dotnet` run (see "Shipped (M6)" under M6) |
| M7 | Reset the demonstration data from the UX | Built, awaiting your `dotnet` run and the reset drill (see "Shipped (M7)" under M7) |
| M8 | Admin completion: rules, configuration, delivery, the Winston section | Built, awaiting your `dotnet` run (no database step); stop and review the slice (see "Shipped (M8)" under M8) |
| M9 to M15 | Claude narrative, rule lifecycle and shadow mode, rule waves, AI analyst, opportunities, outbox and replay, production path | Planned (outline) |

M1 to M8 are the "get it running with about six events" slice. **Stop and review after M8** before M9 onward. Each part is one commit named "Phase M<n>: ...".

## How to resume after a /clear

1. Read this file's Status and the Decisions section (§12), then the part you are on (§10).
2. The sources are in `docs`: `CampusInsights_Mycroft_Functional_Requirements_v1.2_...md` (what and why, called **FR**), `CampusInsights_Mycroft_Implementation_Blueprint_v1.3.md` (how, called **BP**; it wins where the two disagree) and `CampusInsights_AI_Decision_Intelligence_and_Agentic_AI_Competitive_Deep_Dive.md` (called **DD**: the agent model and the guardrails).
3. Rules that bind every part: CLAUDE.md "Non-negotiable conventions" and "Working rules" (never run `dotnet` or SQL; finish backend parts with a run list; use `clock.Today` for business dates and `clock.UtcNow` for event times; every PK and FK BIGINT; no BIGINT leaves the server; Dapper only; the user-facing name is Winston, never "AI").
4. Artwork already in the repo: `src/assets/mycroft/` (14 WebP, a badger in glasses) and `src/assets/logos/mycroft-logo.webp` (used on the launcher, `Launcher.tsx:3`). No new art is needed.

---

## 1. Summary of the design

- **One sentence:** *SQL change → captured event → affected rules → deterministic evaluation → finding with evidence → authorised audience → Winston and the bell → user action → recovery check.*
- **Hybrid by construction.** A deterministic spine decides whether a condition exists, how severe it is, who may see it and whether it recovered. Claude (through the Anthropic SDK already in the project) works in four bounded roles around the spine: *narrate* a finding, *digest* several, *suggest relationships and next steps*, and later *analyse* (propose candidate findings that deterministic code must verify before anyone sees them as findings). Every AI result is labelled, audited, budgeted and optional; with no key everything still works through templates (§6).
- **Built in the existing API process** as hosted workers with bounded per-stage concurrency, durable state in SQL Server and SignalR hints to the browser (§5).
- **Capture is behind a virtual layer.** Everything above `IChangeCaptureProvider` is identical for the simulated provider (demo: shadow change tables fed by triggers, with CDC-shaped metadata, LSNs, retention and a pausable capture agent) and the real SQL Server CDC provider (production). Switching is configuration plus running the real enable-CDC script (§4).
- **The demonstration is first-class.** The data administrator gets a Mycroft area and a Winston area in the left rail; a Simulator applies six realistic data changes through the same tables the dashboards read, so the ripple (dashboard changes, finding, bell, Winston briefing) is real; a Reset action rebuilds the demonstration data from inside the app (§8, §9).

## 2. The documents, and what I think of them

**Adopted as written**

- *Mycroft watches, Winston helps, the user decides* (BP 1.1), autonomy levels 0 to 2 only in the first releases (FR 15), severity is deterministic and never set by a model (BP 10.2, FR 17.2).
- Finding ≠ notification (BP 10): dismissing a bell item never closes a finding; one finding with per-persona views, not five alerts (FR 27, 30).
- The normalised event contract and the PublicId-only outward rule (BP 7.2, 3.4), idempotent at-least-once processing, explicit checkpoint-gap handling, schema-drift quarantine (BP 4.4 to 4.7).
- Hysteresis, shadow mode, rule versions that are immutable once active, rule lifecycle Draft → Testing → Shadow → Approved → Active → Paused → Deprecated (BP 10.3, 15, 16.3).
- Data-trust gating: a stale or partial source qualifies or suppresses dependent findings and raises its own finding for the data owner (BP 14.4).
- Mark unsupported monitors as NotSupported, BlockedByData or ShadowOnly; never turn missing data into zero (BP 1).
- A thin vertical slice before breadth (BP 23, DD 12).

**Where I would change or add to them**

1. **Slice size.** BP's initial slice (28 rules, about 40 captured tables, five personas) is too wide for a first running system. Capture nine tables and run six rules first (§10, M1 to M8); the remaining 22 rules arrive in waves (Appendix A).
2. **Schema name.** FR 18 proposes `ops.Mycroft*`; BP 13 proposes a `mycroft` schema. Use **`mycroft`** (BP is the later document and a schema boundary makes the "Mycroft does not capture its own tables" rule and the permissions simpler). CLAUDE.md's schema list and the generated `00-drop-all.sql` gain it.
3. **CDC cannot run here, so the simulation must prove the same things CDC proves** (writes by other processes are seen, ordering, replay, retention, lag, checkpoint gaps). A journal written by our own C# code would not; see §4 for the trigger-fed shadow design and an honest list of what it does not reproduce.
4. **"Poll first, SignalR later" (BP 3.2) is overridden by your request.** Fine, with the FR 16.5 rule kept: SignalR is a hint carrying an id, never the system of record. I add a durable per-user change cursor so a missed hint or an offline PWA loses nothing (§5.4). The default 5-minute refresh in `src/shared/notifications/refresh.ts:2` is exactly the latency this removes.
5. **Two sources of truth for issues.** The app already has `ops.ExceptionRule` → `app.Exception` → `app.ActionItem` and an hourly runner (`ExceptionRuleRunner.cs`). BP 13 warns against two authorities for one condition. My recommendation (Decision D4): **coexist, do not migrate**. Mycroft findings are event-driven, per-entity (one application, one work order) and carry evidence and recovery; the legacy engine stays the threshold-per-property-per-month check. A finding of High or above can *offer* "Open as exception" through the existing action service; overlapping legacy rules are marked "managed by Mycroft" only when a Mycroft rule fully covers them (M11).
6. **Baseline problem.** The seed has leases, applications and ledger rows dated after today (the data runs to 30 September 2027, `DemoDate.Latest`) and old open items from day one. Scans over that state would raise dozens of "findings" the moment Mycroft starts. Mycroft therefore needs an explicit **baseline**: at install and after every reset, current conditions are recorded as *baselined* (visible in admin only), and only *changes after the baseline* notify people (§6.6). BP 4.6 has the idea (re-baseline after a gap); the demo needs it on day one.
7. **LLM role is larger than FR 17 and smaller than DD 6.** FR 17 allows narration and summaries only. You want agency. The extension in §6 keeps the DD 5.2 rule ("an agent cannot assert a finding by narrative") by making the analyst *propose* and deterministic code *verify* and *re-authorise*, with a visible AI-suggested label, a severity cap and administrator promotion before business personas see it.
8. **Hosting reality.** The test host is a shared hosted database (`reset-db.ps1 -Remote` targets `db85994` at databaseasp.net) with an API published from Visual Studio. Such hosts recycle idle apps and may not offer SQL Agent, CDC or WebSockets. "Always-on" therefore means *durable and self-healing* (checkpoint plus catch-up on start, idempotent replay), with a keep-alive ping and a visible "worker last seen" heartbeat, not an assumption that the process never stops (§5.2, risk R1).
9. **Resident data is out.** Campus Living tables (`app.Resident*`, touchpoints, broadcasts) are excluded from capture and from every model prompt; fair-housing and privacy limits in DD 10.2 and BP 5.6 apply from day one (§7.3).
10. **Persona ids already exist.** `app.Role.PersonaCode` carries P01 to P16 (`db/seed/01-synthetic-seed.sql:808`), so BP's persona matrix maps to roles with no new concept.

## 3. What the code does today

| Area | Today | Where |
|---|---|---|
| Background work | Two hosted services, started from config: export jobs and the hourly exception rules (also escalates overdue actions, follow notices) | `Program.cs:147-148`, `Services/ExceptionRuleRunner.cs` |
| Secrets and overrides | Four committed-empty constants (JWT key, hosts, connection string, CORS), checked by `secrets:check` with a regex naming only two of them | `Program.cs:21-27`, `scripts/lib/secretPatterns.mjs:17` |
| Claude | `AnthropicAiModel` resolves the key from `Ai:ApiKey` then `ANTHROPIC_API_KEY` per request; default model `claude-sonnet-5-5`; offline fallback; usage counts only in `ops.AiUsage` | `Services/Ai/AiModels.cs:11-16,94`, `AiUsageStore.cs` |
| Time | `IClock.UtcNow` (real) and `Today` (moved by the in-memory `DemoDate`, 2026-12-01 to 2027-09-30) | `Domain/Clock.cs:4-32` |
| Notifications | `app.AppNotification` (no type constraint), read by polling every 5 minutes or on focus; one map from type to route | `db/01-schema.sql:741`, `src/shared/notifications/refresh.ts:2`, `notificationLink.ts` |
| Briefing | Pure rules over exceptions, actions and persona signals; dismiss, snooze, mute saved per person | `Domain/WinstonBriefing.cs`, `Services/WinstonBriefingService.cs` |
| Existing demo writes | The data administrator can already start and recover a stale, partial or failed feed (audited, one transaction) | `Endpoints/DataOpsEndpoints.cs` (SCN-010) |
| Data administrator | Role `DATA_ADMIN` (P15), permissions `ADMIN.DATA` and `ADMIN.ACCESS`, access domain `PLATFORM_ADMIN`; workspace tabs are the shared five filtered by permission; admin screens live under Me (`/me/data-health`, `/me/governance`, `/me/access`) | `seed/01-synthetic-seed.sql:837,853`, `Domain/WorkspaceCatalog.cs:41,107`, `MeScreen.tsx:31` |
| Trigger precedent | The schema already uses AFTER triggers (`app.trgUserRoleDomain`, `app.trgForecastVersionImmutable`), so the hosted database accepts them | `db/01-schema.sql:626,1012` |
| Reset | `db/reset-db.ps1` runs, with `sqlcmd`: 00-drop-all, 01-schema, seeds 01 to 12, 02-verify, then 03-roles; scripts split batches on `GO` and use no `:r` or variables; the seed is one big transaction | `db/reset-db.ps1`, `db/run-all.sql` |
| Tests | `ApiFactory` switches background jobs off; guards read the whole source tree | `ApiFactory.cs:92-93`, `src/gates/*` |
| Art | Launcher already shows "MYCROFT, Intelligence & Detection"; the 14-pose set is unused | `Launcher.tsx:3,10`, `src/assets/mycroft/` |
| Real time | None. No SignalR, no WebSocket, CSP `connect-src 'self'` plus the API origin | `vite.config.ts:16` |

Tables the six first scenarios touch exist: `dw.FactApplication`, `FactApplicationStageEvent`, `FactLeasingPaceSnapshot`, `FactWorkOrder`, `FactWorkOrderEvent`, `FactFinancialTransaction`, `FactBudgetLine`, `ops.DatasetRefresh`, `PipelineRun`, `DataQualityResult` (`db/01-schema.sql:290-310,366,386,427,451-465,943-975`). Several BP tables (`FactRenewalEvent`, `FactForecastLine`, `FactCashApplication`, `FactPartnershipObligation`) are marked "confirm in M1" in Appendix A.


---

## 4. The capture layer: simulating SQL Server CDC behind a virtual service

### 4.1 The seam

One interface, two implementations. Nothing above it (worker, normaliser, rules, UI) knows which is live.

```csharp
public interface IChangeCaptureProvider
{
    string ProviderCode { get; }                       // "SIMULATED" now, "SQL_CDC" in production
    Task<IReadOnlyList<CaptureInstanceInfo>> ListInstancesAsync(CancellationToken ct);   // name, source table, captured columns, schema version
    Task<CaptureWindow> GetWindowAsync(string instance, CancellationToken ct);           // min valid LSN, max captured LSN, captured-at of max
    Task<Lsn?> NextAsync(Lsn after, CancellationToken ct);                                // sys.fn_cdc_increment_lsn
    Task<IReadOnlyList<RawChange>> ReadAsync(string instance, Lsn from, Lsn to, int max, CancellationToken ct);
    Task<DateTime?> LsnToUtcAsync(Lsn lsn, CancellationToken ct);                         // sys.fn_cdc_map_lsn_to_time
    Task<CaptureHealth> HealthAsync(CancellationToken ct);                                // agent state, lag, retention headroom
}
```

- `Lsn` is an opaque 10-byte value (hex in logs and admin screens). No code outside the provider builds or compares one except through `Lsn`'s own ordering.
- `RawChange` carries operation (insert, delete, update-before, update-after, exactly the CDC codes 2, 1, 3, 4), start LSN, sequence value, the changed-column *names* (the provider decodes the update mask; callers never see a bitmask), the captured column values and the capture time.
- `SqlServerCdcProvider` calls the documented functions (`sys.fn_cdc_get_min_lsn`, `get_max_lsn`, `increment_lsn`, `map_lsn_to_time`, `cdc.fn_cdc_get_all_changes_<instance>`, `sys.fn_cdc_is_bit_set`) and reads capture and cleanup job state from `msdb`/`sys.dm_cdc_*`. It is written and unit-tested against recorded result sets in M2 but **cannot be exercised on your demo host**; its first real test is the production-path phase (M15) on a CDC-capable instance, and every screen that reports it says "not yet verified against a live instance" until then.
- `Mycroft:Capture:Provider` = `Simulated` (default in the demo) or `Cdc`. The simulated provider is registered only when selected, together with its agent (§4.3).
- The Sources screen shows the provider and a **"Simulated capture (demonstration environment)"** badge when it is the simulated one. The layers above stay oblivious, but the product does not misstate what it is running (CLAUDE.md: describe only what is built).

### 4.2 What the simulator reproduces

A capture instance per allow-listed table, with the structure and behaviour of `cdc.<instance>_CT`, in a separate schema `cdcsim` (a production deployment simply never creates it):

| CDC behaviour | Simulated by |
|---|---|
| Change table per capture instance | `cdcsim.<instance>_CT` with `__$start_lsn`, `__$seqval`, `__$operation`, `__$update_mask` plus a capture-time column and only the **captured columns** (an allow-list; sensitive and free-text columns are never copied) |
| Captured regardless of who wrote | AFTER INSERT, UPDATE, DELETE triggers on the source tables, so a seed script, the Simulator, the API or **a query you type in SSMS** are all seen |
| Update = before and after rows | Two rows (operations 3 and 4) from `deleted` and `inserted`; mask from `COLUMNS_UPDATED()` |
| Commit-ordered LSNs and no half-visible transactions | The CT table has a `ROWVERSION` column; an LSN is the rowversion padded to 10 bytes; **reads stop below `MIN_ACTIVE_ROWVERSION()`**, the standard way to avoid reading past an uncommitted lower value. A multi-table scenario in one transaction becomes visible together |
| Asynchronous capture by an agent | `SimulatedCaptureAgent` (inside the provider) advances `cdcsim.CaptureState.CapturedThroughRv` every second or two. `GetWindowAsync`'s max LSN is that watermark, so Mycroft sees realistic latency |
| Capture job stopped | Simulator action **Pause capture agent**: the watermark freezes while writes continue. The agent's timestamp and the database's own activity make capture lag measurable (DATA-003) |
| Cleanup job and retention | `cdcsim.usp_Cleanup(@retention_minutes)` deletes old rows; the min valid LSN moves; a checkpoint older than it is a **gap** (DATA-004) |
| Enable table API | `cdcsim.usp_EnableTable` has the shape of `sys.sp_cdc_enable_table` (`@source_schema`, `@source_name`, `@capture_instance`, `@captured_column_list`). The install script therefore reads like the real one, and the production script is the same list with the real procedure |
| Metadata views | `cdcsim.CaptureInstance` (like `cdc.change_tables`), `cdcsim.fn_get_min_lsn`, `fn_get_max_lsn`, `fn_increment_lsn`, `fn_map_lsn_to_time`, `fn_all_changes_<instance>` |

### 4.3 What it does not reproduce (stated so nobody is misled)

- It is not log-based: triggers add write cost and a trigger can be disabled or bypassed (`BULK INSERT` without `FIRE_TRIGGERS`, `SELECT INTO`). The reset and seed paths *intentionally* run before the triggers are installed (§4.5).
- LSNs are rowversion-derived, not real log sequence numbers; they order correctly but carry no log meaning.
- No net-changes function, no capture-instance versioning cut-over (SQL allows two instances per table; the registry models it, the simulator does not implement the cut-over), no log-pressure or `sys.dm_cdc_errors` behaviour.
- The update mask is by captured-column ordinal as in CDC, but is decoded inside the provider.

### 4.4 Capture allow-list for the first slice (nine tables)

| Instance | Source | Captured columns (candidates) | Used by |
|---|---|---|---|
| `mycroft_FactApplication` | `dw.FactApplication` | ApplicationCode, PropertyKey, CurrentStageCode, ApplicationStatusCode, DecisionDateKey | stage aging |
| `mycroft_FactApplicationStageEvent` | `dw.FactApplicationStageEvent` | ApplicationKey, PropertyKey, LeaseStageKey, EventAtUtc, OutcomeCode | stage aging, recovery |
| `mycroft_FactLeasingPaceSnapshot` | `dw.FactLeasingPaceSnapshot` | PropertyKey, AcademicTermKey, SnapshotDateKey, TargetBeds, GrossLeasedBeds, CancelledBeds, NetLeasedBeds | pace |
| `mycroft_FactWorkOrder` | `dw.FactWorkOrder` | PublicId, PropertyKey, PriorityCode, StatusCode, OpenedDateKey, CompletedDateKey, CategoryCode (**not Summary**) | critical work order |
| `mycroft_FactFinancialTransaction` | `dw.FactFinancialTransaction` | PropertyKey, AccountKey, AccountingDateKey, Amount, CurrencyId (**not Description**) | variance |
| `mycroft_FactBudgetLine` | `dw.FactBudgetLine` | PropertyKey, AccountKey, PeriodDateKey, BudgetAmount | variance baseline |
| `mycroft_DatasetRefresh` | `ops.DatasetRefresh` | DatasetCode, LastRefreshAtUtc, NextExpectedAtUtc, DataStatusCode | freshness, trust |
| `mycroft_PipelineRun` | `ops.PipelineRun` | PipelineCode, StatusCode, CompletedAtUtc | batch-complete barrier |
| `mycroft_DataQualityResult` | `ops.DataQualityResult` | DataQualityRuleKey, StatusCode, FailedRecordCount | trust |

Every captured column is recorded in `mycroft.SourceColumn` with a purpose, sensitivity class and the rules that depend on it (BP 5.6). A guard test fails if a captured column is free text or if a Mycroft or `app.Resident*` table appears in the allow-list.

### 4.5 Install order and reset

`00-drop-all` → `01-schema` (includes the `mycroft` tables) → seeds 01 to 12 → **`13-mycroft` registry seed** → `02-verify` → **`db/mycroft-capture-sim.sql`** (creates `cdcsim`, enables the nine instances, installs triggers, sets the baseline watermark and checkpoint) → `03-roles`. Triggers go in *after* the seed so a 165 KB seed does not become half a million capture rows, and the script is re-runnable (drop and recreate its own objects). A single manifest file (`db/reset-manifest.json`) lists the steps in order for both `reset-db.ps1` and the in-app reset (§9.4) so the two cannot drift; `db:check` verifies they agree.

---

## 5. Runtime: workers, hosting and SignalR

### 5.1 Worker topology ("worker pools")

.NET has one thread pool; what we need is **bounded concurrency per stage, with durable hand-off**. Each stage is a hosted service with its own concurrency limit, its own queue and its own heartbeat; SQL Server is the system of record and in-memory `Channel<T>` signals only reduce latency.

| Stage | Pool | Reads | Writes | Notes |
|---|---|---|---|---|
| Capture | 1 per capture instance, lease-guarded | provider (CT tables or real CDC) | `mycroft.EventInbox`, `CaptureCheckpoint` | Checkpoint advances only after the interval's events are durable (BP 4.4). Idempotency key = instance + LSN + sequence + operation |
| Planner | 1 | new inbox events | `mycroft.EvaluationQueue` | Dependency lookup (source column → metric → rule), scope resolution, **coalescing** (default 2 s in the demo, 1 to 5 min in production), de-duplicated by rule version + entity + grain + window |
| Evaluator | 4 (config), partitioned by property so one property is never evaluated twice at once | queue | `EvaluationRun`, `Finding`, `FindingEvidence`, `FindingHistory` | One transaction per evaluation; claim with `UPDLOCK, READPAST`; retries with back-off; poison after 5 to quarantine |
| Scheduler | 1 | clock, rules with a cadence | queue | Aging scans (demo 30 s, production 15 min), deadline scans, freshness, self-health |
| Delivery | 2 | new or changed findings | `FindingAudience`, `NotificationDelivery`, `app.AppNotification`, SignalR hints | Audience is resolved here, per person, at delivery and again at read |
| AI | 2, semaphore-limited, budgeted | findings needing a narrative or digest | `FindingNarrative`, `AiRun` | Off the critical path: a finding is delivered with its template text first (§7) |
| Janitor | 1 | retention settings | deletes | Inbox, evaluation runs, hints and simulated change rows |

- Config under `Mycroft:Workers:<Stage>:{Count,PollMs,BatchSize}`; `Mycroft:Enabled` is the master switch, off in `ApiFactory` like `Jobs:*`.
- A supervisor records a heartbeat per worker in `mycroft.WorkerHeartbeat` (build, host, last tick, last error). Heartbeats, not process uptime, drive the "Mycroft is healthy" tile.
- Database connections: Mycroft shares the API's pool, so a semaphore caps its concurrent connections (default 12 of 100) and the load test (§15) checks API latency while Mycroft is busy.
- Multi-instance safe by design (leases and claims); the demo runs one instance. SignalR scale-out needs a backplane and is a later decision (D10).

### 5.2 Hosting reality

- A shared host can stop an idle app. On every start the host reads the checkpoint, asks the provider for the window, and either resumes, or marks a checkpoint gap (never silent). The inbox's unique key makes the catch-up harmless. A page that shows the heartbeat age ("Capture worker last ran 14 minutes ago") makes an outage visible.
- Add an optional keep-alive (a scheduled hit on `/health`) to the deployment notes; it is an operations step, not product code.
- WebSocket availability is unknown until spiked (M0). SignalR negotiates down to server-sent events or long polling, and the client falls back to cursor polling (§5.4), so the product works on any host and is merely less instant on a poor one.

### 5.3 SignalR

- **Hub** `/hubs/mycroft` (`MycroftHub`), `[Authorize]`, user id from the `sub` claim so `Clients.User(publicId)` addresses a person. The client calls **no** hub methods (nothing to attack); the server pushes:
  - `findingChanged {findingId, kind, version}`, `notificationCreated {notificationId}`, `briefingChanged {}` to the affected people only;
  - `adminActivity {kind, id}` and `mycroftHealth {state}` to the `mycroft-admin` group, joined on connect only if the caller holds `ADMIN.DATA`;
  - `demo {phase, step, steps, state}` to everyone connected, for reset and maintenance banners.
- **Payload rules.** Ids are public GUIDs, plus fixed codes. No BIGINT, no text, no figures. The client refetches the authorised representation through the REST API (FR 16.5). An identifier-exposure test serialises every hint type.
- **Token.** The access token is short-lived (`Jwt:AccessTokenMinutes` = 15) and held in memory. The client passes `accessTokenFactory`; the server accepts `access_token` from the query string **only for `/hubs/*`** in `OnMessageReceived` and nowhere else, and request logging stays at Warning so the query string is not written. A connection is closed at its token's expiry, which makes the client reconnect with a fresh token through the existing cookie refresh; sign-out and a session invalidation (`SessionsValidFromUtc`) abort that user's connections.
- **Plumbing to change:** `AddSignalR` and `MapHub` with `AllowCredentials` CORS (already on, `Program.cs:229-232`); CSP `connect-src` gains the API origin as `wss:` (`vite.config.ts:16`); Vite dev proxy `ws: true`; the service worker must not intercept `/hubs` (`gates/pwa.test.ts` extended); the npm package `@microsoft/signalr`; a client connection manager in `src/shared/mycroft/` that invalidates React Query keys and drives the bell, briefing and toasts.
- Tests use the SignalR .NET client against `WebApplicationFactory` with the long-polling transport.

### 5.4 The change cursor (nothing is lost)

`mycroft.ChangeFeed` holds one small row per user-visible change (user, kind, entity PublicId, monotonically increasing sequence). `GET /mycroft/changes?after=<seq>` returns what happened since the client last looked. The client calls it on connect, on reconnect, on focus, and every 60 s while the hub is down (15 s if it has been down a while). Hints are an optimisation; the cursor is the guarantee.

---

## 6. The intelligence loop

### 6.1 Event contract

As BP 7.2, with two changes: entities lacking a PublicId (`FactApplication`, `FactUnitTurn`) are addressed by their **business code** (`ApplicationCode`), which CLAUDE.md allows, and the internal row key lives only in `EventInbox.SourceRowKey` and never leaves the server. Categories: `SourceRowChanged`, `SourceBatchCompleted` (a finished `PipelineRun`), `DataQualityEvaluated`, `ScheduledEvaluationDue`, `MycroftOperationalStateChanged`; `DomainOperationCompleted` (outbox) arrives in M14. Unknown shapes go to `EventQuarantine`, never guessed.

### 6.2 Rules

- A rule is **data plus a registered evaluator**: `mycroft.Rule` / `RuleVersion` (immutable once Approved) hold owner, personas, thresholds, windows, persistence counts, recovery thresholds, severity ladder, audience policy and trust policy; the evaluator is C# (a class implementing `IRuleEvaluator`) and is the only place a predicate is computed. Calculations call the existing metric services and `sem.*` functions (CLAUDE.md: KPI maths lives in SQL and C#, ratios as ratios of sums, no ratio without a value is zero).
- Evaluation modes (FR 27.1): *immediate transition*, *micro-batch after coalescing*, *batch-complete*, *scheduled scan*, *expected-event (deadline)*. First slice uses the first, second, third and fourth.
- Starting thresholds are named constants in `*Parameters` classes, flagged **untuned** in `docs/kpi-fixtures.md`, exactly like every other module (CLAUDE.md "Keep in step").
- Every rule ships with a hand-calculated fixture and unit tests for: below, at and above the threshold; materiality not met; sample too small; stale or partial source; duplicate and out-of-order events; burst coalescing; recovery, near-recovery and recurrence; unauthorised evidence; rule-version change (BP 14.1).

### 6.3 Findings

- States (BP 10): Candidate → Active → Acknowledged → InProgress → MonitoringRecovery → Recovered → Resolved, plus Suppressed, InsufficientData, HistoryIncomplete, Escalated, DismissedWithReason, Reopened, Baselined. The first slice implements Active, Acknowledged, InProgress, MonitoringRecovery, Recovered, Qualified (a data-trust state), Baselined and Suppressed.
- **Dedupe key** = rule family + entity type and PublicId (or code) + scope + period or cohort + condition signature, with a filtered unique index over active states. Worsening appends evidence; recovery needs N clear observations (hysteresis); a breach after recovery inside the recurrence window reopens and links.
- **Evidence** is structured rows (metric code and version, actual, threshold, unit, scope, as-of, freshness, numerator and denominator, completeness, limitations), never a copy of a source row (BP 10.4).
- **Severity** (Informational, Low, Moderate, High, Critical) is computed from rule parameters. **Priority** is per person (role, scope, ownership, deadline) and is never stored as a property of the finding.
- Per-person state (seen, acknowledged, dismissed, snoozed) lives in `FindingAudience`/`FindingInteraction`; dismissing never changes the finding (BP 10).

### 6.4 Audience

For each finding the Delivery stage takes the rule version's **audience policy** (role or persona, class: Owner, Action, Inform, Escalate, minimum severity, view template), then keeps only people who (a) hold that role, (b) are in scope for the finding's property through `app.fnAllowedProperty` (and the project, agreement and vehicle functions for the restricted scopes), (c) hold the permission the evidence needs, and (d) have not muted that kind. Persona alone never grants access. Authorisation is checked again when the finding or its evidence is read, so a revoked grant stops showing it.

### 6.5 Data trust (the differentiator)

A metric registry row lists the datasets it depends on. Before a rule creates or escalates a finding, the **trust gate** reads `ops.DatasetRefresh.DataStatusCode` for those datasets. CURRENT passes. STALE, PARTIAL, UNCERTIFIED or UNAVAILABLE either **suppresses** the finding or creates it as **Qualified** ("based on data that is 2 days late"), per the rule's trust policy, and the dataset itself raises DATA-001 for the data owner. When the dataset recovers, qualified findings are re-evaluated automatically. This is scenario 5 and is the most persuasive thing the demo can show.

### 6.6 Baseline and clocks

- **Baseline.** After install or reset, `mycroft.usp_Baseline` runs a full evaluation in *baseline mode*: findings that already exist are stored as **Baselined** (visible in the admin Findings list as "present at go-live", never notified). Only conditions that begin or worsen after the baseline notify. Moving the demonstration date (`DemoDate`) does not re-baseline; the admin screen offers **Re-baseline** with a typed confirmation.
- **Clocks.** Business dates (as-of, period) use `IClock.Today`; elapsed hours (stage age, backlog age) use `IClock.UtcNow` against `EventAtUtc`; the Simulator writes backdated `EventAtUtc` so an aging condition exists immediately (no waiting) and the same code path runs as in production. Tests inject a fixed clock (BP 21).

### 6.7 Persistence (`mycroft` schema; all PK/FK BIGINT; addressable rows have a PublicId)

*First slice:* `Source`, `SourceColumn`, `CaptureCheckpoint`, `WorkerLease`, `WorkerHeartbeat`, `EventInbox`, `EventQuarantine`, `Metric` (+`MetricDataset`), `Rule`, `RuleVersion`, `EvaluationQueue`, `EvaluationRun`, `Finding`, `FindingEvidence`, `FindingHistory`, `FindingAudience`, `FindingInteraction`, `FindingNarrative`, `NotificationDelivery`, `ChangeFeed`, `Setting` (audited runtime settings), `AdminAudit`, `SimRun`, `AiRun`, `DemoReset`. *Later:* `FindingRelationship`, `RuleFeedback`, `Action` bridge, `BriefingCursor`, `Subscription`, `OperationalIncident`. Mycroft's own tables are never captured (BP 5.6). `app.AppNotification` stays the bell's source: a finding writes a projection row (type `MYCROFT_FINDING`, route to the finding) so the existing bell, alerts page and `notificationLink.ts` work unchanged; the notification references the finding and is not the finding.


---

## 7. The hybrid: deterministic spine, Claude around it

### 7.1 Principle

The spine never needs a model. A model may *explain*, *summarise*, *suggest* and, later, *propose*; it may never fire a rule, set severity, choose the audience, decide trust, deduplicate, resolve a finding, change business data, or write SQL (FR 17.2, DD 5.2, the existing `AiUseCases.Prohibitions`). Every AI capability has an offline equivalent, a kill switch, a budget and an audit row.

### 7.2 Capabilities, in the order they are added

| Code | Capability | Input (structured only) | Output (validated) | Authority | Phase |
|---|---|---|---|---|---|
| AI-N | **Narrate**: title, one-paragraph "what happened and why it matters now", next-step suggestions, per audience persona | The evidence package: finding and rule codes and versions, metric rows, scope names, freshness, allowed actions | JSON via a forced tool call: `headline`, `summary`, `whyNow`, `nextSteps[]` (each an enum from the allowed-action list plus a short phrase) | None. Replaces the template text only after validation; labelled "Written by Winston" with the template as fallback | M9 |
| AI-D | **Digest**: a briefing paragraph over several findings, grouped by property or theme | The finding headlines and evidence rows, already authorised for that reader | Text with the same validation | None | M9 |
| AI-T | **Triage assist**: possible relationship ("may be related to…"), possible duplicate, priority hint | Pairs of findings with their evidence | An enum (`RELATED`, `DUPLICATE`, `UNRELATED`), a confidence band and one sentence | Stored as a *suggestion*; only a deterministic policy may apply a "Possibly related" link; never severity or audience | M12 |
| AI-A | **Analyst** (the agentic part): looks across the metric registry for movements the rules do not cover and proposes a **candidate finding** | Output of read-only, typed tools that call existing scoped services; the model passes only enums and public ids | A candidate: metric code, scope, claimed values | **Verified** by a deterministic checker that recomputes the claim from the governed service and rejects it on mismatch; passes the trust gate; capped at Moderate; shown as "AI-suggested, verified" to administrators first and promoted by a person before business personas see it | M12 |
| AI-R | **Rule drafter**: proposes a threshold or window change, or a new rule from approved templates, from feedback and recurrence data | Rule version, its feedback and outcome counts | A **Draft** rule version | Cannot activate; goes Draft → Testing → Shadow → Approved by people (4-eyes) | M12 |
| AI-W | **Winston explains a finding in conversation** | The finding's evidence package through a new read-only tool `finding_lookup` (enum and public-id arguments) | Existing answer labelling (FACT, INTERPRETATION, SUGGESTED_ACTION) | None | M5 |

AI-W is first because it needs no Mycroft model use: it extends Winston's read-only toolbox (nine tools instead of eight; `AiToolNames.Approved` and the test that pins the exact set change together, `AiTests.cs`).

### 7.3 Guardrails

- **Untrusted text never reaches a model.** Prompts are built from a typed evidence object, not from table text. Free-text columns (work-order summary, notes, descriptions) are not captured and not selectable by the payload builder; a guard test enumerates the builder's fields. Entity names come from our own dimensions (property, stage, category), never from user-entered text.
- **Resident and applicant data is excluded** from capture and prompts: no `app.Resident*`, touchpoints, broadcasts, `FactProspect` personal fields. Applicant-level findings use application codes and counts only. No inference about protected characteristics (DD 10.2).
- **Numbers are checked.** After generation, every number in the text must appear in the evidence set (with unit and rounding rules); causal wording ("because", "caused by") is rejected unless it is in a field labelled Possible explanation; length and format are enforced. Any failure keeps the template text and records the reason in `AiRun`.
- **Structured output only** where output drives state (forced tool call plus schema validation); prose only for display.
- **Prompt-injection posture:** no tools that browse, read files or run commands; tool arguments are enums and GUIDs validated server-side; the analyst's tools run as a **system identity with an explicit property-level scope**, and every candidate is re-authorised per reader at delivery and read time, so a model cannot widen who sees a number.
- **Autonomy:** levels 0 to 2 only (observe, recommend, prepare). "Open an action" is prepared and the person confirms in the existing New action dialog (as Winston proposals do today). Level 3 is not planned.

### 7.4 Key, models and cost

- **Key:** environment variable `ANTHROPIC_API_KEY` (already read) or `Ai__ApiKey` / user-secrets, **plus a fifth committed-empty constant in `Program.cs`**: `const string RemoteAnthropicApiKeyOverride = "";`, applied with `PostConfigure<AiOptions>` so it wins when set, like the other four. Precedence: override constant, then `Ai:ApiKey`, then `ANTHROPIC_API_KEY`. Changes needed alongside: the `remote-override` pattern in `scripts/lib/secretPatterns.mjs:17` (it names only two constants today) and its test in `src/gates/scripts.test.ts`; CLAUDE.md "four" becomes "five".
- **One client factory** (`IClaudeClientFactory`) replaces the per-request `new AnthropicClient` in `AnthropicAiModel` so Winston and Mycroft resolve the key one way. Admin screens show only *where the key comes from* (override, configuration, environment, none), never the value or a prefix.
- **Models by task** (configurable, `Mycroft:Ai:Models`): narration, digests and triage use the small fast model (default `claude-haiku-5-5`); the analyst and rule drafter use `claude-sonnet-5-5`. A bigger model is a configuration change, not a code change. System prompts are cached; every run is bounded in tokens.
- **Budget:** a daily token ceiling for Mycroft separate from Winston's per-person limits (`AiLimits`), a per-capability ceiling and a circuit breaker (five failures in a row open it for ten minutes, then the template path is used). Over budget behaves like no key: templates, with a visible "AI paused: budget" tile.
- **Audit:** `mycroft.AiRun` stores capability, model, prompt version, input hash, token counts, latency, validation result and outcome, never the prompt or the answer text (the narrative itself is stored on the finding where its audience can see it). The existing `ops.AiUsage` counts feed the Winston section's usage chart.
- **Evaluation:** a golden set of evidence packages with expected constraints (numbers present, no causal claims, no leakage fields, labelled hypotheses) runs against a fake model in CI and against the real model on request (`docs/ai-evaluation.md` gains a Mycroft section).

---

## 8. The administrator's workspace and the persona surfaces

### 8.1 Navigation (data administrator)

Add two tabs to the `DATA_ADMIN` workspace (`WorkspaceCatalog.cs:107`; the tab dictionary at `:41` gets two entries): **Mycroft** (`/admin/mycroft`) and **Winston** (`/admin/winston`), with the badger and owl art, permission `ADMIN.DATA` for reading and new `MYCROFT.ADMIN` for changing (both added to the `PLATFORM_ADMIN` domain in `app.AccessDomainPermission` and to `DATA_ADMIN`; the access-domain rules, `app.trgUserRoleDomain` and `app.AccessDomainPermission`, only allow what the domain lists). The data administrator has no portfolio permission, so their rail today is only Home and Me and the two new tabs fit (`--tab-count` is data driven, `Shell.tsx:112`). Existing admin pages stay under Me and are linked from the new areas (Data health from Sources, Governance from Rules).

Each tab is a sectioned page using `SectionedPage`, with jump buttons and a sub-route per section so Winston can link to them (new entries in `WinstonPageCatalogue` and `WinstonDestinations`; the gates in `src/gates/winston.test.ts` and `winstonLinks.test.ts` keep them in step).

### 8.2 Mycroft area (what the administrator can review)

| Section | Shows | Lands in |
|---|---|---|
| Overview | Health tiles (provider and its badge, capture lag, backlog age, worker heartbeats, findings by state and severity, delivery failures, AI status and budget), 24-hour activity strip, "what needs attention" | M4, grows |
| Activity | **What Mycroft has done**: a time-ordered, filterable timeline from change captured through events, evaluations, findings opened, worsened, recovered, notifications sent, AI runs and administrator changes; each row opens its detail; default window 24 hours, up to the retention setting | M4 (rows grow each phase) |
| Findings | Every finding in the system regardless of scope (administrators see them with a "viewing as administrator" banner), including Baselined, Suppressed, Qualified, with evidence, lifecycle history, audience and per-person delivery and read state, narrative source | M3 list, M8 detail |
| Rules | Registry: code, owner, personas, version, lifecycle state, cadence, thresholds (read-only until M10), last and next evaluation, finding counts, shadow results, fixture coverage | M3 list, M10 edit |
| Sources and capture | Capture instances, captured columns with sensitivity and dependent rules, min and max LSN, checkpoint, lag, retention headroom, provider and badge, pause and resume the simulated agent, cleanup, re-baseline | M2 |
| Events | Inbox browser (counts by source and state, oldest unprocessed), quarantine, poison events, replay (admin only, audited) | M2 |
| Delivery | Notifications by person and channel, failures, hub connections now (count only), the change-cursor depth | M5 |
| AI | Capabilities and switches, models, budget and spend, recent runs and validation failures (no text), the golden-set result | M9 |
| Simulator | Scenario cards (§9), reset controls, danger zone (§9.4) | M4, grows |
| Configuration | Effective settings with their source (default, file, database), editable subset with audit, kill switches | M8 |

### 8.3 Winston area (global configuration of Winston)

Today Winston's switches are configuration only (`Winston:Enabled|DisabledKinds`), its usage is a panel inside Data health (`WinstonUsePanel.tsx`) and its registries are code. The Winston tab gathers them: **Overview** (mode MODEL or OFFLINE, key source, today's usage against limits), **Capabilities** (the approved tools, use cases and prohibitions, read from `AiUseCases`, the page catalogue count, the persona packs), **Usage and budget** (the existing `/ops/ai-usage` and `/ops/winston-use`), **Switches** (enable, disabled proposal kinds, briefing kinds, **now stored in `mycroft.Setting` with audit and read through one `IRuntimeSettings` over configuration**, so an administrator can flip them without a redeploy), **Briefing and outcomes** (the briefing rule list and the W5 outcome counts) and **Evaluation** (the AI evaluation rows and last run). Only things that exist today are listed; new Mycroft-fed items appear as they land.

### 8.4 Persona surfaces

- **Bell and Alerts** show Mycroft findings through the existing projection; the toast and badge update on a hub hint.
- **Winston briefing** gains the kind `MYCROFT_FINDING` (one line per finding or per property group, with its rule, route and an "Ask Winston" entry) in `WinstonBriefingRules`, a label in `shared/winston/briefing.ts`, and the dismiss, snooze and mute machinery it already has.
- **Finding screen** `/findings/:id` (any persona with a finding in scope): headline, severity, why now, evidence table, trust banner, history, owner, **Acknowledge**, **Assign**, **Comment**, **Open as action** (prefilled, person confirms), **Ask Winston** (starts with the finding as context), recovery state. Every button has an icon (CLAUDE.md).
- **Winston** answers "what changed?" and "why is X flagged?" using `finding_lookup` and the existing tools.
- Mascots: Mycroft appears only where Mycroft is the actor (admin area, finding screen header, empty states); Winston stays Winston. `src/shared/ui/MycroftArt.tsx` and `mycroftPoses.ts` mirror the owl's `Mascot` with a test that keeps the pose list in step with `src/assets/mycroft/`. Proposed uses: *sherlock* Overview and finding detail, *database* Sources, *graphs* Findings, *checklist* Rules and empty states, *presenting* Simulator, *error* Events quarantine and failures, *thumbs-up* recovery, *wave* first visit, and the five "together" images for the Winston and Mycroft hand-off ("Ask Winston") and the Winston area headers.

---

## 9. The Simulator, the six scenarios and the demonstration reset

### 9.1 Why real data changes, and how they are made safely

Dashboards read `dw.*` through `sem.*`, so a believable ripple needs rows in `dw.*` to change. The API otherwise writes only `app.*` (CLAUDE.md), so the Simulator uses **narrow stored procedures** (`mycroft.usp_Sim_<Scenario>`, `EXECUTE AS OWNER`) that the API login may *execute* but that are the only way it can touch those tables. Dapper calls the procedure with parameters; the procedure contains hand-written, parameterised SQL, writes inside one transaction, tags the rows it creates (`IsSynthetic=1` and a `SimRun` row) and returns what it changed. It is gated by `Mycroft:Simulator:Enabled` (default true in the demo, false elsewhere), the permission `MYCROFT.SIMULATE` and an audit event per run. Because capture is trigger-based, the same data is seen whether the Simulator or someone in SSMS made the change (the demo can say "now type this UPDATE in SSMS").

### 9.2 The six scenarios (and a seventh as a stretch)

| # | Card | What changes (tables) | Capture sees | Rule | Who is told (deterministic) | Recovery |
|---|---|---|---|---|---|---|
| 1 | **Applications stall in review** (pick a property and a count) | Application rows move to REVIEW with stage entries backdated beyond the SLA | `FactApplication`, `FactApplicationStageEvent` | LEAS-001 | Leasing manager (P07), property manager of that property (P06), regional manager (P05) | **Recover** inserts the next stage events; finding passes through MonitoringRecovery to Recovered |
| 2 | **A critical work order goes unattended** | New CRITICAL OPEN work order opened four days ago with an event | `FactWorkOrder`, `FactWorkOrderEvent` | OPS-001 | Facilities (P11), property manager (P06), regional (P05) | **Recover** completes it |
| 3 | **Leasing pace slips** | The latest snapshots of one property drop in net leased beds and rise in cancellations | `FactLeasingPaceSnapshot` | LEAS-004 (needs a persistent gap, so three snapshots) | P07, P05, asset manager (P04), COO (P02), executive (P01), one finding with persona views | **Recover** restores the snapshots; hysteresis, not an instant close |
| 4 | **Utility invoices push expense over budget** | Large expense postings in a month for one property | `FactFinancialTransaction` (budget in `FactBudgetLine`) | FIN-001 | Finance (P03), asset manager (P04), regional (P05), executive (P01) | **Recover** reverses the postings |
| 5 | **The GL feed goes stale** | The finance dataset moves to STALE through the existing data-operations path | `DatasetRefresh`, `PipelineRun`, `DataQualityResult` | DATA-001 plus the trust gate | Data administrator (P15) with owners of dependent metrics; **scenario 4's finding becomes Qualified** | Recover the dataset; the qualified finding re-evaluates |
| 6 | **Capture stalls, then catches up** | The simulated capture agent is paused while scenarios run, then resumed | Capture window and lag | DATA-003 (Mycroft watching itself) | Data administrator only | Resume: backlog drains with no duplicates; finding recovers |
| 7 (stretch, M14) | **Checkpoint falls behind retention** | Cleanup with a short retention while Mycroft is stopped | Window min LSN above checkpoint | DATA-004 | Data administrator | Re-baseline, with affected findings marked HistoryIncomplete |

Scenarios 1 and 2 land in M4, scenarios 3 to 6 in M6. Each card states, before you press it, **what will change, who should hear about it and what you should see**, then links to the affected dashboard and the finding afterward ("Watch it ripple"). Parameters are chosen from lists (property, count), never typed free text.

### 9.3 What "ripples through the app" means in the demo

Press Run on card 1 as the administrator: the affected Leasing stage-aging widget changes for the leasing manager within a refresh; within about three seconds (demo coalesce window) a finding appears in Mycroft Activity; the leasing manager, the property manager and the regional manager each get a bell item and a Winston briefing line (the executive does not, by the audience policy); the administrator can open each recipient's delivery row. Press Recover and the same people see a low-key recovery update. Sign in as each demo persona (there is already a "Try as" mechanism) to see only what they may see.

### 9.4 Resetting the demonstration data from the UX

**Why not call `reset-db.ps1`:** the API may run where there is no PowerShell or `sqlcmd` (the hosted test server), spawning processes from an HTTP request is a command-execution risk, and the script needs the database password on the command line. **Design:**

- **Manifest, not duplication.** `db/reset-manifest.json` lists the steps in order (the same list `reset-db.ps1` builds today at its steps array). The script reads it; the API embeds the SQL files and the manifest at build time. `db:check` fails if either disagrees.
- **Runner.** `DemoResetService` executes each file with `Microsoft.Data.SqlClient`, splitting on lines that are exactly `GO` (the files use no `:r`, no variables, and the same `QUOTED_IDENTIFIER ON` the script's `-I` sets), long command timeout, one connection per file. It uses the API's own connection string by default; `Demo:ResetConnectionString` can name a more privileged one. No new secret is committed.
- **Guards (all must hold).** `Demo:ResetEnabled` = true (default **false**, set in the demo environment only); the database carries the `CampusInsightsDatabase` extended property or is named `CampusInsights` (the same refusal rule as the script); permission `ADMIN.DEMO` (new, platform administrator only); the caller types a confirmation phrase; one reset at a time (an in-process lock plus a `DemoReset` row); rate limited; audit and application log lines written by the service itself, because the reset drops the audit table (it re-inserts a "reset by <subject>" event at the end).
- **While it runs.** The API enters *maintenance*: a middleware answers every request except `/health` and `GET /api/v1/demo/status` with 503 and `Retry-After`; Mycroft workers pause at a safe point (`IDemoResetGate`); hub clients get `demo` progress messages (step n of N, current file); the sign-in page shows the same status because `GET /demo/status` is anonymous and returns only state and step counts.
- **After.** Connection pools are cleared (`SqlConnection.ClearAllPools()`), in-memory state is reset (`DemoDate`, idempotency guard, request metrics), workers resume, the Mycroft baseline runs, a `demo finished` message is sent and every client signs out (the refresh tokens are gone with the data). Sign-in works again with the seeded demo accounts.
- **Two levels.** *Reset Mycroft state* (clear events, findings, deliveries; re-baseline; revert Simulator rows using the before-images in the change tables) is quick and safe; *Reset all demonstration data* is the full rebuild above. Both live in the Simulator danger zone with plain consequences listed.
- **Failure.** A half-finished reset can leave the database without users, so nobody could sign in to retry. Mitigations: the schema script is re-runnable and the seed is atomic, a failure records the failed step in the extended property `CampusInsightsResetState` and in the anonymous status ("Reset failed at 01-synthetic-seed.sql; run db/reset-db.ps1"), and the plan treats `reset-db.ps1` as the documented recovery path. Duration and permissions on the hosted database are measured in the M0 spike before M7 commits to this design.


---

## 10. Phases

Conventions for every part: one commit "Phase M<n>: …"; hand-written parameterised SQL through Dapper; after editing `01-schema.sql` or a seed run `npm run db:gen` and `npm run db:check`; backend parts end with a "run this" list and wait for your result (I never run `dotnet` or the SQL); front-end parts are checked with `npm run test`, `lint`, `npx tsc -b` and `build` and are not browser-tested by me. Each part that adds an endpoint updates the OpenAPI file, the API reference, `npm run api:gen` and `api:check` in the same commit; each part that adds a metric or rule updates `docs/kpi-fixtures.md` (new sections from 45) and flags untuned constants.

### M0: decisions, spikes, key plumbing, art (small)

- **Docs:** ADR-014 Mycroft is part of the modular monolith, hybrid by design; ADR-015 virtual capture layer and simulated CDC; ADR-016 SignalR as hint plus durable cursor; ADR-017 hybrid AI boundary; ADR-018 in-app demo reset. Add to `docs/adr/README.md`. Update CLAUDE.md (schema list, five overrides, a Mycroft paragraph).
- **Key plumbing:** the fifth override constant, `IClaudeClientFactory` (Winston's `AnthropicAiModel` moves onto it, behaviour unchanged), the `secretPatterns` and test update. Tests: precedence, "none" falls back to offline.
- **Art:** `MycroftArt` and `mycroftPoses.ts` with the pose test.
- **Spikes (you run; the answers decide M1, M5 and M7):** (a) `db/spikes/mycroft-capture-spike.sql`: on the hosted test database create a throwaway table and AFTER trigger, write to a rowversion change table, read with `MIN_ACTIVE_ROWVERSION()`, drop everything; confirms permissions and the approach. (b) a temporary anonymous `/hubs/probe` that pushes the server time, with a probe button on Data health, to find out whether WebSockets, server-sent events or only long polling work on the test host (removed in M5). (c) time the existing `reset-db.ps1 -Remote` run and note whether the login may `DROP` and `CREATE`.
- **Spike status (built, not yet run):** (a) `db/spikes/mycroft-capture-spike.sql` (prints PASS/FAIL/INFO rows, drops all it creates); (b) anonymous `ProbeHub` at `/hubs/probe` (`Services/Probe/`, `ProbeHubTests.cs`), the "Real-time probe (temporary)" card on Data health (`features/dataops/ui/RealtimeProbe.tsx`, `shared/mycroft/probe*.ts`), `@microsoft/signalr` added, CSP `connect-src` gains `wss:` for an absolute API origin, Vite dev proxy `/hubs` with `ws: true`, service worker denylist `/hubs/`; (c) `db/reset-db.ps1` now prints each step's time. Results go in D1, D3, D5 and D8 below.
- **Shipped (rest of M0):** ADR-014 to 018 in `docs/adr/` (all Proposed), `RemoteAnthropicApiKeyOverride` in `Program.cs` with `PostConfigure<AiOptions>` (sets `ApiKeyIsOverride`), `Services/Ai/ClaudeClientFactory.cs` (`ClaudeKey.Resolve`, `IClaudeClientFactory`; `AnthropicAiModel` now takes it and its behaviour is unchanged), `ClaudeKeyTests.cs`, the `remote-override` secret pattern and its test, CLAUDE.md "five", `MycroftArt` with `mycroftPoses.ts` and its folder test. Changed from the plan: the pose list keys are the 14 file names as they are (no renaming), and ADR status is Proposed rather than Accepted because the D-numbers are yours to confirm.
- **Run this:** `dotnet build`, `dotnet test`, the spike script (SSMS or `sqlcmd`), publish, press the probe.
- **Exit:** key resolves in the documented order; spike results recorded in this plan (§12 decisions D5, D8 updated); art test green.

### M1: database, simulated capture, registries (DB only)

- `01-schema.sql` gains the `mycroft` tables (`6.7`, first slice); `db:gen` regenerates `00-drop-all.sql` (it must learn the new schema); `db:check` asserts BIGINT keys and PublicIds.
- `db/mycroft-capture-sim.sql`: `cdcsim` schema, state, instances, `usp_EnableTable`, CT tables and triggers for the nine instances, functions, `usp_Cleanup`, the baseline watermark. Re-runnable.
- `seed/13-mycroft.sql`: sources and columns (with sensitivity and purpose), metrics and their datasets, rules and first versions (disabled until M3), the permissions and role grants (`MYCROFT.ADMIN`, `MYCROFT.SIMULATE`, `ADMIN.DEMO`, finding read), parameters.
- `db/reset-manifest.json` and the `reset-db.ps1` change to read it; `run-all.sql` updated; `03-roles.sql` grants `EXECUTE` on the `mycroft` procedures and read on `cdcsim` only to the API role.
- **Fixture `db/fixtures/mycroft-capture-fixture.sql`** (rolls back): insert, update (mask and before and after), delete; an uncommitted transaction in a second session is not visible; a multi-table transaction becomes visible together; the paused agent freezes the max LSN; cleanup moves the min LSN.
- **Verify:** table presence for BP tables marked * in Appendix A; stage codes in `DimLeaseStage`.
- **Run this:** `./db/reset-db.ps1` (full), then the fixture, then `db/02-verify.sql` output.
- **Exit:** fixture all PASS; a manual `UPDATE` in SSMS shows rows in the CT table.
- **Shipped (M1):** `01-schema.sql` gains the `mycroft` schema and 28 tables (219 in all; `db:gen` and `db:check` pass; `PUBLIC_ID` gains `EventInbox`, `EventQuarantine`, `Finding`, `SimRun`). `db/mycroft-capture-sim.sql` builds `cdcsim` (metadata, state, `usp_EnableTable`, `usp_DisableTable`, `usp_AdvanceCapture`, `usp_SetAgentPaused`, `usp_Cleanup`, the LSN functions, `fn_health`, a generated change table, trigger and reader function per instance) and enables exactly the instances in the registry. `seed/13-mycroft.sql` holds the registries (nine sources, 44 captured columns, 10 metrics, 28 monitors, the first version of six, their dependencies, ten settings, four permissions). `db/reset-manifest.json` is the one list of reset steps (`reset-db.ps1` reads it, `run-all.sql` lists it, `db:check` compares them). `02-verify.sql` gains the Mycroft checks, `03-roles.sql` the grants, `db/fixtures/mycroft-capture-fixture.sql` the capture checks (`docs/kpi-fixtures.md` section 45), `src/gates/mycroftCapture.test.ts` the allow-list guard.
- **Changed from the plan:** (1) The rules table is `mycroft.MonitorRule` (and `MonitorRuleVersion`, `MonitorRuleDependency`): RULE is a reserved word in T-SQL, so the plan's `Rule` would need brackets in every query. (2) Two tables beyond the plan's list: `EventProcessing` (BP 13: the inbox stays immutable, processing state is separate) and `MonitorRuleDependency` (the planner's source-to-rule map); `MetricDataset` was already implied by the plan's "+MetricDataset". (3) The capture allow-list is data in the registry, and the install script reads it, so there is one list; the plan had the script name the tables. (4) `DataQualityResult` also captures `EvaluatedAtUtc` (the result's own time; the plan's column list lacked it). (5) The fixture uses two throwaway tables and real commits through the same enable procedure instead of a rolled-back transaction: commit visibility cannot be shown inside one rolled-back transaction. (6) The update mask is decided by comparing the before and after values of each captured column (not by `COLUMNS_UPDATED()`), and an update that changes no captured column is not captured. (7) The reader function is capped at the agent's watermark whatever the caller passes. (8) The filtered unique indexes use `IN (...)` over states (`UX_MyFinding_Live`); if your server refuses that, the run stops at `01-schema.sql` and says so. (9) `PermissionCodes` in C# does not get the four new codes until M2 (no endpoint uses them yet).
- **Verified for M1 (the plan's "Verify" item):** the four Appendix A tables marked * all exist (`dw.FactRenewalEvent`, `FactForecastLine`, `FactCashApplication`, `FactPartnershipObligation`, `db/01-schema.sql:357,439,415,515`), so LEAS-006, FIN-004 and PART-001 stay Supported and FIN-006 stays Partial (only applied cash exists). `dw.DimLeaseStage` holds LEAD, QUALIFIED, TOUR, APPLICATION_STARTED, APPLICATION_SUBMITTED, APPROVED, LEASE_OFFERED, EXECUTED (terminal) and WITHDRAWN (terminal), so the LEAS-001 starting service levels cover the four stages an application can age in. Work order priorities are LOW, MEDIUM, HIGH, CRITICAL and statuses OPEN, IN_PROGRESS, ON_HOLD, COMPLETED, CANCELLED.
- **Run this:** `./db/reset-db.ps1` (full; it now ends with the capture install and prints the step times), read the `02-verify.sql` output (every Result PASS, including the new Mycroft rows), then `sqlcmd -S <server> -d <database> -E -C -b -I -i db/fixtures/mycroft-capture-fixture.sql` (every Result PASS), then the manual check in SSMS: `DECLARE @k BIGINT = (SELECT MIN(WorkOrderKey) FROM dw.FactWorkOrder WHERE StatusCode = N'OPEN'); UPDATE dw.FactWorkOrder SET StatusCode = N'ON_HOLD' WHERE WorkOrderKey = @k; UPDATE dw.FactWorkOrder SET StatusCode = N'OPEN' WHERE WorkOrderKey = @k; EXEC cdcsim.usp_AdvanceCapture; SELECT Operation, UpdateMask, StatusCode FROM cdcsim.mycroft_FactWorkOrder_CT ORDER BY RowVer;` which should show four rows (operations 3, 4, 3, 4, each with mask 8, StatusCode being captured column 4) and leaves the work order as it was. No `dotnet` step in M1. On the hosted database use `./db/reset-db.ps1 -Remote` (roles are skipped there, as before).

### M2: capture engine, worker host, inbox (C#)

- `Mycroft/Capture/`: `Lsn`, `IChangeCaptureProvider`, `SimulatedCaptureProvider` + `SimulatedCaptureAgent`, `SqlServerCdcProvider` (unit-tested against recorded rows), `CaptureWorker` (lease, bounded interval, checkpoint after durability, gap detection to `HistoryIncomplete`), `EventNormalizer` (registry-driven, quarantine on unknown shape), `IdempotencyKey`.
- `Mycroft/Hosting/`: the supervisor, heartbeats, `WorkerOptions`, the stage base class with signals, back-off and poison handling; `Mycroft:Enabled`; `IDemoResetGate` (a no-op until M7).
- `Data/Mycroft*Store.cs` (Dapper), `Services/MycroftSourceService.cs`, `Endpoints/MycroftAdminEndpoints.cs`: `GET /admin/mycroft/overview|sources|events|quarantine`, `POST …/capture/pause|resume` (simulated provider only), all `ADMIN.DATA` (writes `MYCROFT.ADMIN`, audited).
- Client: the Mycroft tab with **Sources** and **Events** screens only (tab wiring needs `WorkspaceCatalog`, `tabs.ts`, `notificationLink` untouched). Mycroft art in headers and empty states.
- **Tests:** fake provider for ordering, duplicates, restart between persist and checkpoint, gap, schema drift, poison, burst; the worker host starts and stops cleanly; identifier-exposure and "no free-text column captured" guards.
- **Run this:** `dotnet build`, `dotnet test`; run the API; in SSMS update an application row; watch it arrive in Events within seconds; pause the agent, update again, confirm lag grows, resume.
- **Exit:** a change made in SSMS appears as one normalised event; restart mid-batch yields no duplicates; pausing and resuming behaves.
- **Shipped (M2):** `server/CampusInsights.Api/Mycroft/`: `Capture/` (`Lsn` a 10-byte ordered value; `CaptureModels` with `IChangeCaptureProvider` and `ISimulatedCaptureControl`; `ChangeRows` maps a row and decodes update masks, integer or byte; `ChangePairing` joins the two rows of an update; `EventNormalizer` and `CaptureRules` are pure; `SimulatedCaptureProvider` reads `cdcsim`; `SqlServerCdcProvider` uses the documented CDC functions and is **not run against a live instance**; `MycroftCaptureStore` writes events, quarantine and checkpoint in one transaction; `CaptureCycle`; `CaptureWorkers` holds `CaptureWorker` and `SimulatedCaptureAgentWorker`), `Hosting/` (`StageWorker` base with heartbeat and back-off, `HostStore` for leases and heartbeats, `IDemoResetGate` as a no-op), `MycroftOptions` (`Mycroft:Enabled`, `Mycroft:Capture:*`), `MycroftHealth`. Admin: `Data/MycroftAdminStore.cs`, `Services/MycroftAdminService.cs`, `Endpoints/MycroftAdminEndpoints.cs` (`GET /admin/mycroft/overview|sources|events|quarantine` need `ADMIN.DATA`; `POST /admin/mycroft/capture/pause|resume` also need `MYCROFT.ADMIN`, are audited to `mycroft.AdminAudit` and `audit.AuditEvent`, and answer 409 unless the capture is the simulation). The four Mycroft permissions are now in `PermissionCodes`. Client: a Mycroft tab for the data administrator (`WorkspaceCatalog` tab `mycroft`, `DATA_ADMIN` workspace version 2, route `/mycroft`, tab icon Radar) with `features/mycroft/`: the overview (capture, agent, counts, workers, a pause and resume button), the Sources table with each source's checkpoint and captured columns, and `/mycroft/events` (accepted events with source and kind filters, and the quarantine). Screens poll every 5 seconds until the hub arrives in M5. Winston page catalogue and tips have entries for both pages. Tests: `MycroftCaptureTests` (Lsn, masks, pairing, normalising, gap rule, back-off, and the capture cycle over fakes: events and checkpoint, a replay adds nothing, a burst larger than a batch, a cut inside an update, a gap, schema drift, a lease held elsewhere, a bad row, a paused source), `MycroftAdminApiTests` (permissions, payloads, no internal key, audited pause and resume, 409 without the simulation), `src/features/mycroft/logic/mycroftModel.test.ts`. Fixtures: `docs/kpi-fixtures.md` section 46.
- **Changed from the plan (M2):** (1) One `CaptureWorker` reads every source in turn and takes a lease per source (`capture:<instance>`), instead of one worker per instance; the lease still stops a second API instance reading the same source. (2) The supervisor is the `StageWorker` base class: each stage records its own heartbeat and backs off on failure, so there is no separate supervisor service. (3) The connection-cap semaphore (12 of 100) is not built; the capture stage opens short connections one at a time. It moves to M6 with the load check. (4) A checkpoint is the LSN last fully accounted for; a finished read moves it to the end of the window, and a read cut at the batch limit moves it only to just below the first update whose second row was not read (`ChangePairing`). A single change wider than eight batches is quarantined. (5) Update rows are paired by the source row key in the simulation and by sharing an LSN in real CDC, which has no row key; the key never leaves the server. (6) A source with no checkpoint starts from the current window: history before it was registered is not replayed. (7) A capture gap writes one `Capture.GapDetected` event (category MycroftOperationalStateChanged) and marks the source HISTORY_INCOMPLETE; clearing it is an administrator action in M8. (8) `Jobs:*`-style switch: `Mycroft:Enabled` off means no worker is registered (the test factory sets it off). (9) The sources registered in the database are read for the configured provider code only, so switching to real CDC also means registering the sources as `SQL_CDC` (M15).
- **Run this (M2):** `dotnet build server/CampusInsights.sln` then `dotnet test server/CampusInsights.sln` (new: `MycroftCaptureTests`, `MycroftAdminApiTests`; nothing in this part has been compiled by Claude, so expect to fix compile errors first). The database needs no new step beyond M1's reset (the registry seed and `mycroft-capture-sim.sql` are already in it). Then run the API (`dotnet run --project server/CampusInsights.Api`) and sign in as the data administrator: the Mycroft tab shows the Capture and Capture agent workers running. In SSMS run `DECLARE @k BIGINT = (SELECT MIN(WorkOrderKey) FROM dw.FactWorkOrder WHERE StatusCode = N'OPEN'); UPDATE dw.FactWorkOrder SET StatusCode = N'ON_HOLD' WHERE WorkOrderKey = @k;`, and within a few seconds one `Work order updated` event appears under Events, with `StatusCode` as the changed column; put it back with `UPDATE dw.FactWorkOrder SET StatusCode = N'OPEN' WHERE WorkOrderKey = @k;` (a second event). Press Pause capture agent, repeat an update, and the page shows changes waiting and a growing age while Events stays still; press Resume and it catches up. Stop and restart the API during a burst (for example a multi-row update) and check the event count does not double.

### M3: rule engine, findings, audience, delivery by polling

- `Mycroft/Rules/`: `IRuleEvaluator`, registry, dependency planner, `Planner` and `Evaluator` pools, evaluation queue, coalescing, test clock. `Mycroft/Findings/`: lifecycle rules (pure, in `Domain/` like `Lifecycle.cs`), dedupe, hysteresis, evidence, history, **audience resolution** through `app.fnAllowedProperty`, bell projection into `app.AppNotification` (type `MYCROFT_FINDING` added to `notificationLink.ts`).
- Rules: **LEAS-001** stage aging (stage SLA parameters, per-application finding, property roll-up) and **OPS-001** critical work-order aging. Both with fixtures in `kpi-fixtures.md` and `*Parameters` (untuned).
- Endpoints: `GET /mycroft/findings`, `/findings/{id}`, `/findings/{id}/evidence`, `POST …/acknowledgements` (the finding screen lands in M5); admin Findings and Rules lists.
- **Tests:** the full BP 14.1 matrix for both rules, audience and scope tests (a property manager sees only their property; a user without the grant sees nothing), idempotent re-delivery, dismissal never closes.
- **Run this:** `dotnet test`; SQL-only check that two findings exist after the manual change from M2 (a query is provided).
- **Exit:** an SSMS change that breaches LEAS-001 produces one finding, one bell item per authorised person and a recovery when reversed.

- **Shipped (M3):** `Mycroft/Rules/` (`RuleModels` with `IRuleEvaluator`, `EvaluatorRegistry`, the signature and parameter helpers; `StageAging` and `WorkOrderAging` pure; `Evaluators`; pure `PlannerRules`; `MycroftRuleStore` Dapper claims with `UPDLOCK, READPAST`; `PlannerWorker` and `EvaluatorWorker` on the M2 `StageWorker`), `Mycroft/Findings/` (`FindingRules` lifecycle and `TrustGate`, `AudienceRules`, `FindingEngine`, `MycroftFindingStore` one transaction per change: finding, evidence, history, audience, bell item, delivery, change feed), `Data/MycroftFindingReadStore.cs`, `Services/MycroftFindingService.cs`, `Endpoints/MycroftFindingEndpoints.cs`: `GET /mycroft/findings`, `/{id}`, `/{id}/evidence`, `POST /{id}/acknowledgements` (`MYCROFT.READ`; scope re-checked in SQL and the evaluator permission on every read, 404 otherwise) and `GET /admin/mycroft/findings`, `/rules` (`ADMIN.DATA`). Seed 13 activates LEAS-001 and OPS-001. Client: Findings and monitors screen at `/mycroft/findings`, `MYCROFT_FINDING` bell link to `/alerts`, tips and Winston page entry. Check: `db/fixtures/mycroft-findings-check.sql`. Fixture: `docs/kpi-fixtures.md` section 47.
- **Changed from the plan (M3):** (1) LEAS-001 is per application only: the property roll-up and `minimumAgedApplications` are not built. (2) Recovery sends no new bell item; only people newly added to the audience are notified, on opening or worsening. (3) Muting by person is not built (no mute table yet). (4) A recovered dataset re-evaluates through the scheduled scan, not a dataset event. (5) There is no separate baseline procedure: each monitor's first full-scan run is the baseline. (6) The finding screen lands in M5, so the bell item opens `/alerts`. (7) Rules are activated in seed 13 instead of a new script. (8) OPS-001's condition is constant (`OPEN`), so a priority change updates the same finding.
- **Run this (M3):** `dotnet build server/CampusInsights.sln` then `dotnet test server/CampusInsights.sln` (new: `MycroftRuleTests`, `MycroftEngineTests`, `MycroftFindingApiTests`; nothing in this part has been compiled by Claude, so expect to fix compile errors first). Database: `./db/reset-db.ps1` (seed 13 now activates the two rules), or on an existing database run `UPDATE mycroft.MonitorRule SET StateCode=N'ACTIVE' WHERE RuleCode IN(N'LEAS-001',N'OPS-001');` and `UPDATE v SET StateCode=N'ACTIVE' FROM mycroft.MonitorRuleVersion v JOIN mycroft.MonitorRule r ON r.MonitorRuleKey=v.MonitorRuleKey WHERE r.RuleCode IN(N'LEAS-001',N'OPS-001') AND v.VersionNumber=1;`. Then start the API (`Mycroft:Enabled` true), wait a minute for the baseline, make a breaching change in SSMS (set an open work order to CRITICAL with an old opened date), wait a minute, and run `db/fixtures/mycroft-findings-check.sql`: expect one OPENED finding and a bell item per authorised person; reverse the change and expect RECOVERED. Sign in as an operations person and open the bell, and as the data administrator open Mycroft, Findings and monitors.

### M4: the administrator's workspace, Simulator, Activity (first end-to-end demo)

- **Navigation:** the Mycroft and Winston tabs for `DATA_ADMIN` with Overview (Mycroft) and a first Winston Overview and Capabilities (read-only, from the registries that exist), Activity, Findings, Rules lists, Simulator.
- **Simulator** (`Services/SimulatorService.cs`, `mycroft.usp_Sim_*`, `SimRun`, `Endpoints/SimulatorEndpoints.cs`): scenario catalogue (pure, tested), cards with what-will-change, who-should-hear and a "Watch it ripple" link; scenarios **1 and 2** with Recover.
- **Activity:** the timeline API over inbox, runs, findings, deliveries and admin audit; paging and filters; retention setting.
- **Tests:** scenario catalogue vs rule audience policy (a gate: every "who is told" in the card equals what the audience policy resolves), procedure contract tests, permission and audit tests; `src/gates` for tabs and Winston page entries.
- **Run this:** `./db/reset-db.ps1` (new procedures), `dotnet build`, `dotnet test`; sign in as the administrator, run scenario 1, sign in as the leasing manager and see the bell item.
- **Exit (Demo 1):** scenarios 1 and 2 run and recover end to end, polling delivery (up to the refresh interval; M5 makes it instant).

- **Shipped (M4):** `db/mycroft-simulator.sql` (four procedures run `WITH EXECUTE AS OWNER`: `usp_Sim_StallApplications`, `usp_Sim_RecoverApplications`, `usp_Sim_CriticalWorkOrder`, `usp_Sim_RecoverWorkOrder`; in the reset manifest after the capture script, dropped by name by `db:gen`, `EXECUTE` granted to `ci_api` only where they exist) and `mycroft.SimRunItem` (what a run touched, with before-images); `Mycroft/Simulator/SimulatorCatalog.cs` (pure cards and request checks), `Data/SimulatorStore.cs`, `Services/SimulatorService.cs`, `Endpoints/SimulatorEndpoints.cs` (`GET /admin/mycroft/simulator`, `POST .../simulator/runs`, `POST .../runs/{runId}/recover`: `ADMIN.DATA` and `MYCROFT.SIMULATE`, audited in `audit.AuditEvent` and `mycroft.AdminAudit`); the activity timeline (`Mycroft/MycroftActivityRules.cs`, `Data/MycroftActivityStore.cs`, `Services/MycroftActivityService.cs`: `GET /admin/mycroft/activity` and `/activity/summary`) and `GET /admin/winston/overview` (read-only). Client: `/mycroft/activity`, `/mycroft/simulator`, the Overview additions on `/mycroft` (needs attention, findings by state, two 24-hour strips) and the new Winston tab at `/winston` (`DATA_ADMIN` workspace version 3; `features/mycroft/ui/WinstonAdminScreen.tsx`). Winston page catalogue entries and tips for the three routes. Fixture: `docs/kpi-fixtures.md` section 48 and `db/fixtures/mycroft-simulator-check.sql`.
- **Changed from the plan (M4):** (1) Routes are `/mycroft/activity`, `/mycroft/simulator` and `/winston`, not `/admin/mycroft` and `/admin/winston`: the existing Mycroft tab already lives at `/mycroft`. The API paths are under `/admin/mycroft` as planned. (2) The Findings and Rules lists are the M3 page (`/mycroft/findings`); the Overview links to it instead of repeating it. (3) The Winston tab is one read-only page with Overview, Tools, Approved uses, What Winston never does and Limits; usage and budget stay on Data health (a link), and the switches become editable in M8. (4) Procedures live in their own script (`db/mycroft-simulator.sql`), not in `01-schema.sql`, so the schema script stays free of procedures and the drop script can name them. (5) "Who should hear" is resolved from the rule's audience policy at request time instead of a gate comparing text: it cannot drift. A test checks each card's severity against the real rule. (6) The scenario cards do not link to the affected dashboard (the Mycroft findings page and the activity timeline only); that comes with the finding screen in M5. (7) A property is offered for scenario 1 only with usable applications; the procedures refuse (409) when there are none. (8) Activity rows have no per-person detail beyond the display name of a bell item's recipient, and no row addresses itself (only a finding has a public id).
- **Run this (M4):** `./db/reset-db.ps1` (new table and procedures; on an existing database run `db/01-schema.sql`, then `db/mycroft-simulator.sql`, then `db/03-roles.sql`, without a drop), then `sqlcmd -S localhost -d CampusInsights -E -C -b -I -i db/fixtures/mycroft-simulator-check.sql` (every Result PASS), `dotnet build server/CampusInsights.sln` and `dotnet test server/CampusInsights.sln` (new: `MycroftSimulatorRuleTests`, `MycroftSimulatorApiTests`; nothing in this part has been compiled by Claude, so expect to fix compile errors first). Demo 1: start the API, sign in as the data administrator, open Mycroft, Simulator, run scenario 1 for a property (wait about a minute for the baseline if the API has just started), watch Activity and Findings, then sign in as the leasing manager and open the bell; press Recover and watch the finding recover after two readings.

### M5: SignalR and the Winston surface

- Hub, connection registry, token expiry handling, `ChangeFeed` and `GET /mycroft/changes`, CSP and PWA and proxy changes, removal of the probe; client `shared/mycroft/` (connection manager, query invalidation, toast, bell and briefing refresh, reconnect and cursor poll).
- **Finding screen** `/findings/:id` with Acknowledge, Assign, Comment (audited), **Open as action** (prefilled New action dialog, existing service) and Ask Winston; recovery display.
- **Winston:** `MYCROFT_FINDING` briefing items, the `finding_lookup` tool (nine tools; pinned-set test, `about.test.ts` counts and `docs/ai-evaluation.md` updated), page-catalogue entries, a "Mycroft found this" chip on cards that have a live finding.
- **Tests:** hub auth (no token, expired, wrong user receives nothing), hint payload exposure test, cursor catch-up after a dropped connection, finding workflow, Winston tool scope.
- **Run this:** `dotnet build`, `dotnet test`; open two browsers (administrator and leasing manager), run scenario 1, and watch the bell and briefing change without a refresh.
- **Exit:** latency from button press to bell under about five seconds on the test host; with the hub blocked, the cursor poll still delivers.

- **Status: built, awaiting your database step and `dotnet` run (nothing in M5 has been compiled by Claude).**
- **Shipped (M5):** `Mycroft/Live/` (`LiveRules` pure: change kinds, hint names, opaque cursor, who may connect; `MycroftHub` at `/hubs/mycroft` with `MycroftConnections` (closed at the token's `exp`, and on sign-out through `AbortUser`) and a user-id provider on the `sub` claim; `HintWorker` polls `mycroft.ChangeFeed` past the last key it pushed and sends `findingChanged` (finding public id and kind), `notificationCreated`, `briefingChanged` to the person and `adminActivity` to the `mycroft-admin` group). `ConfigureJwtBearer` takes `?access_token=` only under `/hubs`. `Data/MycroftChangeStore.cs`, `GET /mycroft/changes?after=` (opaque cursor, 100 per page, no cursor returns the head), `POST /mycroft/findings/{id}/comments|assignments` (audited; assign needs audience class OWNER, ACTION or ESCALATE and only to someone already in the audience; it moves an open finding to IN_PROGRESS and writes a bell item), `mycroft.FindingNote` (new table), finding detail now carries notes, `you` and `people`. Winston: `finding_lookup` (nine tools; one uuid argument; reads through the person's own finding service; never returns comments), page `finding`, `context.page.findingId`, `FINDING:{id}:{severity}` briefing items. The probe hub, its test and its client are removed. Client: `shared/mycroft/` (`liveModel` pure and tested, `liveState`, `MycroftLive` mounted in the shell, `FoundByMycroft` chip on the property page), `/findings/:findingId` (`features/mycroft/ui/FindingScreen.tsx`), `MYCROFT_FINDING` bell items open the finding, Mycroft admin screens poll every 30 s while live and 5 s while not. Tests: `MycroftLiveTests`, `MycroftWinstonTests`, `liveModel.test.ts`, `chipModel.test.ts`, `findingModel.test.ts`.
- **Changed from the plan (M5):** (1) The notification hint carries no id: bell items have no public id, so the client re-reads the list. (2) The cursor is opaque and starts at the head of the whole feed; it is held in memory only. (3) Capture events do not write to the change feed, so the admin screens keep a slow poll even when live. (4) Spike (b) was never run; the probe is removed as planned, so WebSocket support on the test host is shown by the first real run (the client falls back to server-sent events and long polling by itself). (5) The "Mycroft found this" chip is on the property page only; other cards can mount `FoundByMycroft` the same way. (6) Open as action opens the New action dialog prefilled with a title; it does not link the finding to the action. (7) No CSP change was needed: the hub is same-origin and the app sets no connect-src limit (`pwa.test.ts` keeps `/hubs/mycroft` out of every cache).

### M6: scenarios 3 to 6, trust gate, baseline, self-monitoring (the six events)

- Rules **LEAS-004** (pace gap with persistence; roll-up so a region is not double counted), **FIN-001** (variance against the approved budget; PROVISIONAL for an unclosed month), **DATA-001** (freshness), **DATA-003** (capture lag from the provider's health plus database activity, so a quiet table is not a stalled stream).
- **Trust gate** and re-evaluation on dataset recovery; the baseline procedure and the Re-baseline button; parent finding for the persona views of one condition (pace).
- Scenarios 3 to 6 in the Simulator; scenario 5 reuses `DataOpsService.ChangeAsync` so audit, pipeline run and quality rows stay consistent.
- **Tests:** fixtures for each rule; a test that scenario 4 followed by 5 yields a Qualified finding and recovery reverses it; baseline test (seed state notifies nobody); pause and resume DATA-003.
- **Run this:** `./db/reset-db.ps1`, `dotnet test`, then the walk-through `docs/mycroft-demo-script.md` (written in this part).
- **Exit (Demo 2):** all six scenarios and their recoveries demonstrated; no notification from the seed at start-up.

- **Shipped (M6):** `Mycroft/Rules/PaceShortfall.cs`, `BudgetVariance.cs`, `DatasetFreshness.cs`, `CaptureLag.cs` (pure, untuned `*Parameters`) and four evaluators in `Evaluators.cs` (all scheduled scans; `PropertyScoped` false for DATA-001 and DATA-003, whose findings have no property and are told by role plus permission), `sem.fnPaceRecent` and `sem.fnExpenseMonthToDate`, four simulator procedures (`SlipPace`, `RecoverPace`, `ExpenseOverrun`, `RecoverExpense`; `SimRunItem` widened), the trust gate's live Active to Qualified branch in `FindingRules`, Re-baseline (`Services/RebaselineService.cs`, `POST /admin/mycroft/rebaseline`, typed word REBASELINE, setting `Baseline.ResetAtUtc`), simulator cards 3 to 6 (scenario 5 calls `DataOpsService.ChangeAsync`, scenario 6 the capture pause), client Simulator and Re-baseline card, seed 13 activates the four rules. Tests: `MycroftM6Tests.cs`. Fixtures: `docs/kpi-fixtures.md` section 50, `db/fixtures/mycroft-m6-check.sql`. Walk-through: `docs/mycroft-demo-script.md`.
- **Changed from the plan (M6):** (1) The parent finding for persona views is cut (not built). (2) LEAS-004 compares with last year's pace rather than rolling up by region; each property and term is one finding. (3) DATA-001 trusts the recorded dataset status: a dataset marked CURRENT is never raised for being overdue. (4) DATA-003 uses the provider's pending count and lag, not database activity. (5) Re-baseline is a timestamp setting, nothing is deleted. (6) The existing database needs a reset (`SimRunItem` changed). (7) The connection-cap semaphore from M2 is still not built.
- **Run this (M6):** `./db/reset-db.ps1`; `sqlcmd` `db/fixtures/mycroft-m6-check.sql` and `mycroft-simulator-check.sql`; `dotnet build server/CampusInsights.sln`; `dotnet test server/CampusInsights.sln`; then `docs/mycroft-demo-script.md`.

### M7: reset the demonstration data from the UX

- `DemoResetService` with the manifest, batch splitter and runner, maintenance middleware, `IDemoResetGate` wired to the workers, `GET /demo/status` (anonymous, state only), `POST /admin/demo/reset` and `/admin/mycroft/reset`, hub `demo` messages, the post-reset steps, client danger zone with typed confirmation, progress and the sign-in banner. The Mycroft-only reset using before-images.
- **Tests:** splitter (GO with counts, strings containing "GO"), manifest and script agree, guard matrix (flag off, wrong database, missing permission, wrong phrase, concurrent request), maintenance responses, gate pauses workers; the runner is tested against a fake executor, the real run is yours.
- **Shipped (M7):** `Domain/DemoResetRules.cs` (pure: phrases RESET DEMONSTRATION and RESET MYCROFT, the guard order, manifest reading and plan, the sqlcmd-style `GO` splitter with counts, the directive check, the cooldown), `Data/DemoResetStore.cs` (`EmbeddedResetScripts`, `SqlResetExecutor`, `DapperDemoResetStore`), `Services/DemoResetService.cs` (singleton; the status in memory), `MycroftResetService.cs`, `DemoMaintenanceMiddleware.cs`, `DemoOptions.cs`, `Endpoints/DemoResetEndpoints.cs` (`GET /demo/status` anonymous; `POST /admin/demo/reset` `ADMIN.DATA` + `ADMIN.DEMO`, answers 202; `POST /admin/mycroft/reset` `ADMIN.DATA` + `MYCROFT.SIMULATE`), `Mycroft/Hosting/DemoResetGate.cs` (the real gate: workers enter before each tick, the reset closes it and waits up to 15 seconds for ticks in progress; `StageWorker` uses it for the tick and the heartbeat), the scripts embedded from `db/` by the csproj, client `shared/demo/` (`resetStatus.ts`, `useDemoStatus`, `DemoResetBanner` on the sign-in page) and `features/mycroft/ui/DemoResetCard.tsx` (the danger zone at the foot of the Simulator). Tests: `MycroftResetTests.cs`, `src/shared/demo/resetStatus.test.ts`.
- **Changed from the plan (M7):** (1) The full reset answers 202 and runs in a background task; the screen polls `/demo/status`. A web request would time out. (2) No hub `demo` messages: the anonymous status poll is the one progress channel, so a client with no connection (the sign-in page) sees the same thing. `HintWorker` instead restarts from the new change-feed head when the gate's generation moves. (3) The status is held in memory, not in `mycroft.DemoReset` (the reset drops it); the table gets one row at the end of a successful reset, and the extended-property failure marker was not built, so a restarted API forgets a failed reset and `db/reset-db.ps1` stays the way back. (4) The verify script is not run in-app (it only prints), and `03-roles.sql` runs only with `Demo:ResetIncludeRoles` (it needs rights a shared host does not give). (5) Every file is read and checked for sqlcmd-only directives before anything is dropped, so a missing script stops the reset while the data is still there. (6) The Mycroft-only reset undoes open Simulator runs through the Simulator's own recovery (the run items hold the before-values) rather than reading the change tables; it keeps `SimRun` history, registries, rules, settings and capture checkpoints. (7) A one-minute cooldown after any reset (`DemoResetRules.CooldownSeconds`, untuned). (8) Other hosted services (export jobs, the hourly exception rules) are not behind the gate; during a rebuild their errors are logged and they carry on at the next tick. (9) Connection pools are cleared at the end, but a request already in flight when the reset starts can fail; the maintenance answer covers everything after.
- **Run this (M7):** `dotnet build server/CampusInsights.sln` then `dotnet test server/CampusInsights.sln` (new: `MycroftResetTests`; nothing in this part has been compiled by Claude, so expect to fix compile errors first; the build now embeds every file of `db/*.sql` and `db/seed/*.sql`). No database step. Then the drill on a disposable or demonstration database: set `Demo:ResetEnabled` to true (`dotnet user-secrets set "Demo:ResetEnabled" "true" --project server/CampusInsights.Api`), run the API and the app, sign in as the data administrator, open Mycroft, Simulator. (1) Run scenario 1, then press Reset Mycroft state (type RESET MYCROFT): the run is undone, Findings and Events are empty, you stay signed in, and the scan after the re-baseline raises nothing. (2) Press Reset all demonstration data (type RESET DEMONSTRATION): the bar moves, other tabs show the rebuilding message and sign-in shows the banner; note the time (`reset-db.ps1` prints the same steps for comparison); when it says rebuilt, Go to sign-in, sign in again, and the Mycroft tab shows workers running and no findings. (3) Guards: with the flag off the button is disabled and the server says 409; a second press during a run says 409; a press within a minute of the end says 429. (4) Failure drill on a disposable database only: stop SQL Server or revoke DROP rights mid-way and confirm the page names the failed step and `db/reset-db.ps1` recovers it. Record the duration and what the hosted database allowed in D5 below.
- **Exit:** a full rebuild from the browser ends with a working sign-in and a clean baseline; a guard refusal for each unmet condition.

### M8: administrator completion

- **Mycroft:** Configuration (effective settings with source, editable subset in `mycroft.Setting` with audit, kill switches), Delivery, event Replay (admin, audited, never resends notifications), Findings detail with audience and delivery rows, Rules detail.
- **Winston:** Switches over `IRuntimeSettings` (so `Winston:Enabled|DisabledKinds` can be changed live), Usage and budget, Briefing and outcomes, Evaluation; Data health's Winston panel links here.
- **Docs:** runbooks `docs/runbooks/mycroft-*.md` (capture stopped, backlog, hub unavailable, reset failed, AI over budget), `docs/data-classification.md` (hint payloads, AI payload class), `docs/production-readiness-review.md` rows, About-site statement of what exists (counts gated).
- **Exit:** the administrator can review how Mycroft and Winston are configured and what Mycroft did in the last 24 hours without leaving the two tabs. **Stop and review the slice.**
- **Shipped (M8):** `Domain/MycroftAdminRules.cs` (pure: the editable settings catalogue, value checks, effective value and source, Winston overlay, stage pause, replay rule, the evaluation-set description), `Data/RuntimeSettingStore.cs` and `Services/RuntimeSettings.cs` (`IRuntimeSettings`: `mycroft.Setting` laid over configuration, 3 second cache, never fails closed), `Services/MycroftConfigService.cs`, `Data/MycroftConsoleStore.cs` and `Services/MycroftConsoleService.cs`, `Endpoints/MycroftConsoleEndpoints.cs` (`GET|PUT|DELETE /admin/mycroft/configuration[/{code}]`, `GET /admin/mycroft/delivery`, `POST /admin/mycroft/events/{id}/replay`, `GET /admin/mycroft/findings/{id}` and `/rules/{code}`, `GET /admin/winston/briefing|evaluation`; reads `ADMIN.DATA`, changes also `MYCROFT.ADMIN`, audited). Every Winston endpoint now reads its switches through `IRuntimeSettings`, and `StageWorker` skips a paused stage. Client: `features/mycroft/ui/MycroftConfigScreen|MycroftDeliveryScreen|MycroftRuleScreen|MycroftFindingAdminScreen|SettingControl.tsx`, a Replay button on Events, links from the findings table, and the Winston tab (Switches, Usage and budget, Briefing and outcomes, Evaluation); `WinstonUsePanel` moved to `shared/winston/`. Docs: five `docs/runbooks/mycroft-*.md`, the Mycroft section of `data-classification.md`, readiness rows, fixtures section 52, an About statement. Tests: `MycroftConsoleTests.cs`, `consoleModel.test.ts`.
- **Changed from the plan (M8):** (1) No schema change: `mycroft.Setting` and `mycroft.AdminAudit` already existed, so there is no database step. (2) The editable subset is only what the running code reads live: Winston's master switch and disabled kinds, and a pause for each of Capture, Planner, Evaluator and Delivery. Poll intervals, provider and batch sizes stay read-only (they need a restart) and are shown with their source. The simulated agent keeps its own pause button. (3) Winston's "briefing kinds" switch is not built: the briefing has no per-kind switch in code to flip; the section shows outcome counts and the starting values instead. (4) The Rules section is a detail page per monitor (versions, thresholds, dependencies, latest checks, findings by state) reached from the monitors table, not a separate tab; editing waits for M10. Findings detail is likewise a page reached from the findings table. (5) The evaluation section describes the set and how to run it; the application records no run, so it says so. (6) Replay re-plans checks only; it can never send a notification because notifications are written by the finding engine, and only for people newly added to a finding's audience, so a replay that reaches the same result tells no one. (7) The AI tab and Mycroft model spend are M9. (8) The About statement changes the Mycroft concept from Proposed to Partly built, in words with no counts.
- **Run this (M8):** `dotnet build server/CampusInsights.sln` then `dotnet test server/CampusInsights.sln` (new: `MycroftAdminRulesTests`, `MycroftConsoleApiTests`; nothing in this part has been compiled by Claude, so expect to fix compile errors first). No database step. Then by hand: Winston tab, Switches: switch Winston off, ask a question from another account (503), switch it on; Configuration: pause Planner, run Simulator scenario 1, confirm the events wait, resume and see the finding; Delivery after a scenario; Events: replay a FAILED or SKIPPED event if there is one; open a finding and a monitor from the Findings table. Confirm `SETTING_CHANGED`, `SETTING_CLEARED` and `EVENT_REPLAYED` in Activity.

### M9 to M15 (outline; re-planned after the review)

| Part | What | Notes |
|---|---|---|
| M9 | **Claude narrative and digests** (AI-N, AI-D): `IMycroftModel` (Claude and offline template), forced-tool JSON, number and wording validation, `FindingNarrative`, `AiRun`, budgets and breaker, the AI tab, golden set | Delivered text upgrades in place via a hint |
| M10 | **Rule lifecycle:** versions, Draft → Testing → Shadow → Approved → Active → Paused, 4-eyes threshold edits, shadow findings, feedback (useful, not useful, incorrect), quality measures (BP 16.2) | Never auto-tunes from dismissals |
| M11 | **Rule waves** (Appendix A): leasing, finance, operations, data trust; parent and child findings (EXEC-001); persona audience policies for all 16 roles; coexistence with the legacy engine; escalation | About 16 rules |
| M12 | **AI analyst, triage assist, rule drafter** (AI-A, AI-T, AI-R) with deterministic verification and promotion | The agentic step |
| M13 | **Opportunity intelligence**, daily and weekly digests, quiet hours, preferences, escalation timers | BP 17 |
| M14 | **Outbox domain events**, replay and re-baseline tooling, retention cleanup, scenario 7, CAP, PART, VEND, MKT, AUTH rules as data allows | Needs some schema |
| M15 | **Production path:** run the real CDC provider on a CDC-capable instance, enable-CDC script, retention sizing, load and soak (`load:test` extended), accessibility audit, readiness review, runbook drills | The first time `SqlServerCdcProvider` meets a real log |

---

## 11. What has to stay in step (gates and docs)

| Change | Gates and files |
|---|---|
| New endpoints | `docs/CampusInsights_API_OpenAPI…yaml`, API reference, `npm run api:gen`, `api:check`, `IdentifierExposureTests.cs`, `src/gates/identifiers.test.ts` (hub hints, findings, evidence, activity) |
| New tabs and pages | `tabs.ts` and `tabs.test.ts`, `WorkspaceCatalog`, `WinstonPageCatalogue` and `src/gates/winston.test.ts`, `WinstonDestinations` and `winstonLinks.test.ts`, `shared/sections/sectionPlans.ts` and `sections.test.ts`, tips, `quickTasks.ts` if tasks are offered |
| New Winston tool | `AiToolNames.Approved`, `AiTests.cs`, `about.test.ts` counts, `docs/ai-evaluation.md` |
| New bell type | `notificationLink.ts` and its test; briefing label in `shared/winston/briefing.ts` |
| Override and secrets | `Program.cs`, `secretPatterns.mjs`, `scripts.test.ts`, CLAUDE.md |
| SignalR | `vite.config.ts` CSP, dev proxy, `pwa.config.ts` and `gates/pwa.test.ts`, `docs/data-classification.md` |
| Schema and seed | `db:gen`, `db:check`, `db/README.md`, `run-all.sql`, `reset-manifest.json`, `03-roles.sql`, `02-verify.sql` |
| Rules | Fixture section in `docs/kpi-fixtures.md`, untuned constants flagged, scenario-versus-audience gate |
| Tests | `ApiFactory` sets `Mycroft:Enabled=false`, `Demo:ResetEnabled=false`, `Mycroft:Simulator:Enabled` per test |
| Art | `MycroftArt` pose test; contrast check for any new colour (`npm run contrast`) |

---

## 12. Decisions (yours), with my recommendation

| # | Decision | Recommendation |
|---|---|---|
| D1 | Simulate capture with **triggers into shadow change tables** (sees SSMS writes, models LSN, lag, retention) rather than a C# journal | Triggers. A journal cannot show "a write from anywhere is captured" |
| D2 | Schema name `mycroft` (BP 13) instead of `ops.Mycroft*` (FR 18) | `mycroft` |
| D3 | The Simulator writes `dw.*` through narrow `EXECUTE AS OWNER` procedures, not by giving the API login write access | Procedures, demo-gated |
| D4 | Mycroft findings **coexist** with `app.Exception`; an exception can be opened from a finding; no migration now | Coexist; revisit in M11 |
| D5 | Reset runs **in the API** with a shared manifest instead of shelling out to PowerShell | In-API, flag off by default; built in M7. Confirm with the M0 timing and rights spike and the M7 drill |
| D6 | Two new data-administrator tabs (Mycroft, Winston) with sub-sections, rather than more pages under Me | Two tabs |
| D7 | The seed state is **baselined** (no notifications at start; admin sees it) | Yes |
| D8 | SignalR fallback: automatic transport negotiation plus cursor polling, no second real-time mechanism | Yes; decided after the M0 probe |
| D9 | AI-suggested candidate findings are visible to administrators first and promoted by a person; capped at Moderate | Yes (M12) |
| D10 | Single API instance for the demo; scale-out backplane deferred | Yes |
| D11 | One Claude key for Winston and Mycroft, separate budgets, key source shown never the value | Yes |
| D12 | The Simulator's six scenarios as in §9.2 | Confirm or swap (for example a unit-turn readiness card instead of scenario 4) |
| D13 | Show the "Simulated capture" badge on Sources | Yes, for honesty; the layers above remain provider-agnostic |
| D14 | Name of the rail tab for Winston administration: "Winston" (the person-facing `/me/winston` screen stays) | Keep both; routes `/admin/winston` and `/me/winston` |

## 13. Risks

| # | Risk | Mitigation |
|---|---|---|
| R1 | Shared host recycles or idles the app; workers stop | Checkpoint catch-up, idempotent inbox, heartbeat age on screen, keep-alive note; M0 spike |
| R2 | WebSockets not available | Transport negotiation plus cursor polling; the demo is slower, not broken |
| R3 | Trigger write cost or a bulk path bypasses capture | Allow-list of nine tables, documented limits (§4.3), triggers installed after seed |
| R4 | Seed state floods findings | Baseline mode (§6.6) and tests that the seed notifies nobody |
| R5 | In-app reset leaves a broken database | Manifest parity, atomic seed, status text and the script as documented recovery, M0 timing spike, guarded by flag |
| R6 | LLM text states something false or leaks | Structured evidence only, number and wording validation, template fallback, audit, kill switch, golden set |
| R7 | Alert fatigue | Coalescing, dedupe, hysteresis, severity ladder, per-kind mute (existing), shadow mode (M10), no auto-tuning |
| R8 | Two issue systems confuse users | D4: clear labels, link not duplicate, review in M11 |
| R9 | Mycroft load slows the API | Connection cap, stage concurrency limits, load test in M15, Mycroft off switch |
| R10 | Real CDC provider behaves differently from the simulation | It is untested until M15; screens say so; the provider contract and fixtures are the same for both |
| R11 | Query-string token for WebSockets appears in logs | Hub path only, Warning-level logging, short token life, connection closed at expiry |
| R12 | Scope creep from 28 rules and 16 personas | Appendix A ordering; the review after M8 |
| R13 | Demo date moved forward makes seed items look overdue | Scheduled scans use the baseline set; re-baseline control; documented in the demo script |

---

## Appendix A: the monitors in this schema (28 in the Blueprint, 29 in the seed)

Status: **S** supported now, **P** partly (stated), **B** blocked by data (kept NotSupported until the schema grows), * table to confirm in M1.

| Rule | Monitor | Status | Part |
|---|---|---|---|
| LEAS-001 | Application stage aging | S (SLA is new configuration) | M3 |
| LEAS-002 | Stage loop and rework | S | M11 |
| LEAS-003 | Approved application to lease hand-off delay | P (prospect link) | M11 |
| LEAS-004 | Leasing pace shortfall | S | M6 |
| LEAS-005 | Cancellation spike | S | M11 |
| LEAS-006 | Renewal offer coverage | S* (aggregate counts) | M11 |
| LEAS-007 | Concession pressure | S | M11 |
| FIN-001 | Actual versus budget variance | S | M6 |
| FIN-002 | Expense run rate | S (provisional) | M11 |
| FIN-003 | NOI deterioration | S | M11 |
| FIN-004 | Forecast drift and bias | S* | M11 |
| FIN-005 | Receivables aging | S | M11 |
| FIN-006 | Cash application backlog | P* | M14 |
| OPS-001 | Critical work-order aging | S | M3 |
| OPS-002 | Repeat work-order recurrence | P (category and unit proxy, labelled) | M11 |
| OPS-003 | Unit turn readiness | S | M11 |
| OPS-004 | Ready inventory against demand | P | M11 |
| CAP-001 | Project milestone slippage | S | M14 |
| CAP-002 | Capital cost exposure | P (cost statuses) | M14 |
| MKT-001 | Marketing spend to funnel | P (first-source attribution) | M14 |
| VEND-001 | Vendor concentration | P (spend is completed work orders) | M14 |
| PART-001 | Partnership obligation due and evidence | S* | M14 |
| EXEC-001 | Cross-domain risk concentration | S (derived from findings) | M11 |
| ACT-001 | Important action overdue | S (overlaps existing escalation; coordinate) | M11 |
| DATA-001 | Dataset freshness | S | M6 |
| DATA-002 | Critical data-quality failure | S | M11 |
| DATA-003 | Capture lag or stall | S (provider health) | M6 |
| DATA-004 | Checkpoint or retention gap | S (simulated retention) | M14 |
| AUTH-001 | Unexpected role or scope expansion | S (roles, grants, audit) | M14 |

## Appendix B: personas to roles

P01 Executive, P02 COO, P03 Finance, P04 Asset manager, P05 Regional manager, P06 Property manager, P07 Leasing manager, P08 Analyst, P09 Marketing, P10 Partnership, P11 Facilities, P12 Procurement, P13 Development, P14 Investor reporting, P15 Data administrator, P16 Legal and risk are the `PersonaCode` values already seeded on `app.Role`; audience policies name roles, and persona views are templates keyed by role. Persona never widens scope.

## Appendix C: configuration (proposed)

```json
"Mycroft": {
  "Enabled": true,
  "Capture": { "Provider": "Simulated", "PollMs": 2000, "AgentTickMs": 1500, "RetentionMinutes": 4320 },
  "Coalesce": { "Ms": 2000 },
  "Workers": { "Evaluator": { "Count": 4 }, "Delivery": { "Count": 2 }, "Ai": { "Count": 2 } },
  "Scans": { "AgingMinutes": 0.5 },
  "Simulator": { "Enabled": true },
  "Ai": { "Enabled": true, "DailyTokens": 400000, "Models": { "Narrative": "claude-haiku-5-5", "Analyst": "claude-sonnet-5-5" } }
},
"Demo": { "ResetEnabled": false }
```

All values are untuned starting points (CLAUDE.md "Keep in step"); production values are larger (poll 5 to 15 s, coalesce 1 to 5 min, aging scan 15 min, per BP 4.9).
