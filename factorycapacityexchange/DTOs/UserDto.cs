namespace factorycapacityexchange.DTOs
{
    public class UserDto
    {
        public int UserId { get; set; }

        public string Name { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string? Phone { get; set; }

        public string Role { get; set; } = null!;

        public DateTime CreatedAt { get; set; }
    }
}
