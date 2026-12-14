namespace AsisyaVault_API.Entities
{
    public abstract class BaseEntity
    {
        public string? EncryptionKeyId { get; set; }
        public string? EncryptionIV { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}
