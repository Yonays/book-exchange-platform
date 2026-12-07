using System.Globalization;
using System.Linq.Expressions;
using BookExchange.Api.Data;
using BookExchange.Api.Dtos;
using BookExchange.Api.Models;
using BookExchange.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookExchange.Api.Controllers;

[ApiController]
[Route("api/books")]
public class BooksController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp"
    };

    public BooksController(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    private static readonly Expression<Func<Book, BookDto>> ToDto = b => new BookDto
    {
        Id = b.Id,
        Title = b.Title,
        Author = b.Author,
        Genre = b.Genre,
        Condition = b.Condition,
        Type = b.Type,
        Price = b.Price,
        City = b.City,
        Description = b.Description,
        Owner = b.Owner.DisplayName,
        OwnerId = b.OwnerId,
        Cover = b.Cover,
        ImageUrl = b.ImageUrl
    };

    /// <summary>Список книг (новіші зверху). Необов'язкові фільтри: genre, type, hasCover.</summary>
    [HttpGet]
    public async Task<ActionResult<List<BookDto>>> GetAll([FromQuery] string? genre, [FromQuery] string? type, [FromQuery] bool? hasCover)
    {
        var query = _db.Books.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(genre)) query = query.Where(b => b.Genre == genre);
        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(b => b.Type == type);
        if (hasCover.HasValue)
        {
            query = hasCover.Value
                ? query.Where(b => !string.IsNullOrEmpty(b.ImageUrl))
                : query.Where(b => string.IsNullOrEmpty(b.ImageUrl));
        }

        return await query.OrderByDescending(b => b.Id).Select(ToDto).ToListAsync();
    }

    /// <summary>Деталі однієї книги.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookDto>> GetById(int id)
    {
        var book = await _db.Books.AsNoTracking().Where(b => b.Id == id).Select(ToDto).FirstOrDefaultAsync();
        return book is null ? NotFound(new { message = "Книгу не знайдено." }) : book;
    }

    /// <summary>Додати оголошення (JSON, без фото, потрібен токен).</summary>
    [HttpPost]
    [Authorize]
    public async Task<ActionResult<BookDto>> Create(CreateBookDto dto)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var book = new Book
        {
            Title = dto.Title.Trim(),
            Author = dto.Author.Trim(),
            Genre = dto.Genre.Trim(),
            Condition = dto.Condition.Trim(),
            Type = dto.Type,
            Price = dto.Type == "exchange" ? 0 : dto.Price,
            City = dto.City.Trim(),
            Description = dto.Description.Trim(),
            Cover = Random.Shared.Next(0, 6),
            OwnerId = userId
        };

        _db.Books.Add(book);
        await _db.SaveChangesAsync();

        var created = await _db.Books.AsNoTracking().Where(b => b.Id == book.Id).Select(ToDto).FirstAsync();
        return CreatedAtAction(nameof(GetById), new { id = book.Id }, created);
    }

    /// <summary>Додати оголошення разом із фото (multipart/form-data, JPG/PNG/WEBP до 5 МБ).</summary>
    [HttpPost("with-image")]
    [Authorize]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<ActionResult<BookDto>> CreateWithImage([FromForm] CreateBookWithImageDto dto)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        decimal price = 0;
        if (dto.Type != "exchange")
        {
            var rawPrice = (dto.Price ?? "").Trim().Replace(',', '.');
            if (!decimal.TryParse(rawPrice, NumberStyles.Number, CultureInfo.InvariantCulture, out price) || price < 0 || price > 1000000)
                return BadRequest(new { message = "Некоректна ціна." });
        }

        string? imageUrl = null;
        if (dto.Image is not null)
        {
            if (dto.Image.Length == 0)
                return BadRequest(new { message = "Файл порожній." });

            if (dto.Image.Length > 5 * 1024 * 1024)
                return BadRequest(new { message = "Максимальний розмір фото — 5 МБ." });

            var ext = Path.GetExtension(dto.Image.FileName);
            if (!AllowedExtensions.Contains(ext) || !AllowedContentTypes.Contains(dto.Image.ContentType))
                return BadRequest(new { message = "Дозволені лише зображення JPG, PNG або WEBP." });

            var folder = Path.Combine(GetWebRoot(), "uploads", "books");
            Directory.CreateDirectory(folder);

            var fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
            var filePath = Path.Combine(folder, fileName);

            await using (var stream = new FileStream(filePath, FileMode.Create))
                await dto.Image.CopyToAsync(stream);

            imageUrl = $"/uploads/books/{fileName}";
        }

        var book = new Book
        {
            Title = dto.Title.Trim(),
            Author = dto.Author.Trim(),
            Genre = dto.Genre.Trim(),
            Condition = dto.Condition.Trim(),
            Type = dto.Type,
            Price = price,
            City = dto.City.Trim(),
            Description = dto.Description.Trim(),
            Cover = Random.Shared.Next(0, 6),
            ImageUrl = imageUrl,
            OwnerId = userId
        };

        _db.Books.Add(book);
        await _db.SaveChangesAsync();

        var created = await _db.Books.AsNoTracking().Where(b => b.Id == book.Id).Select(ToDto).FirstAsync();
        return CreatedAtAction(nameof(GetById), new { id = book.Id }, created);
    }

    /// <summary>Видалити власне оголошення (потрібен токен).</summary>
    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<IActionResult> Delete(int id)
    {
        var book = await _db.Books.FindAsync(id);
        if (book is null) return NotFound(new { message = "Книгу не знайдено." });

        if (book.OwnerId != User.GetUserId())
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Це не ваше оголошення." });

        DeleteLocalImage(book.ImageUrl);

        _db.Books.Remove(book);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private string GetWebRoot() =>
        _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");

    private void DeleteLocalImage(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl) || !imageUrl.StartsWith("/uploads/")) return;
        var filePath = Path.Combine(GetWebRoot(), "uploads", "books", Path.GetFileName(imageUrl));
        if (System.IO.File.Exists(filePath))
            System.IO.File.Delete(filePath);
    }
}
