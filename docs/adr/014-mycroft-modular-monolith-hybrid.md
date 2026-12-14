# ADR-014: Mycroft is part of the modular monolith, hybrid by design

- Status: Proposed (becomes Accepted when you confirm D4, D10 and D11 in the plan)
- Date: 2026-12-14
- Phase: Mycroft M0 (`docs/mycroft-plan.md`)

## Context

Mycroft is the always-on backend intelligence behind Winston: it watches selected data, decides when a business condition exists, keeps a durable finding with evidence, routes it to the people who may see it and tracks recovery. The sources are the three `docs/CampusInsights_Mycroft_*` and agentic AI documents; ADR-005 already chose one modular API with the server owning every number.

## Decision

Mycroft is built **inside the existing API process** as hosted workers (capture, planner, evaluator, scheduler, delivery, narrative, janitor), each with bounded concurrency, its own heartbeat and durable hand-off through SQL Server (a `mycroft` schema). It is not a separate service. A **deterministic spine** decides whether a condition exists, its severity, its audience, its trust and its recovery. Claude works only around the spine (narrate, digest, suggest, later propose candidates that code verifies). Findings coexist with `app.Exception`; one can open the other. One Claude key serves Winston and Mycroft, with separate budgets.

## Consequences

One deployable, one connection string, one authorisation model, so a finding is re-authorised per reader with the same scope functions the dashboards use. Workers share the API's connection pool, so a semaphore caps their use and the load test must show API latency while Mycroft is busy. A host that idles the app stops the workers; the checkpoint catch-up and a visible heartbeat age make that safe and honest. Scale-out (several instances, a SignalR backplane) is a later decision.
