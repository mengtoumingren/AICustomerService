using System;
using System.Threading.Tasks;
using Identity.Host.Application.Dtos;

namespace Identity.Host.Application
{
    public interface IUserService
    {
        Task<Guid> CreateUserAsync(CreateUserDto dto);
        Task<Guid> RegisterAsync(RegisterDto dto);
        Task SendVerificationCodeAsync(string email);
        Task SendPasswordChangeCodeAsync(Guid userId);
        Task ChangePasswordAsync(Guid userId, ChangePasswordDto dto);
        Task UpdateUserAsync(Guid id, UpdateUserDto dto);
        Task ChangeStatusAsync(Guid id, bool activate);
        Task<TokenDto> LoginAsync(LoginDto dto);
        Task<TokenDto> ExternalLoginAsync(string provider, string providerUserId, string? username, string? email);
        Task LogoutAsync(Guid userId);
        Task<TokenDto> RefreshTokenAsync(string refreshToken);
        Task<UserDto> GetUserAsync(Guid id);
        Task<InternalUserDto?> GetInternalUserByIdAsync(Guid id);
        Task<InternalUserDto?> GetUserByEmailAsync(string email);
        Task<PagedResult<UserDto>> GetUsersAsync(int page, int pageSize, string? keyword);
    }
}