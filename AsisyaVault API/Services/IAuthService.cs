using AsisyaVault_API.DTOs;

namespace AsisyaVault_API.Services;

public interface IAuthService
{
    Task<AuthorizeResponseDto> AuthorizeAsync(AuthorizeRequestDto request, string resolvedIp, CancellationToken ct);
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request, string authorizationBearerToken, CancellationToken ct);
}
