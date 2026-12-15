using AsisyaVault_API.DTOs;
using AsisyaVault_API.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AsisyaVault_API.Controllers;

[ApiController]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IValidator<AuthorizeRequestDto> _authorizeValidator;
    private readonly IValidator<LoginRequestDto> _loginValidator;

    public AuthController(
        IAuthService authService,
        IValidator<AuthorizeRequestDto> authorizeValidator,
        IValidator<LoginRequestDto> loginValidator)
    {
        _authService = authService;
        _authorizeValidator = authorizeValidator;
        _loginValidator = loginValidator;
    }

    /// <summary>
    /// Primera petición a la API: recibe origen e IP, genera un JWT de autorización para el login y lo guarda en la tabla Authorizations.
    /// </summary>
    [HttpPost("/Auth/authorize")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthorizeResponseDto>> Authorize(
        [FromBody] AuthorizeRequestDto request,
        CancellationToken ct)
    {
        var validation = await _authorizeValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var forwardedIp = Request.Headers["X-Forwarded-For"].FirstOrDefault()?.Split(',').FirstOrDefault()?.Trim();
        var resolvedIp = !string.IsNullOrWhiteSpace(forwardedIp)
            ? forwardedIp
            : HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";

        var response = await _authService.AuthorizeAsync(request, resolvedIp, ct);
        return Ok(response);
    }

    /// <summary>
    /// Requiere el JWT obtenido en POST /Auth/authorize (Bearer Token) para autorizar el login.
    /// </summary>
    [HttpPost("/Auth/login")]
    [Authorize]
    public async Task<ActionResult<LoginResponseDto>> Login(
        [FromBody] LoginRequestDto request,
        CancellationToken ct)
    {
        var validation = await _loginValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return BadRequest(validation.Errors.Select(e => new { e.PropertyName, e.ErrorMessage }));

        var purpose = User.FindFirst("purpose")?.Value;
        if (!string.Equals(purpose, "login_authorization", StringComparison.Ordinal))
            return Unauthorized(new { message = "Se requiere un token válido de /Auth/authorize para iniciar sesión." });

        var authHeader = Request.Headers.Authorization.ToString();
        var bearerToken = authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? authHeader["Bearer ".Length..].Trim()
            : string.Empty;

        var response = await _authService.LoginAsync(request, bearerToken, ct);
        if (response is null)
            return Unauthorized(new { message = "Autorización inválida/expirada o credenciales incorrectas." });

        return Ok(response);
    }
}
