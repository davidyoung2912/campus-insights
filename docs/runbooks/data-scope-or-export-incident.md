# Data scope misconfiguration or wrong export

**You know:** a person reports seeing a property, report or figure outside their role, or an export or notification reached the wrong person.

**Do first (contain):** remove the access grant (Access screen, ADMIN.ACCESS) or disable the user; delete or revoke the saved view, report job or share. A download re-checks access, so removing the grant stops further downloads.

**Then find out:** `audit.AuditEvent` for the user and time window (sign-ins, denials, exports, report runs, approvals); `GET /ops/request-metrics` for unusual volume; the correlation id from the report. Scope is enforced in SQL through `app.fnAllowedProperty` (and the project, agreement and vehicle functions): check the user's grants and role permissions against `docs/demo-accounts.md`.

**Fix:** correct the grant or the role permission in the seed or by an audited change; add a test that would have caught it (see `IdentifierExposureTests.cs` and the scope tests).

**Tell:** record what was seen, by whom, for how long, and what was done. In a real deployment this follows the organisation's incident process and privacy obligations; the demonstration holds synthetic data only.
