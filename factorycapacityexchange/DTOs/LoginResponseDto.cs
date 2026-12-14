namespace factorycapacityexchange.DTOs
{
    public class LoginResponseDto
    {
        public string AccessToken { get; set; } = null!;

        public string TokenType { get; set; } = "Bearer";

        public DateTime ExpiresAtUtc { get; set; }

        public UserDto User { get; set; } = null!;
    }
}
