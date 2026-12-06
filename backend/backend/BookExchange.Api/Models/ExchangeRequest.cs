namespace BookExchange.Api.Models;

public class ExchangeRequest
{
    public int Id { get; set; }

    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    public string SenderId { get; set; } = "";
    public ApplicationUser Sender { get; set; } = null!;

    /// <summary>sale | exchange</summary>
    public string Type { get; set; } = "sale";

    public string Message { get; set; } = "";

    /// <summary>pending | accepted | rejected</summary>
    public string Status { get; set; } = "pending";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
