namespace AsisyaVault_API.Entities
{
    public class Shipper : BaseEntity
    {
        public string ShipperId { get; set; } = Guid.NewGuid().ToString();
        public string CompanyName { get; set; } = string.Empty;
        public string? Phone { get; set; }

        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
