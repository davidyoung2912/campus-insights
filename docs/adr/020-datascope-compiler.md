# ADR-020: DataScope compiles queries from registry fragments

Status: accepted (decision 2 of `docs/datascope-plan.md`, 22 December 2026). Built in DS0.

## Context

Every other read is a fixed, hand-written query. DataScope lets a person rearrange fields and figures, and the number of combinations is too large to write one by one. ADR-004 (Dapper, hand-written parameterized SQL) still holds.

## Decision

| Layer | Rule |
| --- | --- |
| Spec | A typed document of registry codes and member keys. Nothing in it is SQL or names a table or column |
| Registry | `Domain/DataScope/DataScopeRegistry.cs`: each field, part and figure is a hand-written SQL fragment chosen by code |
| Data | One inline function per dataset (`sem.fnDs*`), with fixed columns, joined to `app.fnAllowedProperty` and clipped to the as-of date |
| Compiler | Assembles the fragments, `GROUPING SETS` for subtotals, every value a parameter, one command timeout |
| Ratios | Computed in C# from summed parts, at every level |
| Limits | Named, untuned constants in `DataScopeLimits` |

Scope is inside the function, so no spec can widen it. No user or model supplies SQL.

From DS7 a question in words is read into a spec: by a grammar over the registry, or by a model through one tool, `draft_analysis`, whose arguments are registry codes and member names. A draft is checked like any spec and computes nothing. The model is sent the codes, the member names in the caller's scope and the question.

## Consequences

This is a second pattern beside fixed queries, used only by DataScope. A new dataset is a function, a registry entry and tests. Tests hold that unknown codes are refused, that no client value reaches the SQL text, and that measures agree with the metric registry. Run a security review of this path before DS1 is shown.
