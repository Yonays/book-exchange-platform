namespace BookExchange.Api.Models;

public class Book
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string Genre { get; set; } = "";
    public string Condition { get; set; } = "";

    /// <summary>sale | exchange | both</summary>
    public string Type { get; set; } = "sale";

    public decimal Price { get; set; }
    public string City { get; set; } = "";
    public string Description { get; set; } = "";

    /// <summary>Номер стилізованої обкладинки 0–5 (фронтенд малює її в CSS).</summary>
    public int Cover { get; set; }

    /// <summary>Шлях до завантаженого фото книги (наприклад, /uploads/books/xxx.jpg).</summary>
    public string? ImageUrl { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string OwnerId { get; set; } = "";
    public ApplicationUser Owner { get; set; } = null!;

    public List<ExchangeRequest> Requests { get; set; } = new();
}