using System.Net.Http.Headers;
using System.Text.Json;
using System.ComponentModel;
using Frameworks.AgentToolAbstractions;
using Microsoft.SemanticKernel;

namespace Agents.Host.Application.Tools.BuiltIn;

public class HttpRequestTool : IAgentTool
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AgentToolContextAccessor _contextAccessor;

    public HttpRequestTool(IHttpClientFactory httpClientFactory, AgentToolContextAccessor contextAccessor)
    {
        _httpClientFactory = httpClientFactory;
        _contextAccessor = contextAccessor;
    }

    public string Name => "http_request";

    public string Description => "Executes an HTTP or HTTPS request and returns the response content. Supports agent tool variables in the form $(varname).";

    public string InputDescription => "Parameters: method(string, required), url(string, required), headers(object, optional), body(any, optional), contentType(string, optional). String values support agent tool variables using $(varname).";

    public async Task<AgentToolExecutionResult> ExecuteAsync(AgentToolContext context, IReadOnlyDictionary<string, JsonElement> parameters, CancellationToken cancellationToken)
    {
        var method = AgentToolValueReader.GetRequiredString(parameters, "method");
        var url = AgentToolValueReader.GetRequiredString(parameters, "url");
        var headers = AgentToolValueReader.GetStringDictionary(parameters, "headers");
        var body = parameters.TryGetValue("body", out var bodyValue) ? bodyValue : (JsonElement?)null;
        var contentType = AgentToolValueReader.GetOptionalString(parameters, "contentType");

        return await SendAsync(context, method, url, headers, body, contentType, cancellationToken);
    }

    [KernelFunction("http_request")]
    [Description("Executes an HTTP or HTTPS request and returns the response content. String parameters support agent tool variables using $(varname).")]
    public Task<AgentToolExecutionResult> HttpRequestAsync(
        [Description("HTTP method such as GET, POST, PUT, PATCH, or DELETE. Supports $(varname).")]
        string method,
        [Description("Absolute HTTP or HTTPS URL to call. Supports $(varname).")]
        string url,
        [Description("Optional request headers as a key-value object. Header names and values support $(varname).")]
        Dictionary<string, string>? headers = null,
        [Description("Optional request body. Can be a JSON object, array, string, number, boolean, or null. String values inside the body support $(varname).")]
        JsonElement? body = null,
        [Description("Optional content type for the request body, such as application/json. Supports $(varname).")]
        string? contentType = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return SendAsync(_contextAccessor.Current, method, url, headers, body, contentType, cancellationToken);
        }
        catch (Exception ex)
        {
            return Task.FromResult(AgentToolExecutionResult.Fail(ex.Message));
        }
    }

    private async Task<AgentToolExecutionResult> SendAsync(
        AgentToolContext context,
        string method,
        string url,
        IReadOnlyDictionary<string, string>? headers,
        JsonElement? body,
        string? contentType,
        CancellationToken cancellationToken)
    {
        try
        {
            var resolvedMethod = AgentToolVariableResolver.ReplaceString(method, context.AgentToolVariables);
            var resolvedUrl = AgentToolVariableResolver.ReplaceString(url, context.AgentToolVariables);
            var resolvedHeaders = ResolveHeaders(headers, context.AgentToolVariables);
            var resolvedBody = AgentToolVariableResolver.ReplaceJsonElement(body, context.AgentToolVariables);
            var resolvedContentType = AgentToolVariableResolver.ReplaceString(contentType, context.AgentToolVariables);

            if (!Uri.TryCreate(resolvedUrl, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return AgentToolExecutionResult.Fail("Only absolute HTTP or HTTPS URLs are supported.");
            }

            using var request = new HttpRequestMessage(new HttpMethod(resolvedMethod), uri);
            foreach (var header in resolvedHeaders)
            {
                request.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            var content = CreateContent(resolvedBody, resolvedContentType);
            if (content is not null)
            {
                request.Content = content;
            }

            var client = _httpClientFactory.CreateClient("AgentToolHttpClient");
            using var response = await client.SendAsync(request, cancellationToken);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

            var responseHeaders = response.Headers
                .Concat(response.Content.Headers)
                .ToDictionary(x => x.Key, x => string.Join(",", x.Value), StringComparer.OrdinalIgnoreCase);

            return AgentToolExecutionResult.Ok(
                responseBody,
                new
                {
                    StatusCode = (int)response.StatusCode,
                    ReasonPhrase = response.ReasonPhrase,
                    Headers = responseHeaders,
                    Body = responseBody
                });
        }
        catch (Exception ex)
        {
            return AgentToolExecutionResult.Fail(ex.Message);
        }
    }

    private static IReadOnlyDictionary<string, string> ResolveHeaders(
        IReadOnlyDictionary<string, string>? headers,
        IReadOnlyDictionary<string, string> variables)
    {
        var resolvedHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var header in headers ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase))
        {
            var resolvedKey = AgentToolVariableResolver.ReplaceString(header.Key, variables);
            resolvedHeaders[resolvedKey] = AgentToolVariableResolver.ReplaceString(header.Value, variables);
        }

        return resolvedHeaders;
    }

    private static HttpContent? CreateContent(JsonElement? body, string? contentType)
    {
        if (!body.HasValue || body.Value.ValueKind == JsonValueKind.Undefined || body.Value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (body.Value.ValueKind == JsonValueKind.String)
        {
            return new StringContent(body.Value.GetString() ?? string.Empty)
            {
                Headers = { ContentType = MediaTypeHeaderValue.Parse(string.IsNullOrWhiteSpace(contentType) ? "text/plain" : contentType) }
            };
        }

        return new StringContent(body.Value.GetRawText())
        {
            Headers = { ContentType = MediaTypeHeaderValue.Parse(string.IsNullOrWhiteSpace(contentType) ? "application/json" : contentType) }
        };
    }
}