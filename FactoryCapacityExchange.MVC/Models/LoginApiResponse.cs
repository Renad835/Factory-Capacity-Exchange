namespace FactoryCapacityExchange.MVC.Models;

public sealed class LoginApiResponse
{
    public string? AccessToken { get; set; }

    public string? TokenType { get; set; }

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public LoginApiUser? User { get; set; }
}

public sealed class LoginApiUser
{
    public int UserId { get; set; }

    public string? Name { get; set; }

    public string? Email { get; set; }

    public string? Role { get; set; }
}
