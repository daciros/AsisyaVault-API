namespace AsisyaVault_API.Entities
{
    public class Category : BaseEntity
    {
        public string CategoryId { get; set; } = Guid.NewGuid().ToString();
        public string CategoryName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public byte[]? Picture { get; set; }

        // Navegación
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
