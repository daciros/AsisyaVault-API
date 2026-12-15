namespace AsisyaVault_API.Entities
{
    public class User : BaseEntity
    {
        public string UserId { get; set; } = Guid.NewGuid().ToString();
        public string Username { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string PasswordHash { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string RoleId { get; set; } = string.Empty;
        public string? EmployeeId { get; set; }
        public bool IsActive { get; set; } = true;

        public Role Role { get; set; } = null!;
        public Employee? Employee { get; set; }
    }
}
