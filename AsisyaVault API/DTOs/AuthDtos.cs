namespace AsisyaVault_API.DTOs;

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
