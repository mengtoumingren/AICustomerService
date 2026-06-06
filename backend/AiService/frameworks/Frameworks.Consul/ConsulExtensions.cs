using System;
using Consul;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;

namespace Frameworks.Consul
{
    public static class ConsulExtensions
    {
        public static IServiceCollection AddConsulConfig(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddSingleton<IConsulClient, ConsulClient>(p => new ConsulClient(consulConfig =>
            {
                var address = configuration["Consul:Address"];
                if (!string.IsNullOrEmpty(address))
                {
                    consulConfig.Address = new Uri(address);
                }
            }));

            return services;
        }

        public static IApplicationBuilder UseConsul(this IApplicationBuilder app, IConfiguration configuration)
        {
             (app as WebApplication)?.MapGet("/api/health", () => Results.Ok("Healthy"));

            var consulClient = app.ApplicationServices.GetRequiredService<IConsulClient>();
            var lifetime = app.ApplicationServices.GetRequiredService<IHostApplicationLifetime>();

            var serviceName = configuration["Consul:ServiceName"] ?? "IdentityService";
            var serviceId = configuration["Consul:ServiceId"] ?? Guid.NewGuid().ToString();
            var serviceIp = configuration["Consul:ServiceIP"] ?? "127.0.0.1";
            var servicePort = int.Parse(configuration["Consul:ServicePort"] ?? "5000");

            var registration = new AgentServiceRegistration()
            {
                ID = serviceId,
                Name = serviceName,
                Address = serviceIp,
                Port = servicePort,
                Meta = new Dictionary<string, string> { ["schema"] = "http" },
                Check = new AgentServiceCheck()
                {
                    DeregisterCriticalServiceAfter = TimeSpan.FromSeconds(30),
                    Interval = TimeSpan.FromSeconds(10),
                    HTTP = $"http://{serviceIp}:{servicePort}/api/health",
                    Timeout = TimeSpan.FromSeconds(5)
                }
            };

            lifetime.ApplicationStarted.Register(() =>
            {
                consulClient.Agent.ServiceRegister(registration).Wait();
            });

            lifetime.ApplicationStopped.Register(() =>
            {
                consulClient.Agent.ServiceDeregister(registration.ID).Wait();
            });

            return app;
        }
    }
}