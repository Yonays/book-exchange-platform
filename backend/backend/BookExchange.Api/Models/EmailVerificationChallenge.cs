namespace BookExchange.Api.Models;

public class EmailVerificationChallenge
{
    public string Id { get; set; } = "";
    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    public string Email { get; set; } = "";
    public string CodeHash { get; set; } = "";іі
    public DateTime ExpiresAt { get; set; }
    public DateTime ResendAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int Attempts { get; set; }
    public int ResendCount { get; set; }
    public bool IsUsed { get; set; }
}