# Assistant unavailable or over budget

**You know:** the Assistant screen says "Offline assistant", or answers "you have reached your allowance". `GET /api/v1/ops/ai-usage` (ADMIN.DATA) shows counts per day.

**Not a fault:** with no key configured the assistant answers from the deterministic offline router over the same tools. That is by design; dashboards are unaffected.

**Check**
1. Is a key set? `Ai:ApiKey` in user-secrets, or `ANTHROPIC_API_KEY`. Never put it in a tracked file; `npm run secrets:check` and CI's gitleaks job guard this.
2. Is `Ai:Enabled` true? Is `Ai:Model` a current model id?
3. Provider outage or refusal: the orchestrator already falls back to the offline answer and marks the mode.
4. Budget: limits are in `Domain/AiPolicy.cs` (`AiLimits`). Raising them is a code change and a conscious decision.

**Do:** set the key and restart; wait for the provider; or leave the offline assistant on.

**Confirm:** ask "What is leased occupancy?" and check the mode label on the answer.
