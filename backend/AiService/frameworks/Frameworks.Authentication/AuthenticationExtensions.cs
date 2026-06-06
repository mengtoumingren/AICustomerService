using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Text;
using Microsoft.OpenApi.Models;
using System.Security.Claims;

namespace Frameworks.Authentication;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddAuthenticationConfig(this IServiceCollection services, IConfiguration configuration)
    {
        if (configuration is IConfigurationBuilder)
        {
            var jwtconfigPath = AppDomain.CurrentDomain.BaseDirectory + "jwtconfig.json";
            if (Path.Exists(jwtconfigPath))
                (configuration as IConfigurationBuilder)?.AddJsonFile(jwtconfigPath, optional: false, reloadOnChange: true);
        }
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = configuration["Jwt:Issuer"],
                ValidAudience = configuration["Jwt:Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:SecretKey"]!)),
                ClockSkew = TimeSpan.FromMinutes(2)
            };
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var loggerFactory = context.HttpContext.RequestServices.GetService<ILoggerFactory>();
                    var logger = loggerFactory?.CreateLogger("Frameworks.Authentication.SignalR");
                    var accessToken = context.Request.Query["access_token"].ToString();
                    var requestPath = context.HttpContext.Request.Path;
                    var hubPath = configuration["SignalR:HubPath"] ?? "/hubs/conversations";
                    var isHubRequest = requestPath.StartsWithSegments(hubPath);

                    if (isHubRequest)
                    {
                        logger?.LogInformation(
                            "SignalR auth request received. Path={Path}, HasAuthorizationHeader={HasAuthorizationHeader}, HasAccessTokenQuery={HasAccessTokenQuery}",
                            requestPath,
                            context.Request.Headers.ContainsKey("Authorization"),
                            !string.IsNullOrWhiteSpace(accessToken));
                    }

                    if (!string.IsNullOrWhiteSpace(accessToken) && isHubRequest)
                    {
                        context.Token = accessToken;
                        logger?.LogInformation("SignalR access_token query applied for path {Path}", requestPath);
                    }

                    return Task.CompletedTask;
                }
            };
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(AiPolicies.PlatformOnly, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireClaim(AiClaimTypes.UserSource, AiUserSources.Platform));

            options.AddPolicy(AiPolicies.ApplicationOnly, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireClaim(AiClaimTypes.UserSource, AiUserSources.Application));

            options.AddPolicy(AiPolicies.PlatformOrApplication, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireAssertion(context =>
                    {
                        var userSource = context.User.FindFirstValue(AiClaimTypes.UserSource);
                        return string.Equals(userSource, AiUserSources.Platform, StringComparison.OrdinalIgnoreCase)
                            || string.Equals(userSource, AiUserSources.Application, StringComparison.OrdinalIgnoreCase);
                    }));
        });

        // 注入 HttpContextAccessor 和 当前用户服务
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();

        return services;
    }

    public static void AddAddSwaggerGenWithSecurity(this IServiceCollection services, string title, string version)
    {
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc(version, new OpenApiInfo { Title = title, Version = version });

            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.ApiKey,
                Scheme = "Bearer"
            });
            c.AddSecurityRequirement(new OpenApiSecurityRequirement()
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            },

                            Scheme = "oauth2",
                            Name = "Bearer",
                            In = ParameterLocation.Header,
                        },
                        new List<string>()
                    }
                });
        });
    }
}
