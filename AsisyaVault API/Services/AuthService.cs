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

    public async Task<AuthorizeResponseDto> AuthorizeAsync(
        AuthorizeRequestDto request,
        string resolvedIp,
        CancellationToken ct)
    {
        var secretKey = _configuration["JwtSettings:SecretKey"]!;
        var issuer = _configuration["JwtSettings:Issuer"];
        var audience = _configuration["JwtSettings:Audience"];

        var authorizationId = Guid.NewGuid().ToString();
        var ipAddress = string.IsNullOrWhiteSpace(request.IpAddress) ? resolvedIp : request.IpAddress.Trim();
        var origin = request.Origin.Trim();
        var expiresAt = DateTime.UtcNow.AddMinutes(15);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Jti, authorizationId),
            new Claim("purpose", "login_authorization"),
            new Claim("origin", origin),
            new Claim("ip", ipAddress)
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

        var record = new AuthorizationRequest
        {
            AuthorizationId = authorizationId,
            Origin = origin,
            IpAddress = ipAddress,
            TokenHash = _crypto.ComputeSha256Hex(tokenString),
            ExpiresAt = expiresAt,
            IsUsed = false,
            IsActive = true,
            EncryptionKeyId = $"auth:{authorizationId}"
        };

        _context.Authorizations.Add(record);
        await _context.SaveChangesAsync(ct);

        return new AuthorizeResponseDto(authorizationId, tokenString, origin, ipAddress, expiresAt);
    }

    public async Task<LoginResponseDto?> LoginAsync(
        LoginRequestDto request,
        string authorizationBearerToken,
        CancellationToken ct)
    {
        if (!string.Equals(request.Criterio, "login", StringComparison.OrdinalIgnoreCase))
            return null;

        // Validar que el JWT de pre-autorización exista en la tabla Authorizations, esté activo y vigente
        var preAuthHash = _crypto.ComputeSha256Hex(authorizationBearerToken);
        var authorization = await _context.Authorizations
            .FirstOrDefaultAsync(a =>
                a.TokenHash == preAuthHash &&
                a.IsActive &&
                !a.IsUsed &&
                a.ExpiresAt > DateTime.UtcNow, ct);

        if (authorization is null)
            return null;

        // Validar credenciales contra la tabla Users
        var passwordHash = _crypto.ComputeSha256Hex(request.Password);
        var user = await _context.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u =>
                u.Username == request.Username &&
                u.PasswordHash == passwordHash &&
                u.IsActive, ct);

        if (user is null)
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
            new Claim(JwtRegisteredClaimNames.Sub, user.Username),
            new Claim(ClaimTypes.NameIdentifier, user.Username),
            new Claim(JwtRegisteredClaimNames.Jti, sessionId),
            new Claim("userId", user.UserId),
            new Claim("terminalId", request.TerminalId),
            new Claim("origin", authorization.Origin),
            new Claim("ip", authorization.IpAddress),
            new Claim(ClaimTypes.Role, user.Role?.RoleName ?? "Usuario")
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

        // Marcar pre-autorización como utilizada y registrar la sesión activa
        authorization.IsUsed = true;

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
