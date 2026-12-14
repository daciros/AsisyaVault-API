namespace AsisyaVault_API.Entities
{
    public class UserSession : BaseEntity
    {
        public string SessionId { get; set; } = Guid.NewGuid().ToString();
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string TerminalId { get; set; } = string.Empty;
        public string? ActiveTokenHash { get; set; }
        public DateTime ExpiresAt { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
