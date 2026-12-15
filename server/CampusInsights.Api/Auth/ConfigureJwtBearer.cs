using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Auth;

/// <summary>Reads the signing key from <see cref="JwtOptions"/> at first use, so configuration added late (user-secrets, tests) is honoured.</summary>
public sealed class ConfigureJwtBearer(IOptions<JwtOptions> jwt) : IConfigureNamedOptions<JwtBearerOptions>
{
    public void Configure(JwtBearerOptions options) => Configure(JwtBearerDefaults.AuthenticationScheme, options);

    public void Configure(string? name, JwtBearerOptions options)
    {
        if (name != JwtBearerDefaults.AuthenticationScheme) return;
        var o = jwt.Value;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = o.Issuer,
            ValidAudience = o.Audience,
            IssuerSigningKey = TokenService.KeyFor(o),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            NameClaimType = Claims.Subject,
            RoleClaimType = Claims.Role,
            ClockSkew = TimeSpan.FromSeconds(30),
        };
        options.Events = new JwtBearerEvents
        {
            // A browser cannot set a header on a WebSocket or event-stream request, so the real-time hub (and only the hub) may carry the access token in the query string.
            OnMessageReceived = ctx =>
            {
                var token = ctx.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && ctx.HttpContext.Request.Path.StartsWithSegments("/hubs", StringComparison.OrdinalIgnoreCase)) ctx.Token = token;
                return Task.CompletedTask;
            },
            // The token alone is not enough: the user must still exist and be active, and the session must not have been ended since the token was issued.
            OnTokenValidated = async ctx =>
            {
                if (ctx.SecurityToken is not JsonWebToken token || !Guid.TryParse(token.Subject, out var id))
                {
                    ctx.Fail("invalidToken");
                    return;
                }
                var users = ctx.HttpContext.RequestServices.GetRequiredService<IUserStore>();
                UserRecord? user;
                try { user = await users.FindByPublicIdAsync(id, ctx.HttpContext.RequestAborted); }
                // The caller went away: SqlClient reports a cancelled command as an OperationCanceledException or as a SqlException ("Operation cancelled by user"). Nobody is waiting for the answer.
                catch (Exception ex) when (ctx.HttpContext.RequestAborted.IsCancellationRequested && ex is OperationCanceledException or Microsoft.Data.SqlClient.SqlException) { return; }
                // The user store failed while the caller is still waiting. That is not a bad token, so it must not read as 401 (which makes the client refresh and can end the session): answer 503.
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    ctx.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Auth").LogWarning(ex, "The user store was unavailable while validating a token");
                    ctx.Fail(new AuthStoreUnavailableException());
                    return;
                }
                if (user is null || user.UserStatusCode != UserStatuses.Active) { ctx.Fail("sessionEnded"); return; }
                // Hand the record to CurrentUser so the request does not read the same row again.
                ctx.HttpContext.Items[CurrentUser.ItemKey] = user;
                // The stored time may be rounded, so allow a second either way.
                if (user.SessionsValidFromUtc is { } from && token.IssuedAt.AddSeconds(1) < DateTime.SpecifyKind(from, DateTimeKind.Utc)) ctx.Fail("sessionEnded");
            },
            // 401 and 403 as problem details; the client refreshes silently on 401 and treats 403 as final.
            OnChallenge = ctx =>
            {
                ctx.HandleResponse();
                if (ctx.AuthenticateFailure is AuthStoreUnavailableException)
                    return Problems.Write(ctx.HttpContext, ErrorCodes.Server, "The service could not check your session just now. Try again.", StatusCodes.Status503ServiceUnavailable);
                return Problems.Write(ctx.HttpContext, ErrorCodes.Unauthenticated, "Sign in is required.", StatusCodes.Status401Unauthorized);
            },
            OnForbidden = ctx => Problems.Write(ctx.HttpContext, ErrorCodes.Forbidden, "You do not have access to this.", StatusCodes.Status403Forbidden),
        };
    }
}

/// <summary>The user store failed while a token was being checked. Rendered as 503, never 401.</summary>
public sealed class AuthStoreUnavailableException() : Exception("The user store was unavailable.");
