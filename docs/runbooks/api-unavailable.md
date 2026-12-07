# API unavailable

**You know:** every screen shows an error; `GET /health/live` does not return `{"data":{"status":"OK"}}`; the install keeps working offline but shows no figures (the service worker caches the app shell only, never API data).

**Check**
1. Is the process running? `dotnet run` console, or the service manager. A crash at start usually names the missing setting: the API refuses to start without `ConnectionStrings:Default`, `Jwt` or `Auth` settings.
2. `/health/live` fails but the process is up: a proxy or certificate problem. Try the API address directly.
3. `/health/live` passes, `/health/ready` fails: see [sql-unavailable.md](sql-unavailable.md).
4. Many 429 responses: the rate limiter (`RateLimit:RequestsPerMinute`, default 300 per user) is rejecting. Look for a runaway client.

**Do:** fix the setting or restart. Secrets live in user-secrets or environment variables, never a file in git.

**Confirm:** `/health/live` OK, sign in, open a dashboard.
