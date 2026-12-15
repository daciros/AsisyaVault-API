namespace AsisyaVault_API.Entities
{
    public class AuditLog
    {
        public string AuditId { get; set; } = Guid.NewGuid().ToString();
        public string EntityName { get; set; } = string.Empty;
        public string EntityId { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty; // "CREATE", "UPDATE", "DELETE"
        public string PerformedBy { get; set; } = "system";
        public string? OldValues { get; set; }
        public string? NewValues { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
