namespace RP.Rag.Application.Models;

public sealed class AppUser
{
    public string UserId { get; set; } = "";
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public bool IsAdmin { get; set; }
}

