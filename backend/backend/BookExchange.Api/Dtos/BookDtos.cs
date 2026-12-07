using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace BookExchange.Api.Dtos;

/// <summary>Формат, який очікує фронтенд (frontend/src/data.js).</summary>
public class BookDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string Genre { get; set; } = "";
    public string Condition { get; set; } = "";
    public string Type { get; set; } = "";
    public decimal Price { get; set; }
    public string City { get; set; } = "";
    public string Description { get; set; } = "";
    public string Owner { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public int Cover { get; set; }
    public string? ImageUrl { get; set; }
}

public class CreateBookDto
{
    [Required(ErrorMessage = "Введіть назву книги."), StringLength(120)]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Введіть автора."), StringLength(120)]
    public string Author { get; set; } = "";

    [Required(ErrorMessage = "Оберіть жанр."), StringLength(50)]
    public string Genre { get; set; } = "";

    [Required(ErrorMessage = "Оберіть стан книги."), StringLength(50)]
    public string Condition { get; set; } = "";

    [Required, RegularExpression("^(sale|exchange|both)$", ErrorMessage = "Тип має бути sale, exchange або both.")]
    public string Type { get; set; } = "";

    [Range(0, 1000000, ErrorMessage = "Некоректна ціна.")]
    public decimal Price { get; set; }

    [Required(ErrorMessage = "Введіть місто."), StringLength(80)]
    public string City { get; set; } = "";

    [Required(ErrorMessage = "Введіть опис."), StringLength(2000)]
    public string Description { get; set; } = "";
}

public class CreateBookWithImageDto
{
    [Required(ErrorMessage = "Введіть назву книги."), StringLength(120)]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Введіть автора."), StringLength(120)]
    public string Author { get; set; } = "";

    [Required(ErrorMessage = "Оберіть жанр."), StringLength(50)]
    public string Genre { get; set; } = "";

    [Required(ErrorMessage = "Оберіть стан книги."), StringLength(50)]
    public string Condition { get; set; } = "";

    [Required, RegularExpression("^(sale|exchange|both)$", ErrorMessage = "Тип має бути sale, exchange або both.")]
    public string Type { get; set; } = "";

    public string? Price { get; set; }

    [Required(ErrorMessage = "Введіть місто."), StringLength(80)]
    public string City { get; set; } = "";

    [Required(ErrorMessage = "Введіть опис."), StringLength(2000)]
    public string Description { get; set; } = "";

    public IFormFile? Image { get; set; }
}