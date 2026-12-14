# ADR-017: The hybrid AI boundary: Claude explains, suggests and proposes; code decides

- Status: Proposed (becomes Accepted when you confirm D9 and D11)
- Date: 2026-12-14
- Phase: Mycroft M0 (`docs/mycroft-plan.md`)

## Context

Winston already has governed, read-only tools and labelled answers (Phase 14). Mycroft adds an always-on engine where a model could, if allowed, fire rules, set severity or widen who sees a number.

## Decision

A model may **narrate**, **digest**, **suggest** and, later, **propose** candidates; it may never fire a rule, set severity, choose the audience, decide trust, deduplicate, resolve a finding, change business data or write SQL. Every capability has an offline equivalent, a kill switch, a budget and an audit row (`mycroft.AiRun`: counts, hashes and outcomes, never the prompt or the answer). Prompts are built from a typed evidence object, never from table text; resident and applicant personal data are excluded; every number in generated text must appear in the evidence; structured output (a forced tool call plus schema validation) is used wherever output drives state. Candidates from the analyst are recomputed by a deterministic checker, capped at Moderate and promoted by a person. The key resolves in one order for both products: the committed-empty `RemoteAnthropicApiKeyOverride` constant, then `Ai:ApiKey`, then `ANTHROPIC_API_KEY`, through one `IClaudeClientFactory`; screens show where the key comes from, never the value. Autonomy stops at level 2 (observe, recommend, prepare).

## Consequences

With no key, an exhausted budget or an open circuit breaker, everything still works through templates. The user-facing name is Winston, never "AI" or "language model". A golden evaluation set (a fake model in CI) keeps the guardrails honest.
