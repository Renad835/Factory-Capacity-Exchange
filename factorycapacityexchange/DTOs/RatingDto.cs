namespace factorycapacityexchange.DTOs
{
    public class RatingDto
    {
        public int RatingId { get; set; }

        public int OrderId { get; set; }

        public int CompanyId { get; set; }

        public string CompanyName { get; set; } = null!;

        public int FactoryId { get; set; }

        public string FactoryName { get; set; } = null!;

        public int Score { get; set; }

        public string? Review { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
