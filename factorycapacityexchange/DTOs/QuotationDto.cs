namespace factorycapacityexchange.DTOs
{
    public class QuotationDto
    {
        public int QuotationId { get; set; }

        public int RequestId { get; set; }

        public string ProductName { get; set; } = null!;

        public int CompanyId { get; set; }

        public string CompanyName { get; set; } = null!;

        public int FactoryId { get; set; }

        public string FactoryName { get; set; } = null!;

        public decimal Price { get; set; }

        public int DeliveryDays { get; set; }

        public string? Notes { get; set; }

        public string Status { get; set; } = null!;

        public DateTime CreatedAt { get; set; }
    }
}
