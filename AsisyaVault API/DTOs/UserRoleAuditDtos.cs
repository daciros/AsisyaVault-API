namespace AsisyaVault_API.DTOs;

public record CreateRoleDto(string RoleName, string? Description);
public record RoleResponseDto(string RoleId, string RoleName, string? Description);

public record CreateUserDto(
    string Username,
    string Password,
    string FirstName,
    string LastName,
    string RoleId,
    string? Email = null,
    string? Title = null,
    string? City = null,
    string? Country = null,
    string? HomePhone = null
);

public record UserResponseDto(
    string UserId,
    string Username,
    string? Email,
    string FirstName,
    string LastName,
    string RoleId,
    string RoleName,
    string? EmployeeId,
    bool IsActive,
    DateTime CreatedAt
);

public class UserFilterDto
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
    public string? Search { get; set; }
    public string? RoleName { get; set; }
    public bool? IsActive { get; set; }
}

public record AuditLogResponseDto(
    string AuditId,
    string EntityName,
    string EntityId,
    string Action,
    string PerformedBy,
    string? OldValues,
    string? NewValues,
    DateTime Timestamp
);

public class AuditLogFilterDto
{
    public int Page { get; set; } = 1;
    public int Size { get; set; } = 20;
    public string? EntityName { get; set; }
    public string? EntityId { get; set; }
    public string? Action { get; set; }
    public string? PerformedBy { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
}
