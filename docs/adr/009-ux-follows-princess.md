# ADR-009: The UX follows `princess`

- Status: Accepted
- Date: 2026-12-06
- Phase: 0 (built in Phase 4a and 4b)

## Context

The product owner likes the `princess` UX and wants the same overall design for sign-in, app structure and the phone, tablet and desktop approach. The persona wireframes describe a shell (header, context bar, primary navigation, trust indicators) but not the interaction details.

## Decision

Reuse the `princess` patterns: the sign-in page structure, the app frame (skip link, sticky top bar with Help, phone bottom tab bar, desktop left rail from 1024px, coloured tab areas, `PageHeader` with one `h1` and Back, focus and announcement on each route change), the card, pill-button and field components, the themes, text sizes and reduced-motion handling, and the skeleton, empty and error states. Persona workspaces replace journey stages as the source of each user's tab set. Campus Insights adds a context bar and data-dense widgets, held to the same accessibility rules. Details are in `docs/implementation-plan.md` section 3.1.

## Consequences

Before building a screen, read the matching `princess` file and reuse its pattern. Visual changes that depart from `princess` need a note in `docs/design-language.md`. Sign-up, forgotten-password and emailed-code flows are not built unless asked for.
