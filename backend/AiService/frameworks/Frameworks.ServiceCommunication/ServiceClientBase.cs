using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Frameworks.ServiceCommunication;

public abstract class ServiceClientBase
{
    protected readonly HttpClient HttpClient;
    protected readonly RemoteServiceOptions Options;
    protected readonly ILogger? Logger;

    public ServiceClientBase(HttpClient httpClient, RemoteServiceOptions options, ILogger? logger = null)
    {
        HttpClient = httpClient;
        Options = options;
        Logger = logger;
    }

    protected HttpRequestMessage CreateRequest(HttpMethod method, string actionPath)
    {
        var path = actionPath.StartsWith("/") ? actionPath : $"/{actionPath}";

        // 路径前缀加上服务名称
        string fullPath = $"/{Options.RemoteServiceName}{path}";
        
        var request = new HttpRequestMessage(method, fullPath);
        
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var nonce = Guid.NewGuid().ToString("N");

        var signature = SignatureHelper.GenerateSignature(Options.SecretKey, timestamp, nonce, fullPath);

        request.Headers.Add("X-S2S-Timestamp", timestamp);
        request.Headers.Add("X-S2S-Nonce", nonce);
        request.Headers.Add("X-S2S-Signature", signature);

        return request;
    }

    protected async Task<TResult?> GetAsync<TResult>(string actionPath, Dictionary<string, string>? query = null)
    {
        if (query != null && query.Count > 0)
        {
            var queryString = string.Join("&", query.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value)}"));
            var separator = actionPath.Contains("?") ? "&" : "?";
            actionPath = $"{actionPath}{separator}{queryString}";
        }

        using var request = CreateRequest(HttpMethod.Get, actionPath);
        var response = await SendAsync(request);
        return await ReadResponseAsync<TResult>(response.Content);
    }

    protected async Task<TResult?> PostAsync<TRequest, TResult>(string actionPath, TRequest data)
    {
        using var request = CreateRequest(HttpMethod.Post, actionPath);
        if (data != null)
        {
            request.Content = JsonContent.Create(data);
        }
        var response = await SendAsync(request);
        return await ReadResponseAsync<TResult>(response.Content);
    }

    private static async Task<TResult?> ReadResponseAsync<TResult>(HttpContent content)
    {
        var responseBody = await content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(responseBody))
        {
            return default;
        }

        using var document = JsonDocument.Parse(responseBody);
        var root = document.RootElement;

        if (root.ValueKind == JsonValueKind.Object
            && root.TryGetProperty("success", out _)
            && root.TryGetProperty("data", out var dataElement))
        {
            if (dataElement.ValueKind == JsonValueKind.Null)
            {
                return default;
            }

            return JsonSerializer.Deserialize<TResult>(dataElement.GetRawText(), JsonSerializerOptions);
        }

        return JsonSerializer.Deserialize<TResult>(responseBody, JsonSerializerOptions);
    }

    private static readonly JsonSerializerOptions JsonSerializerOptions = new(JsonSerializerDefaults.Web);

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request)
    {
        try
        {
            var response = await HttpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                var responseBody = response.Content == null
                    ? null
                    : await response.Content.ReadAsStringAsync();

                Logger?.LogError(
                    "Remote service request failed. Service: {RemoteServiceName}, Method: {Method}, Path: {Path}, StatusCode: {StatusCode}, Response: {ResponseBody}",
                    Options.RemoteServiceName,
                    request.Method.Method,
                    request.RequestUri?.PathAndQuery,
                    (int)response.StatusCode,
                    string.IsNullOrWhiteSpace(responseBody) ? null : responseBody);

                response.EnsureSuccessStatusCode();
            }

            return response;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger?.LogError(
                ex,
                "Remote service request threw exception. Service: {RemoteServiceName}, Method: {Method}, Path: {Path}",
                Options.RemoteServiceName,
                request.Method.Method,
                request.RequestUri?.PathAndQuery);
            throw;
        }
    }
}
