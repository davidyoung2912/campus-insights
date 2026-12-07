# ADR-008: English only

- Status: Accepted
- Date: 2026-12-06
- Phase: 0

## Decision

English (US) only. Strings are kept in typed tables beside the screens that use them, so translation stays possible, but no other language is added or tested.

## Consequences

No translation coverage work. Formatting of dates, numbers and currency still goes through shared helpers so locales can be added later.
