using System;
using System.Linq;
using System.Threading.Tasks;
using Identity.Host.Application.Dtos;
using Identity.Host.Domain;
using Identity.Host.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Frameworks.AuditLog.Abstractions.Constants;
using Frameworks.AuditLog.Abstractions.Events;
using Frameworks.Authentication;
using Frameworks.EventBus.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;

namespace Identity.Host.Application
{
    public class UserService : IUserService
    {
        private readonly IdentityDbContext _dbContext;
        private readonly ITokenService _tokenService;
        private readonly IVerificationCodeService _verificationCodeService;
        private readonly ICurrentUser _currentUser;
        private readonly IEventBus? _eventBus;
        private readonly IConfiguration _configuration;

        public UserService(IdentityDbContext dbContext, ITokenService tokenService, IVerificationCodeService verificationCodeService, ICurrentUser currentUser, IServiceProvider serviceProvider, IConfiguration configuration)
        {
            _dbContext = dbContext;
            _tokenService = tokenService;
            _verificationCodeService = verificationCodeService;
            _currentUser = currentUser;
            _eventBus = serviceProvider.GetService<IEventBus>();
            _configuration = configuration;
        }

        private int GetRefreshTokenExpirationDays()
        {
            if (!int.TryParse(_configuration["Jwt:RefreshTokenExpiresInDays"], out var days))
                days = 7;
            return days;
        }

        public async Task<Guid> CreateUserAsync(CreateUserDto dto)
        {
            if (await _dbContext.Users.AnyAsync(u => u.Account == dto.Account))
                throw new Exception("Account already exists.");
            if (await _dbContext.Users.AnyAsync(u => u.Email == dto.Email))
                throw new Exception("Email already exists.");

            var (hash, salt) = PasswordHasher.HashPassword(dto.Password);
            var user = new User(dto.Account, dto.Username, dto.Email, hash, salt);

            _dbContext.Users.Add(user);
            await _dbContext.SaveChangesAsync();

            if (_eventBus != null)
            {
                await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
                {
                    ServiceName = "identity-service",
                    ActionType = AuditActionTypes.UserCreated,
                    ResourceType = "User",
                    ResourceId = user.Id.ToString(),
                    Description = $"创建用户: {user.Account}",
                    AccountId = _currentUser.IsAuthenticated ? _currentUser.Id : user.Id,
                    OperatorName = _currentUser.IsAuthenticated ? _currentUser.Account : user.Account,
                    Result = "Success",
                });
            }

            return user.Id;
        }

        public async Task<Guid> RegisterAsync(RegisterDto dto)
        {
            if (await _dbContext.Users.AnyAsync(u => u.Account == dto.Account))
                throw new Exception("Account already exists. Please choose a different account name.");
            if (await _dbContext.Users.AnyAsync(u => u.Email == dto.Email))
                throw new Exception("Email already exists.");

            var verified = await _verificationCodeService.VerifyCodeAsync(dto.Email, dto.VerificationCode);
            if (!verified)
                throw new Exception("Verification code is invalid or expired.");

            var (hash, salt) = PasswordHasher.HashPassword(dto.Password);
            var user = new User(dto.Account, dto.Username, dto.Email, hash, salt);

            _dbContext.Users.Add(user);
            await _dbContext.SaveChangesAsync();

            if (_eventBus != null)
            {
                await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
                {
                    ServiceName = "identity-service",
                    ActionType = AuditActionTypes.UserCreated,
                    ResourceType = "User",
                    ResourceId = user.Id.ToString(),
                    Description = $"用户注册: {user.Account}",
                    AccountId = user.Id,
                    OperatorName = user.Account,
                    Result = "Success",
                });
            }

            return user.Id;
        }

        public async Task SendVerificationCodeAsync(string email)
        {
            if (await _dbContext.Users.AnyAsync(u => u.Email == email))
                throw new Exception("Email already registered.");

            await _verificationCodeService.SendCodeAsync(email);
        }

        public async Task SendPasswordChangeCodeAsync(Guid userId)
        {
            var user = await _dbContext.Users.FindAsync(userId);
            if (user == null)
                throw new Exception("User not found.");

            await _verificationCodeService.SendCodeAsync(user.Email);
        }

        public async Task ChangePasswordAsync(Guid userId, ChangePasswordDto dto)
        {
            var user = await _dbContext.Users.FindAsync(userId);
            if (user == null)
                throw new Exception("User not found.");

            if (!PasswordHasher.VerifyPassword(dto.OldPassword, user.PasswordHash, user.PasswordSalt))
                throw new Exception("Current password is incorrect.");

            var verified = await _verificationCodeService.VerifyCodeAsync(user.Email, dto.VerificationCode);
            if (!verified)
                throw new Exception("Verification code is invalid or expired.");

            var (newHash, newSalt) = PasswordHasher.HashPassword(dto.NewPassword);
            user.SetPassword(newHash, newSalt);

            await _dbContext.SaveChangesAsync();

            if (_eventBus != null)
            {
                await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
                {
                    ServiceName = "identity-service",
                    ActionType = AuditActionTypes.UserUpdated,
                    ResourceType = "User",
                    ResourceId = userId.ToString(),
                    Description = "修改密码",
                    AccountId = _currentUser.IsAuthenticated ? _currentUser.Id : userId,
                    OperatorName = _currentUser.IsAuthenticated ? _currentUser.Account : null,
                    Result = "Success",
                });
            }
        }

        public async Task UpdateUserAsync(Guid id, UpdateUserDto dto)
        {
            var user = await _dbContext.Users.Include(u => u.Organization).FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) throw new Exception("User not found.");

            if (user.Email != dto.Email && await _dbContext.Users.AnyAsync(u => u.Email == dto.Email))
                throw new Exception("Email already exists.");

            user.Update(dto.Username, dto.Email);

            if (dto.Organization != null)
            {
                if (user.Organization == null)
                {
                    var org = new UserOrganization(id, dto.Organization.OrganizationName, dto.Organization.Country, dto.Organization.Province, dto.Organization.City, dto.Organization.Region, dto.Organization.PostalCode, dto.Organization.Address);
                    user.SetOrganization(org);
                    _dbContext.UserOrganizations.Add(org);
                }
                else
                {
                    user.Organization.Update(dto.Organization.OrganizationName, dto.Organization.Country, dto.Organization.Province, dto.Organization.City, dto.Organization.Region, dto.Organization.PostalCode, dto.Organization.Address);
                }
            }

            await _dbContext.SaveChangesAsync();

            if (_eventBus != null)
            {
                await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
                {
                    ServiceName = "identity-service",
                    ActionType = AuditActionTypes.UserUpdated,
                    ResourceType = "User",
                    ResourceId = id.ToString(),
                    Description = $"更新用户信息",
                    AccountId = _currentUser.IsAuthenticated ? _currentUser.Id : null,
                    OperatorName = _currentUser.IsAuthenticated ? _currentUser.Account : null,
                    Result = "Success",
                });
            }
        }

        public async Task ChangeStatusAsync(Guid id, bool activate)
        {
            var user = await _dbContext.Users.FindAsync(id);
            if (user == null) throw new Exception("User not found.");

            if (activate) user.Enable();
            else user.Disable();

            await _dbContext.SaveChangesAsync();

            if (_eventBus != null)
            {
                await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
                {
                    ServiceName = "identity-service",
                    ActionType = AuditActionTypes.UserUpdated,
                    ResourceType = "User",
                    ResourceId = id.ToString(),
                    Description = activate ? "启用用户" : "停用用户",
                    AccountId = _currentUser.IsAuthenticated ? _currentUser.Id : null,
                    OperatorName = _currentUser.IsAuthenticated ? _currentUser.Account : null,
                    Result = "Success",
                });
            }
        }

        public async Task<TokenDto> LoginAsync(LoginDto dto)
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Account == dto.Account);
            if (user == null || !user.IsActive)
                throw new Exception("Invalid credentials or account disabled.");

            if (!PasswordHasher.VerifyPassword(dto.Password, user.PasswordHash, user.PasswordSalt))
                throw new Exception("Invalid credentials.");

            var accessToken = _tokenService.GenerateAccessToken(user.Id, user.Account, user.Username);
            var refreshTokenValue = _tokenService.GenerateRefreshToken();

            var refreshToken = new RefreshToken(user.Id, refreshTokenValue, DateTime.UtcNow.AddDays(GetRefreshTokenExpirationDays()));
            _dbContext.RefreshTokens.Add(refreshToken);
            await _dbContext.SaveChangesAsync();

            if (_eventBus != null)
            {
                await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
                {
                    ServiceName = "identity-service",
                    ActionType = AuditActionTypes.UserLogin,
                    ResourceType = "User",
                    ResourceId = user.Id.ToString(),
                    Description = $"User '{user.Account}' logged in",
                    AccountId = user.Id,
                    OperatorName = user.Account,
                    Result = "Success",
                });
            }

            return new TokenDto { AccessToken = accessToken, RefreshToken = refreshTokenValue };
        }

        public async Task<TokenDto> ExternalLoginAsync(string provider, string providerUserId, string? username, string? email)
        {
            // Find existing external login link
            var externalLogin = await _dbContext.UserExternalLogins
                .Include(el => el.User)
                .FirstOrDefaultAsync(el => el.Provider == provider && el.ProviderUserId == providerUserId);

            User user;
            if (externalLogin != null)
            {
                user = externalLogin.User;
                if (!user.IsActive)
                    throw new Exception("Account disabled.");
            }
            else
            {
                // Create a new user from external provider data
                var account = username ?? $"{provider}_{providerUserId}";
                if (await _dbContext.Users.AnyAsync(u => u.Account == account))
                {
                    account = $"{provider}_{providerUserId}_{Guid.NewGuid():N}"[..50];
                }

                var resolvedEmail = email ?? $"{providerUserId}@{provider}.local";
                if (await _dbContext.Users.AnyAsync(u => u.Email == resolvedEmail))
                {
                    resolvedEmail = $"{providerUserId}_{Guid.NewGuid():N}@{provider}.local";
                }

                var randomPassword = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
                var (hash, salt) = PasswordHasher.HashPassword(randomPassword);

                user = new User(account, username ?? account, resolvedEmail, hash, salt);
                _dbContext.Users.Add(user);
                await _dbContext.SaveChangesAsync();

                var userExternalLogin = new UserExternalLogin(user.Id, provider, providerUserId, username);
                _dbContext.UserExternalLogins.Add(userExternalLogin);

                if (_eventBus != null)
                {
                    await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
                    {
                        ServiceName = "identity-service",
                        ActionType = AuditActionTypes.UserCreated,
                        ResourceType = "User",
                        ResourceId = user.Id.ToString(),
                        Description = $"External user created via {provider}: {user.Account}",
                        AccountId = user.Id,
                        OperatorName = user.Account,
                        Result = "Success",
                    });
                }
            }

            var refreshTokenExpiryDays = GetRefreshTokenExpirationDays();

            var accessToken = _tokenService.GenerateAccessToken(user.Id, user.Account, user.Username);
            var refreshTokenValue = _tokenService.GenerateRefreshToken();

            var refreshToken = new RefreshToken(user.Id, refreshTokenValue, DateTime.UtcNow.AddDays(refreshTokenExpiryDays));
            _dbContext.RefreshTokens.Add(refreshToken);
            await _dbContext.SaveChangesAsync();

            if (_eventBus != null)
            {
                await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
                {
                    ServiceName = "identity-service",
                    ActionType = AuditActionTypes.UserLogin,
                    ResourceType = "User",
                    ResourceId = user.Id.ToString(),
                    Description = $"User '{user.Account}' logged in via {provider}",
                    AccountId = user.Id,
                    OperatorName = user.Account,
                    Result = "Success",
                });
            }

            return new TokenDto { AccessToken = accessToken, RefreshToken = refreshTokenValue };
        }

        public async Task LogoutAsync(Guid userId)
        {
            var user = await _dbContext.Users.FindAsync(userId);
            if (user == null) return;

            var activeTokens = await _dbContext.RefreshTokens
                .Where(rt => rt.UserId == userId && rt.IsActive)
                .ToListAsync();
            foreach (var token in activeTokens)
            {
                token.Revoke();
            }
            await _dbContext.SaveChangesAsync();

            if (_eventBus != null)
            {
                await _eventBus.PublishAsync(new AuditLogCreatedIntegrationEvent
                {
                    ServiceName = "identity-service",
                    ActionType = AuditActionTypes.UserLogout,
                    ResourceType = "User",
                    ResourceId = user.Id.ToString(),
                    Description = $"User '{user.Account}' logged out",
                    AccountId = user.Id,
                    OperatorName = user.Account,
                    Result = "Success",
                });
            }
        }

        public async Task<TokenDto> RefreshTokenAsync(string refreshTokenValue)
        {
            var refreshToken = await _dbContext.RefreshTokens.FirstOrDefaultAsync(rt => rt.Token == refreshTokenValue);
            if (refreshToken == null)
                throw new Exception("Invalid refresh token.");

            if (!refreshToken.IsActive)
            {
                // Grace period: if the token was recently rotated, it may be a concurrent
                // refresh race (e.g. two browser tabs refreshing at once). Return the
                // newer active token instead of failing.
                var gracePeriodSecs = 30;
                if ((DateTime.UtcNow - refreshToken.CreatedAt).TotalSeconds < gracePeriodSecs)
                {
                    var latestActive = await _dbContext.RefreshTokens
                        .Where(rt => rt.UserId == refreshToken.UserId
                                  && rt.IsActive
                                  && rt.CreatedAt > refreshToken.CreatedAt)
                        .OrderByDescending(rt => rt.CreatedAt)
                        .FirstOrDefaultAsync();

                    if (latestActive != null)
                    {
                        var graceUser = await _dbContext.Users.FindAsync(refreshToken.UserId);
                        if (graceUser == null || !graceUser.IsActive)
                            throw new Exception("User not found or disabled.");

                        var rotAccessToken = _tokenService.GenerateAccessToken(graceUser.Id, graceUser.Account, graceUser.Username);
                        return new TokenDto { AccessToken = rotAccessToken, RefreshToken = latestActive.Token };
                    }
                }

                throw new Exception("Invalid or expired refresh token.");
            }

            var tokenUser = await _dbContext.Users.FindAsync(refreshToken.UserId);
            if (tokenUser == null || !tokenUser.IsActive)
                throw new Exception("User not found or disabled.");

            refreshToken.Revoke();

            var newAccessToken = _tokenService.GenerateAccessToken(tokenUser.Id, tokenUser.Account, tokenUser.Username);
            var newRefreshTokenValue = _tokenService.GenerateRefreshToken();

            var newRefreshToken = new RefreshToken(tokenUser.Id, newRefreshTokenValue, DateTime.UtcNow.AddDays(GetRefreshTokenExpirationDays()));
            _dbContext.RefreshTokens.Add(newRefreshToken);

            await _dbContext.SaveChangesAsync();

            return new TokenDto { AccessToken = newAccessToken, RefreshToken = newRefreshTokenValue };
        }

        public async Task<UserDto> GetUserAsync(Guid id)
        {
            var user = await _dbContext.Users.Include(u => u.Organization).FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) throw new Exception("User not found.");

            return MapToDto(user);
        }

        public async Task<InternalUserDto?> GetInternalUserByIdAsync(Guid id)
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return null;

            return new InternalUserDto
            {
                Id = user.Id,
                Account = user.Account,
                Username = user.Username,
                Email = user.Email
            };
        }

        public async Task<InternalUserDto?> GetUserByEmailAsync(string email)
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null) return null;

            return new InternalUserDto
            {
                Id = user.Id,
                Account = user.Account,
                Username = user.Username,
                Email = user.Email
            };
        }

        public async Task<PagedResult<UserDto>> GetUsersAsync(int page, int pageSize, string? keyword)
        {
            var query = _dbContext.Users.Include(u => u.Organization).AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                query = query.Where(u => u.Account.Contains(keyword) || u.Username.Contains(keyword) || u.Email.Contains(keyword));
            }

            var totalCount = await query.CountAsync();
            var users = await query.OrderByDescending(u => u.CreatedAt)
                                   .Skip((page - 1) * pageSize)
                                   .Take(pageSize)
                                   .ToListAsync();

            return new PagedResult<UserDto>
            {
                TotalCount = totalCount,
                Items = users.Select(MapToDto).ToList()
            };
        }

        private static UserDto MapToDto(User user)
        {
            var dto = new UserDto
            {
                Id = user.Id,
                Account = user.Account,
                Username = user.Username,
                Email = user.Email,
                IsActive = user.IsActive,
            };

            if (user.Organization != null)
            {
                dto.Organization = new OrganizationDto
                {
                    OrganizationName = user.Organization.OrganizationName,
                    Country = user.Organization.Country,
                    Province = user.Organization.Province,
                    City = user.Organization.City,
                    Region = user.Organization.Region,
                    PostalCode = user.Organization.PostalCode,
                    Address = user.Organization.Address
                };
            }

            return dto;
        }
    }
}