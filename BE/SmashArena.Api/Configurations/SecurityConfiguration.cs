using System.Text;
using SmashArena.Common.Constants;
using SmashArena.DataAccess.DbContexts;
using SmashArena.DataAccess.Entities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace SmashArena.Api.Configurations
{
    public static class SecurityConfiguration
    {
        public static void AddSecurity(this IServiceCollection collection, IConfiguration configuration)
        {
            collection.AddDefaultIdentity<User>(options =>
                {
                    options.Lockout.MaxFailedAccessAttempts = configuration.GetSection(ConfigKeys.Security.Lockout.MaxFailedAccessAttempts).Get<int>();
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(configuration.GetSection(ConfigKeys.Security.Lockout.DefaultLockoutMinutes).Get<int>());

                    // Identity's digit/upper/lower/symbol rules are kept; only the
                    // minimum length comes from configuration.
                    options.Password.RequiredLength = configuration.GetSection(ConfigKeys.Security.Password.RequiredLength).Get<int>();
                })
                .AddEntityFrameworkStores<MyDbContext>();

            collection.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidAudience = configuration.GetSection(ConfigKeys.Security.Jwt.Audience).Get<string>(),
                        ValidIssuer = configuration.GetSection(ConfigKeys.Security.Jwt.Issuer).Get<string>(),
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(configuration[ConfigKeys.Security.Jwt.Secret]!)),
                        ClockSkew = TimeSpan.FromSeconds(30),
                    };

                    // Browsers cannot set headers on a WebSocket upgrade, so SignalR sends
                    // the token as ?access_token=, accepted on /hubs paths only. Every
                    // other route still requires the Authorization header.
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            var accessToken = context.Request.Query["access_token"];
                            var path = context.HttpContext.Request.Path;

                            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                            {
                                context.Token = accessToken;
                            }

                            return Task.CompletedTask;
                        },
                    };
                });

            collection.AddAuthorization(options =>
            {
                foreach (var permission in Permissions.All)
                {
                    options.AddPolicy(permission, policy =>
                        policy.RequireClaim(RolePolicies.ClaimType, permission));
                }
            });
        }
    }
}
