namespace AsisyaVault_API.Entities
{
    public class Order : BaseEntity
    {
        public string OrderId { get; set; } = Guid.NewGuid().ToString();
        public string? CustomerId { get; set; }
        public string? EmployeeId { get; set; }
        public DateTime? OrderDate { get; set; }
        public DateTime? RequiredDate { get; set; }
        public DateTime? ShippedDate { get; set; }
        public string? ShipVia { get; set; }
        public decimal? Freight { get; set; }
        public string? ShipName { get; set; }
        public string? ShipAddress { get; set; }
        public string? ShipCity { get; set; }
        public string? ShipRegion { get; set; }
        public string? ShipPostalCode { get; set; }
        public string? ShipCountry { get; set; }

        public Customer? Customer { get; set; }
        public Employee? Employee { get; set; }
        public Shipper? Shipper { get; set; }
        public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }
}
