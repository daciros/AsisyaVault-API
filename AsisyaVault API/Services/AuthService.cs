using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using AsisyaVault_API.Persistence;
using AsisyaVault_API.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace AsisyaVault_API.Services;

public class AuthService : IAuthService
{
    private readonly AsisyaVaultDbContext _context;
    private readonly AesBlockCryptoService _crypto;
    private readonly IConfiguration _configuration;

    public AuthService(
        AsisyaVaultDbContext context,
        AesBlockCryptoService crypto,
        IConfiguration configuration)
    {
        _context = context;
        _crypto = crypto;
        _configuration = configuration;
    }

    public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto request, CancellationToken ct)
    {
        if (!string.Equals(request.Criterio, "login", StringComparison.OrdinalIgnoreCase))
            return null;

        // Credenciales válidas por defecto o existentes en UserSessions
        var passwordHash = _crypto.ComputeSha256Hex(request.Password);
        var existingUser = await _context.UserSessions
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == request.Username, ct);

        var isDefaultAdmin =
            string.Equals(request.Username, "admin", StringComparison.OrdinalIgnoreCase) &&
            request.Password == "Asisya2026!";

        if (existingUser is not null && existingUser.PasswordHash != passwordHash && !isDefaultAdmin)
            return null;

        if (existingUser is null && !isDefaultAdmin)
            return null;

        var secretKey = _configuration["JwtSettings:SecretKey"]!;
        var issuer = _configuration["JwtSettings:Issuer"];
        var audience = _configuration["JwtSettings:Audience"];
        var expirationMinutes = int.TryParse(_configuration["JwtSettings:ExpirationMinutes"], out var mins)
            ? mins
            : 60;

        var expiresAt = DateTime.UtcNow.AddMinutes(expirationMinutes);
        var sessionId = Guid.NewGuid().ToString();

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, request.Username),
            new Claim(JwtRegisteredClaimNames.Jti, sessionId),
            new Claim("terminalId", request.TerminalId),
            new Claim(ClaimTypes.Role, "Admin")
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var jwt = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        var tokenString = new JwtSecurityTokenHandler().WriteToken(jwt);

        // Registrar sesión activa en PostgreSQL (Capa 2 + Capa 4)
        var session = new UserSession
        {
            SessionId = sessionId,
            Username = request.Username,
            PasswordHash = passwordHash,
            TerminalId = request.TerminalId,
            ActiveTokenHash = _crypto.ComputeSha256Hex(tokenString),
            ExpiresAt = expiresAt,
            IsActive = true,
            EncryptionKeyId = $"session:{sessionId}"
        };

        _context.UserSessions.Add(session);
        await _context.SaveChangesAsync(ct);

        return new LoginResponseDto(tokenString, expiresAt, request.TerminalId);
    }
}
