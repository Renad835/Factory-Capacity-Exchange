namespace factorycapacityexchange.DTOs
{
    public class ManufacturingRequestDto
    {
        public int RequestId { get; set; }

        public int CompanyId { get; set; }

        public string CompanyName { get; set; } = null!;

        public int CategoryId { get; set; }

        public string CategoryName { get; set; } = null!;

        public string ProductName { get; set; } = null!;

        public string? Description { get; set; }

        public int Quantity { get; set; }

        public string? Material { get; set; }

        public DateOnly Deadline { get; set; }

        public string Status { get; set; } = null!;

        public DateTime CreatedAt { get; set; }
    }
}
