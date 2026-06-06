using System.Text;
using Identity.Host.Application;
using Identity.Host.Application.Dtos;
using Identity.Host.Application.Email;
using Identity.Host.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Frameworks.Consul;
using Frameworks.Authentication;
using Frameworks.Api;
using Frameworks.EventBusCAP;
using Frameworks.OpenTelemetry;
using Frameworks.Redis;
using Frameworks.ServiceCommunication;

namespace Identity.Host
{
    public class Program
    {
        public static void ConfigureServices(WebApplicationBuilder builder, string? connectionString = null)
        {
            builder.Services.AddUnifiedApiControllers("identity-service");

            var connStr = connectionString ?? builder.Configuration.GetConnectionString("DefaultConnection");
            builder.Services.AddDbContext<IdentityDbContext>(options =>
                options.UseNpgsql(connStr));

            builder.Services.AddScoped<ITokenService, TokenService>();
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<IVerificationCodeService, VerificationCodeService>();
            builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
            builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
            builder.Services.AddScoped<IUserConfigurationService, UserConfigurationService>();

            // OAuth redirect options for GitHub login callback
            builder.Services.Configure<OAuthRedirectOptions>(builder.Configuration.GetSection("OAuth"));

            // Infrastructure for manual GitHub OAuth flow
            builder.Services.AddMemoryCache();
            builder.Services.AddHttpClient();

            if (!string.IsNullOrWhiteSpace(builder.Configuration["EventBus:SubscriptionClientName"]))
            {
                builder.AddCapEventBus("DefaultConnection");
            }
        }

        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddConsulConfig(builder.Configuration);
            builder.Services.AddAuthenticationConfig(builder.Configuration);
            builder.Services.AddServiceAuth(options => builder.Configuration.GetSection("ServiceAuth").Bind(options));
            builder.Services.AddOpenTelemetryTracing(builder.Configuration);
            builder.Services.AddRedisInfrastructure(builder.Configuration);
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddAddSwaggerGenWithSecurity("Identity.Host API", "v1");

            ConfigureServices(builder);

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();

            app.UseConsul(app.Configuration);

            // Auto migrate database
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                try
                {
                    var context = services.GetRequiredService<IdentityDbContext>();
                    // context.Database.Migrate(); // Recommended to run manually for production, but convenient here for dev
                }
                catch (Exception ex)
                {
                    var logger = services.GetRequiredService<ILogger<Program>>();
                    logger.LogError(ex, "An error occurred while migrating the database.");
                }
            }

            app.Run();
        }
    }
}
