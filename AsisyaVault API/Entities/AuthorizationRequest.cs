namespace AsisyaVault_API.Entities
{
    public class AuthorizationRequest : BaseEntity
    {
        public string AuthorizationId { get; set; } = Guid.NewGuid().ToString();
        public string Origin { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public string TokenHash { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public bool IsUsed { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
