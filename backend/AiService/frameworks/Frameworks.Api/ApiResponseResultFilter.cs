using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Frameworks.Api;

public sealed class ApiResponseResultFilter : IAlwaysRunResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is FileResult or ChallengeResult or ForbidResult or SignInResult or SignOutResult)
        {
            return;
        }

        if (context.Result is ObjectResult objectResult)
        {
            if (objectResult.Value is ApiResponse)
            {
                return;
            }

            var statusCode = ResolveStatusCode(objectResult.StatusCode, objectResult.Value);
            context.Result = new ObjectResult(CreateResponse(context, statusCode, objectResult.Value))
            {
                StatusCode = statusCode,
                DeclaredType = typeof(ApiResponse),
            };
            return;
        }

        if (context.Result is EmptyResult)
        {
            context.Result = new ObjectResult(CreateSuccessResponse(context, StatusCodes.Status200OK, null))
            {
                StatusCode = StatusCodes.Status200OK,
                DeclaredType = typeof(ApiResponse),
            };
            return;
        }

        if (context.Result is StatusCodeResult statusCodeResult)
        {
            context.Result = new ObjectResult(CreateResponse(context, statusCodeResult.StatusCode, null))
            {
                StatusCode = statusCodeResult.StatusCode,
                DeclaredType = typeof(ApiResponse),
            };
        }
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }

    private static ApiResponse CreateResponse(ResultExecutingContext context, int statusCode, object? value)
    {
        return statusCode >= StatusCodes.Status400BadRequest
            ? CreateErrorResponse(context, statusCode, value)
            : CreateSuccessResponse(context, statusCode, value);
    }

    private static ApiResponse CreateSuccessResponse(ResultExecutingContext context, int statusCode, object? value)
    {
        return ApiResponse.Ok(value, statusCode, context.HttpContext.TraceIdentifier);
    }

    private static ApiResponse CreateErrorResponse(ResultExecutingContext context, int statusCode, object? value)
    {
        if (value is ValidationProblemDetails validationProblemDetails)
        {
            return ApiResponse.Fail(
                statusCode,
                validationProblemDetails.Title ?? GetDefaultMessage(statusCode),
                context.HttpContext.TraceIdentifier,
                validationProblemDetails.Errors);
        }

        if (value is ProblemDetails problemDetails)
        {
            return ApiResponse.Fail(
                statusCode,
                problemDetails.Title ?? problemDetails.Detail ?? GetDefaultMessage(statusCode),
                context.HttpContext.TraceIdentifier,
                data: problemDetails.Detail);
        }

        if (value is string message)
        {
            return ApiResponse.Fail(statusCode, message, context.HttpContext.TraceIdentifier);
        }

        return ApiResponse.Fail(
            statusCode,
            GetDefaultMessage(statusCode),
            context.HttpContext.TraceIdentifier,
            data: value);
    }

    private static int ResolveStatusCode(int? statusCode, object? value)
    {
        if (statusCode.HasValue)
        {
            return statusCode.Value;
        }

        if (value is ProblemDetails problemDetails && problemDetails.Status.HasValue)
        {
            return problemDetails.Status.Value;
        }

        return StatusCodes.Status200OK;
    }

    private static string GetDefaultMessage(int statusCode)
    {
        return Enum.IsDefined(typeof(HttpStatusCode), statusCode)
            ? ((HttpStatusCode)statusCode).ToString().Replace('_', ' ')
            : "Request failed";
    }
}