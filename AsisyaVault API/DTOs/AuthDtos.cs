namespace AsisyaVault_API.DTOs;

public record AuthorizeRequestDto(
    string Origin,
    string? IpAddress
);

public record AuthorizeResponseDto(
    string AuthorizationId,
    string Token,
    string Origin,
    string IpAddress,
    DateTime ExpiresAt
);

public record LoginRequestDto(
    string Username,
    string Password,
    string TerminalId,
    string Criterio
);

public record LoginResponseDto(
    string Token,
    DateTime ExpiresAt,
    string TerminalId
);
