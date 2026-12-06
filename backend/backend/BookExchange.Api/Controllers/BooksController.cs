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

    public BooksController(AppDbContext db) => _db = db;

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
        Cover = b.Cover
    };

    /// <summary>Список книг (новіші зверху). Необов'язкові фільтри: genre, type.</summary>
    [HttpGet]
    public async Task<ActionResult<List<BookDto>>> GetAll([FromQuery] string? genre, [FromQuery] string? type)
    {
        var query = _db.Books.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(genre)) query = query.Where(b => b.Genre == genre);
        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(b => b.Type == type);

        return await query.OrderByDescending(b => b.Id).Select(ToDto).ToListAsync();
    }

    /// <summary>Деталі однієї книги.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookDto>> GetById(int id)
    {
        var book = await _db.Books.AsNoTracking().Where(b => b.Id == id).Select(ToDto).FirstOrDefaultAsync();
        return book is null ? NotFound(new { message = "Книгу не знайдено." }) : book;
    }

    /// <summary>Додати оголошення (потрібен токен).</summary>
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

    /// <summary>Видалити власне оголошення (потрібен токен).</summary>
    [HttpDelete("{id:int}")]
    [Authorize]
    public async Task<IActionResult> Delete(int id)
    {
        var book = await _db.Books.FindAsync(id);
        if (book is null) return NotFound(new { message = "Книгу не знайдено." });

        if (book.OwnerId != User.GetUserId())
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Це не ваше оголошення." });

        _db.Books.Remove(book);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
