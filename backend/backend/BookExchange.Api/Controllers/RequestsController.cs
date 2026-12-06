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
[Route("api/requests")]
[Authorize]
public class RequestsController : ControllerBase
{
    private readonly AppDbContext _db;

    public RequestsController(AppDbContext db) => _db = db;

    private static readonly Expression<Func<ExchangeRequest, RequestDto>> ToDto = r => new RequestDto
    {
        Id = r.Id,
        BookId = r.BookId,
        BookTitle = r.Book.Title,
        OwnerId = r.Book.OwnerId,
        Owner = r.Book.Owner.DisplayName,
        SenderId = r.SenderId,
        Sender = r.Sender.DisplayName,
        Type = r.Type,
        Message = r.Message,
        Status = r.Status
    };

    /// <summary>Мої запити: надіслані мною і отримані на мої книги.</summary>
    [HttpGet]
    public async Task<ActionResult<List<RequestDto>>> GetMine()
    {
        var userId = User.GetUserId();

        return await _db.Requests.AsNoTracking()
            .Where(r => r.SenderId == userId || r.Book.OwnerId == userId)
            .OrderByDescending(r => r.Id)
            .Select(ToDto)
            .ToListAsync();
    }

    /// <summary>Надіслати запит власнику книги.</summary>
    [HttpPost]
    public async Task<ActionResult<RequestDto>> Create(CreateRequestDto dto)
    {
        var userId = User.GetUserId();
        if (userId is null) return Unauthorized();

        var book = await _db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == dto.BookId);
        if (book is null) return NotFound(new { message = "Книгу не знайдено." });

        if (book.OwnerId == userId)
            return BadRequest(new { message = "Це ваша книга." });

        if ((book.Type == "exchange" && dto.Type == "sale") || (book.Type == "sale" && dto.Type == "exchange"))
            return BadRequest(new { message = "Цей тип запиту недоступний для цієї книги." });

        var duplicate = await _db.Requests.AnyAsync(r =>
            r.BookId == dto.BookId && r.SenderId == userId && r.Status == "pending");
        if (duplicate)
            return Conflict(new { message = "Ви вже надіслали запит на цю книгу." });

        var request = new ExchangeRequest
        {
            BookId = dto.BookId,
            SenderId = userId,
            Type = dto.Type,
            Message = dto.Message.Trim()
        };

        _db.Requests.Add(request);
        await _db.SaveChangesAsync();

        var created = await _db.Requests.AsNoTracking().Where(r => r.Id == request.Id).Select(ToDto).FirstAsync();
        return Ok(created);
    }

    /// <summary>Прийняти або відхилити запит (лише власник книги, лише для pending).</summary>
    [HttpPatch("{id:int}")]
    public async Task<ActionResult<RequestDto>> UpdateStatus(int id, UpdateRequestStatusDto dto)
    {
        var request = await _db.Requests.Include(r => r.Book).FirstOrDefaultAsync(r => r.Id == id);
        if (request is null) return NotFound(new { message = "Запит не знайдено." });

        if (request.Book.OwnerId != User.GetUserId())
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Запит недоступний." });

        if (request.Status != "pending")
            return Conflict(new { message = "Запит уже опрацьовано." });

        request.Status = dto.Status;
        await _db.SaveChangesAsync();

        var updated = await _db.Requests.AsNoTracking().Where(r => r.Id == id).Select(ToDto).FirstAsync();
        return Ok(updated);
    }
}
