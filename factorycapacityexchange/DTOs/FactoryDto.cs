namespace factorycapacityexchange.DTOs
{
    public class FactoryDto
    {
        public int FactoryId { get; set; }

        public string FactoryName { get; set; } = null!;

        public string? City { get; set; }

        public string? Address { get; set; }

        public string? Description { get; set; }

        public string VerificationStatus { get; set; } = null!;

        public decimal? OnTimeDeliveryRate { get; set; }
    }
}
