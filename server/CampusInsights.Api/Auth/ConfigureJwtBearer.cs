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
                catch (OperationCanceledException) when (ctx.HttpContext.RequestAborted.IsCancellationRequested) { return; }
                if (user is null || user.UserStatusCode != "ACTIVE") { ctx.Fail("sessionEnded"); return; }
                // The stored time may be rounded, so allow a second either way.
                if (user.SessionsValidFromUtc is { } from && token.IssuedAt.AddSeconds(1) < DateTime.SpecifyKind(from, DateTimeKind.Utc)) ctx.Fail("sessionEnded");
            },
            // 401 and 403 as problem details; the client refreshes silently on 401 and treats 403 as final.
            OnChallenge = ctx =>
            {
                ctx.HandleResponse();
                return Problems.Write(ctx.HttpContext, ErrorCodes.Unauthenticated, "Sign in is required.", StatusCodes.Status401Unauthorized);
            },
            OnForbidden = ctx => Problems.Write(ctx.HttpContext, ErrorCodes.Forbidden, "You do not have access to this.", StatusCodes.Status403Forbidden),
        };
    }
}
