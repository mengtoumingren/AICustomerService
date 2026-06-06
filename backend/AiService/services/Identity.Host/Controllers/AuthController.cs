using System.Net.Http.Headers;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Identity.Host.Application;
using Identity.Host.Application.Dtos;
using Frameworks.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Identity.Host.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly ICurrentUser _currentUser;
        private readonly IConfiguration _configuration;
        private readonly IMemoryCache _cache;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IOptions<OAuthRedirectOptions> _oauthOptions;

        public AuthController(
            IUserService userService,
            ICurrentUser currentUser,
            IConfiguration configuration,
            IMemoryCache cache,
            IHttpClientFactory httpClientFactory,
            IOptions<OAuthRedirectOptions> oauthOptions)
        {
            _userService = userService;
            _currentUser = currentUser;
            _configuration = configuration;
            _cache = cache;
            _httpClientFactory = httpClientFactory;
            _oauthOptions = oauthOptions;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto dto)
        {
            var token = await _userService.LoginAsync(dto);
            return Ok(token);
        }

        [HttpPost("send-verification-code")]
        public async Task<IActionResult> SendVerificationCode([FromBody] SendVerificationCodeDto dto)
        {
            await _userService.SendVerificationCodeAsync(dto.Email);
            return Ok(new { Message = "Verification code sent." });
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto dto)
        {
            var userId = await _userService.RegisterAsync(dto);
            return Ok(new { UserId = userId, Message = "Registration successful" });
        }

        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenDto dto)
        {
            var token = await _userService.RefreshTokenAsync(dto.RefreshToken);
            return Ok(token);
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await _userService.LogoutAsync(_currentUser.Id);
            return Ok(new { Message = "Logged out" });
        }

        private string ResolveGitHubCallbackUrl()
        {
            // Use explicitly configured callback URL if set (ensures it matches GitHub App registration)
            if (!string.IsNullOrWhiteSpace(_oauthOptions.Value.GitHubCallbackUrl))
                return _oauthOptions.Value.GitHubCallbackUrl;

            // Fall back to dynamic construction from the current request
            return $"{Request.Scheme}://{Request.Host}/identity-service/api/auth/signin-github-callback";
        }

        [HttpGet("signin-github")]
        public IActionResult SignInWithGitHub()
        {
            var clientId = _configuration["OAuth:GitHub:ClientId"];
            if (string.IsNullOrWhiteSpace(clientId))
                return BadRequest("GitHub OAuth is not configured.");

            // Generate random state and store in memory cache
            var stateBytes = new byte[32];
            Random.Shared.NextBytes(stateBytes);
            var state = Convert.ToHexString(stateBytes).ToLowerInvariant();

            _cache.Set($"github_oauth_state_{state}", true, TimeSpan.FromMinutes(10));

            var redirectUri = ResolveGitHubCallbackUrl();
            var authorizationUrl =
                $"https://github.com/login/oauth/authorize" +
                $"?client_id={Uri.EscapeDataString(clientId)}" +
                $"&redirect_uri={Uri.EscapeDataString(redirectUri)}" +
                $"&scope={Uri.EscapeDataString("read:user user:email")}" +
                $"&state={Uri.EscapeDataString(state)}";

            return Redirect(authorizationUrl);
        }

        [HttpGet("signin-github-callback")]
        public async Task<IActionResult> SignInWithGitHubCallback([FromQuery] string code, [FromQuery] string state)
        {
            try
            {
                // Validate state
                var cacheKey = $"github_oauth_state_{state}";
                if (!_cache.TryGetValue(cacheKey, out _))
                    return Redirect($"{_oauthOptions.Value.FrontendRedirectUrl}/auth/login?error={Uri.EscapeDataString("登录已过期，请重试。")}");
                _cache.Remove(cacheKey);

                var clientId = _configuration["OAuth:GitHub:ClientId"];
                var clientSecret = _configuration["OAuth:GitHub:ClientSecret"];
                if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
                    return Redirect($"{_oauthOptions.Value.FrontendRedirectUrl}/auth/login?error={Uri.EscapeDataString("GitHub 登录未配置。")}");

                var redirectUri = ResolveGitHubCallbackUrl();
                var httpClient = _httpClientFactory.CreateClient();

                // Exchange authorization code for access token
                var tokenRequest = new HttpRequestMessage(HttpMethod.Post, "https://github.com/login/oauth/access_token")
                {
                    Content = new FormUrlEncodedContent(new[]
                    {
                        new KeyValuePair<string, string>("client_id", clientId),
                        new KeyValuePair<string, string>("client_secret", clientSecret),
                        new KeyValuePair<string, string>("code", code),
                        new KeyValuePair<string, string>("redirect_uri", redirectUri),
                    })
                };
                tokenRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var tokenResponse = await httpClient.SendAsync(tokenRequest);
                tokenResponse.EnsureSuccessStatusCode();
                var tokenResult = await tokenResponse.Content.ReadFromJsonAsync<GitHubTokenResponse>();
                if (string.IsNullOrWhiteSpace(tokenResult?.AccessToken))
                    return Redirect($"{_oauthOptions.Value.FrontendRedirectUrl}/auth/login?error={Uri.EscapeDataString("获取 GitHub 访问令牌失败。")}");

                // Fetch GitHub user info
                var userRequest = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/user");
                userRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenResult.AccessToken);
                userRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github.v3+json"));
                userRequest.Headers.UserAgent.Add(new ProductInfoHeaderValue("AiService", "1.0"));

                var userResponse = await httpClient.SendAsync(userRequest);
                userResponse.EnsureSuccessStatusCode();
                var githubUser = await userResponse.Content.ReadFromJsonAsync<GitHubUserResponse>();

                // Fetch primary email
                string? primaryEmail = githubUser?.Email;
                if (string.IsNullOrWhiteSpace(primaryEmail))
                {
                    var emailRequest = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/user/emails");
                    emailRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokenResult.AccessToken);
                    emailRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github.v3+json"));
                    emailRequest.Headers.UserAgent.Add(new ProductInfoHeaderValue("AiService", "1.0"));

                    var emailResponse = await httpClient.SendAsync(emailRequest);
                    if (emailResponse.IsSuccessStatusCode)
                    {
                        var emails = await emailResponse.Content.ReadFromJsonAsync<GitHubEmail[]>();
                        primaryEmail = emails?.FirstOrDefault(e => e.Primary)?.Email;
                    }
                }

                if (githubUser == null)
                    return Redirect($"{_oauthOptions.Value.FrontendRedirectUrl}/auth/login?error={Uri.EscapeDataString("获取 GitHub 用户信息失败。")}");

                // Create or login user via external login
                var providerUserId = githubUser.Id.ToString();
                var loginResult = await _userService.ExternalLoginAsync("github", providerUserId, githubUser.Login, primaryEmail);

                // Redirect to frontend with tokens
                return Redirect(
                    $"{_oauthOptions.Value.FrontendRedirectUrl}/auth/oauth-callback" +
                    $"?access_token={loginResult.AccessToken}" +
                    $"&refresh_token={loginResult.RefreshToken}");
            }
            catch (Exception ex)
            {
                return Redirect($"{_oauthOptions.Value.FrontendRedirectUrl}/auth/login?error={Uri.EscapeDataString("GitHub 登录失败：" + ex.Message)}");
            }
        }
    }

    internal sealed class GitHubTokenResponse
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; }

        [JsonPropertyName("token_type")]
        public string? TokenType { get; set; }

        [JsonPropertyName("scope")]
        public string? Scope { get; set; }
    }

    internal sealed class GitHubUserResponse
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("login")]
        public string? Login { get; set; }

        [JsonPropertyName("email")]
        public string? Email { get; set; }
    }

    internal sealed class GitHubEmail
    {
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("primary")]
        public bool Primary { get; set; }

        [JsonPropertyName("verified")]
        public bool Verified { get; set; }
    }
}