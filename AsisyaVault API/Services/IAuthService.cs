using AsisyaVault_API.DTOs;

namespace AsisyaVault_API.Services;

public interface IAuthService
{
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request, CancellationToken ct);
}
