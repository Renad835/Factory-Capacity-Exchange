namespace factorycapacityexchange.DTOs
{
    public class OrderDto
    {
        public int OrderId { get; set; }

        public int RequestId { get; set; }

        public string ProductName { get; set; } = null!;

        public int QuotationId { get; set; }

        public int CompanyId { get; set; }

        public string CompanyName { get; set; } = null!;

        public int FactoryId { get; set; }

        public string FactoryName { get; set; } = null!;

        public DateTime OrderDate { get; set; }

        public decimal TotalPrice { get; set; }

        public string CurrentStatus { get; set; } = null!;

        public DateOnly? DeliveryDate { get; set; }
    }
}
