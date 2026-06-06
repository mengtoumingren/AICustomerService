using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Frameworks.Api;

public static class ApiControllerServiceCollectionExtensions
{
    public static IMvcBuilder AddUnifiedApiControllers(this IServiceCollection services, string serviceName)
    {
        services.AddScoped<ApiExceptionFilter>();

        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .Where(entry => entry.Value?.Errors.Count > 0)
                    .ToDictionary(
                        entry => entry.Key,
                        entry => entry.Value!.Errors.Select(error =>
                            string.IsNullOrWhiteSpace(error.ErrorMessage)
                                ? "The input was invalid."
                                : error.ErrorMessage).ToArray());

                return new BadRequestObjectResult(
                    ApiResponse.Fail(
                        StatusCodes.Status400BadRequest,
                        "Validation failed.",
                        context.HttpContext.TraceIdentifier,
                        errors));
            };
        });

        return services
            .AddControllers(options =>
            {
                options.Filters.AddService<ApiExceptionFilter>();
                options.Filters.Add<ApiResponseResultFilter>();
                options.Conventions.Add(new ServiceNameRouteConvention(serviceName));
            });
    }
}