namespace factorycapacityexchange.DTOs
{
    public class OrderStatusHistoryDto
    {
        public int StatusHistoryId { get; set; }

        public int OrderId { get; set; }

        public string Status { get; set; } = null!;

        public string? Notes { get; set; }

        public DateTime UpdatedAt { get; set; }
    }
}
