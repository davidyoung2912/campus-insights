# ADR-003: Sign-in follows `princess`, not an external OIDC provider

- Status: Accepted (supersedes the architecture document's OIDC + PKCE requirement)
- Date: 2026-12-06
- Phase: 0 (built in Phase 2a and 4a)

## Context

The documents require an external OpenID Connect provider with Authorization Code + PKCE and forbid a homemade token issuer. The product owner chose a lighter development sign-in that follows `princess`.

## Decision

Sign-in lives in the API, as in `princess`: email and password, PBKDF2-HMAC-SHA512 hashes, a 15-minute JWT access token, a rotating refresh token stored hashed with a family id and sent as an httpOnly cookie, lockout and rate limiting. The 16 demo users from the synthetic catalogue share a demo password. The API validates tokens through the standard JWT bearer path in `ConfigureJwtBearer` (signature, issuer, audience, lifetime). Tokens carry only `sub` and role claims; data scope is always read from the database, never trusted from a token or the client.

## Consequences

It is a demonstration sign-in and the UI says so. A real identity provider later changes configuration in `ConfigureJwtBearer`, not application code. The OpenAPI security scheme stays bearer JWT.
