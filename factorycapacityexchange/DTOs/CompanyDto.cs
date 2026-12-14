namespace factorycapacityexchange.DTOs
{
    public class CompanyDto
    {
        public int CompanyId { get; set; }

        public int UserId { get; set; }

        public string CompanyName { get; set; } = null!;

        public string? City { get; set; }

        public string? Address { get; set; }

        public string? Description { get; set; }
    }
}
