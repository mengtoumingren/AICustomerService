using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System;
using System.Collections.Generic;
using OpenTelemetry.Exporter;

namespace Frameworks.OpenTelemetry
{
    public static class OpenTelemetryExtensions
    {
        public static string ActivitySourceName = "AiService";
        public static IServiceCollection AddOpenTelemetryTracing(this IServiceCollection services, Microsoft.Extensions.Configuration.IConfiguration configuration, string serviceName = null)
        {
            // 配置 OpenTelemetry 追踪、指标和日志
                var otel = services.AddOpenTelemetry();

                // 添加追踪配置
                var configuredServiceName = serviceName ?? configuration["ServiceAuth:ServiceName"] ?? "AiService";
                var tracingOtlpEndpoint = configuration["OpenTelemetry:OtlpEndpoint"] ?? "http://127.0.0.1:4317";
                otel.WithTracing(tracing =>
                {
                    tracing.SetResourceBuilder(
                        ResourceBuilder.CreateDefault()
                            .AddService(serviceName: configuredServiceName)
                            .AddAttributes(new Dictionary<string, object>
                            {
                                { "service.version", "1.0.0" },
                                { "deployment.environment", Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production" }
                            }));

                    tracing.AddSource(OpenTelemetryExtensions.ActivitySourceName);

                    tracing.AddAspNetCoreInstrumentation(opt =>
                    {
                        opt.EnrichWithHttpRequest = (act, req) =>
                        {
                            if (string.IsNullOrEmpty(act.ParentId))
                            {
                                act.DisplayName = req.Path;
                            }
                            act.SetTag("http.client_ip", req.HttpContext.Connection.RemoteIpAddress?.ToString());
                            act.SetTag("http.request_content_length", req.ContentLength ?? 0);
                        };

                        opt.EnrichWithHttpResponse = (act, res) =>
                        {
                            act.SetTag("http.response_content_length", res.ContentLength ?? 0);
                        };

                        opt.Filter = context =>
                        {
                            var path = context.Request.Path.ToString();
                            return path.Contains("/api/") || path.Contains("/hubs/");
                        };
                    });

                    tracing.AddHttpClientInstrumentation(opt =>
                    {
                        opt.EnrichWithHttpWebRequest = (act, req) =>
                        {
                            if (req.RequestUri != null)
                            {
                                act.DisplayName = req.RequestUri.AbsolutePath;
                            }
                        };

                        opt.EnrichWithHttpRequestMessage = (act, req) =>
                        {
                            if (req.RequestUri != null)
                            {
                                act.DisplayName = req.RequestUri.AbsolutePath;
                            }
                        };

                        opt.EnrichWithHttpResponseMessage = (act, res) =>
                        {
                            act.SetTag("http.status_code", (int)res.StatusCode);
                        };
                    });

                    tracing.AddEntityFrameworkCoreInstrumentation(options =>
                    {
                        options.EnrichWithIDbCommand = (activity, command) =>
                        {
                            activity.SetTag("db.system", command.Connection?.Database ?? "unknown");
                            activity.SetTag("db.statement.type", command.CommandType.ToString());
                        };
                    });

                    Console.WriteLine($"[OpenTelemetry] OTLP endpoint: {tracingOtlpEndpoint} ;service name: {configuredServiceName}");
                });

                // 添加指标配置
                otel.WithMetrics(metrics =>
                {
                    metrics.SetResourceBuilder(
                        ResourceBuilder.CreateDefault()
                            .AddService(serviceName: configuredServiceName));

                    metrics.AddAspNetCoreInstrumentation();
                    metrics.AddHttpClientInstrumentation();
                    metrics.AddRuntimeInstrumentation();
                    metrics.AddProcessInstrumentation();

                    metrics.AddMeter("Microsoft.AspNetCore.Hosting");
                    metrics.AddMeter("Microsoft.AspNetCore.Server.Kestrel");
                });

                otel.UseOtlpExporter(OtlpExportProtocol.Grpc, new Uri(tracingOtlpEndpoint));

            return services;
        }
    }
}
