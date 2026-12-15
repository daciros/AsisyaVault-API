namespace AsisyaVault_API.Entities
{
    public class Role : BaseEntity
    {
        public string RoleId { get; set; } = Guid.NewGuid().ToString();
        public string RoleName { get; set; } = string.Empty; // "Admin", "Empleado", "Cliente"
        public string? Description { get; set; }

        public ICollection<User> Users { get; set; } = new List<User>();
    }
}
