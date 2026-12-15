using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using AsisyaVault_API.Persistence;
using AsisyaVault_API.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AsisyaVault_API.Controllers;

[ApiController]
[Authorize]
public class RolesController : ControllerBase
{
    private readonly AsisyaVaultDbContext _context;

    public RolesController(AsisyaVaultDbContext context) => _context = context;

    [HttpGet("/Roles")]
    public async Task<ActionResult<IReadOnlyList<RoleResponseDto>>> GetAll(CancellationToken ct)
    {
        var roles = await _context.Roles.AsNoTracking()
            .OrderBy(r => r.RoleName)
            .Select(r => new RoleResponseDto(r.RoleId, r.RoleName, r.Description))
            .ToListAsync(ct);
        return Ok(roles);
    }

    [HttpPost("/Roles")]
    public async Task<ActionResult<RoleResponseDto>> Create([FromBody] CreateRoleDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.RoleName))
            return BadRequest(new { message = "RoleName es requerido." });

        var role = new Role
        {
            RoleName = dto.RoleName.Trim(),
            Description = dto.Description?.Trim(),
            EncryptionKeyId = "layer4:default"
        };

        _context.Roles.Add(role);
        await _context.SaveChangesAsync(ct);

        var response = new RoleResponseDto(role.RoleId, role.RoleName, role.Description);
        return Created($"/Roles/{role.RoleId}", response);
    }
}

[ApiController]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly AsisyaVaultDbContext _context;
    private readonly AesBlockCryptoService _crypto;

    public UsersController(AsisyaVaultDbContext context, AesBlockCryptoService crypto)
    {
        _context = context;
        _crypto = crypto;
    }

    [HttpGet("/Users")]
    public async Task<ActionResult<PagedResultDto<UserResponseDto>>> GetPaged(
        [FromQuery] UserFilterDto filter,
        CancellationToken ct)
    {
        var page = Math.Max(1, filter.Page);
        var size = Math.Clamp(filter.Size, 1, 100);

        var query = _context.Users.AsNoTracking().Include(u => u.Role).AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(u =>
                EF.Functions.ILike(u.Username, $"%{term}%") ||
                EF.Functions.ILike(u.FirstName, $"%{term}%") ||
                EF.Functions.ILike(u.LastName, $"%{term}%"));
        }

        if (!string.IsNullOrWhiteSpace(filter.RoleName))
            query = query.Where(u => EF.Functions.ILike(u.Role.RoleName, filter.RoleName.Trim()));

        if (filter.IsActive.HasValue)
            query = query.Where(u => u.IsActive == filter.IsActive.Value);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(u => new UserResponseDto(
                u.UserId,
                u.Username,
                u.Email,
                u.FirstName,
                u.LastName,
                u.RoleId,
                u.Role.RoleName,
                u.EmployeeId,
                u.IsActive,
                u.CreatedAt))
            .ToListAsync(ct);

        return Ok(new PagedResultDto<UserResponseDto>(items, total, page, size));
    }

    /// <summary>
    /// Registra un usuario en Users. Si el rol es "Empleado", crea automáticamente el registro en Employees y lo vincula.
    /// </summary>
    [HttpPost("/Users")]
    public async Task<ActionResult<UserResponseDto>> Create([FromBody] CreateUserDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
            return BadRequest(new { message = "Username y Password son requeridos." });

        var role = await _context.Roles.FirstOrDefaultAsync(
            r => r.RoleId == dto.RoleId || r.RoleName.ToLower() == dto.RoleId.ToLower(), ct);

        if (role is null)
            return NotFound(new { message = $"El rol '{dto.RoleId}' no existe." });

        var exists = await _context.Users.AnyAsync(u => u.Username == dto.Username.Trim(), ct);
        if (exists)
            return Conflict(new { message = $"El usuario '{dto.Username}' ya existe." });

        string? employeeId = null;

        // Si el rol es Empleado, registrar automáticamente en la tabla Employees
        if (string.Equals(role.RoleName, "Empleado", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role.RoleName, "Employee", StringComparison.OrdinalIgnoreCase))
        {
            var employee = new Employee
            {
                FirstName = dto.FirstName.Trim(),
                LastName = dto.LastName.Trim(),
                Title = dto.Title?.Trim() ?? "Empleado",
                City = dto.City?.Trim(),
                Country = dto.Country?.Trim(),
                HomePhone = dto.HomePhone?.Trim(),
                HireDate = DateTime.UtcNow,
                EncryptionKeyId = "layer4:default"
            };
            _context.Employees.Add(employee);
            employeeId = employee.EmployeeId;
        }

        var user = new User
        {
            Username = dto.Username.Trim(),
            Email = dto.Email?.Trim(),
            PasswordHash = _crypto.ComputeSha256Hex(dto.Password),
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            RoleId = role.RoleId,
            EmployeeId = employeeId,
            IsActive = true,
            EncryptionKeyId = "layer4:default"
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync(ct);

        var response = new UserResponseDto(
            user.UserId,
            user.Username,
            user.Email,
            user.FirstName,
            user.LastName,
            user.RoleId,
            role.RoleName,
            user.EmployeeId,
            user.IsActive,
            user.CreatedAt);

        return Created($"/Users/{user.UserId}", response);
    }
}

[ApiController]
[Authorize]
public class AuditLogsController : ControllerBase
{
    private readonly AsisyaVaultDbContext _context;

    public AuditLogsController(AsisyaVaultDbContext context) => _context = context;

    [HttpGet("/AuditLogs")]
    public async Task<ActionResult<PagedResultDto<AuditLogResponseDto>>> GetPaged(
        [FromQuery] AuditLogFilterDto filter,
        CancellationToken ct)
    {
        var page = Math.Max(1, filter.Page);
        var size = Math.Clamp(filter.Size, 1, 100);

        var query = _context.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.EntityName))
            query = query.Where(a => EF.Functions.ILike(a.EntityName, $"%{filter.EntityName.Trim()}%"));

        if (!string.IsNullOrWhiteSpace(filter.EntityId))
            query = query.Where(a => a.EntityId == filter.EntityId.Trim());

        if (!string.IsNullOrWhiteSpace(filter.Action))
            query = query.Where(a => EF.Functions.ILike(a.Action, filter.Action.Trim()));

        if (!string.IsNullOrWhiteSpace(filter.PerformedBy))
            query = query.Where(a => EF.Functions.ILike(a.PerformedBy, $"%{filter.PerformedBy.Trim()}%"));

        if (filter.DateFrom.HasValue)
            query = query.Where(a => a.Timestamp >= filter.DateFrom.Value);

        if (filter.DateTo.HasValue)
            query = query.Where(a => a.Timestamp <= filter.DateTo.Value);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(a => a.Timestamp)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(a => new AuditLogResponseDto(
                a.AuditId,
                a.EntityName,
                a.EntityId,
                a.Action,
                a.PerformedBy,
                a.OldValues,
                a.NewValues,
                a.Timestamp))
            .ToListAsync(ct);

        return Ok(new PagedResultDto<AuditLogResponseDto>(items, total, page, size));
    }
}
