
using System.Net.Sockets;
using Consul;
using Frameworks.OpenTelemetry;
using Frameworks.Redis;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Yarp.ReverseProxy.Configuration;

namespace APIGateway
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var configuration = builder.Configuration;
            // 注册 Consul 客户端
            builder.Services.AddSingleton<IConsulClient>(sp =>
                new ConsulClient(c => c.Address = new Uri(configuration["Consul:Address"] ?? "http://localhost:8500")));
            // configure Yarp
            builder.Services.AddReverseProxy();
                // .LoadFromConfig(configuration.GetSection("ReverseProxy"));

            builder.Services.AddSingleton<ConsulProxyConfigProvider>();
            builder.Services.AddSingleton<IProxyConfigProvider>(s => s.GetRequiredService<ConsulProxyConfigProvider>());

            builder.Services.AddOpenTelemetryTracing(configuration, "APIGateway");

            builder.Services.AddCors(options =>
            {
                options.AddDefaultPolicy(policy =>
                {
                    policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials();
                });
            });

            var app = builder.Build();

            app.UseCors();

            app.MapReverseProxy();
            app.Run();
        }
    }
}
