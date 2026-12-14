# Mycroft and the language model (Mycroft)

**You know:** someone asks what happens when Mycroft's language model runs out of budget or is unavailable.

**Check**
1. Mycroft does not call the model yet. Detection, findings, audience and delivery are code and data only, so nothing here depends on a key or a budget.
2. Winston does use the model, with limits per person and overall: if Winston answers offline or says it has reached a limit, follow `ai-unavailable-or-over-budget.md`.
3. Winston, Switches and Usage and budget show whether Winston is on and how it is used.

**Do:** nothing to do for Mycroft. When Mycroft narrative arrives (plan part M9), this runbook gains its own steps: findings keep their fixed text, only the plain-words narrative falls back, and a spend limit never stops a finding from being raised or delivered.

**Confirm:** Mycroft findings still open and deliver with no key set.

**Practice:** remove the key (`ANTHROPIC_API_KEY` and `Ai:ApiKey`), run a Simulator scenario and confirm the finding is raised and delivered as usual.
