using System.ComponentModel.DataAnnotations;

namespace BookExchange.Api.Dtos;

public class RequestDto
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public string BookTitle { get; set; } = "";
    public string OwnerId { get; set; } = "";
    public string Owner { get; set; } = "";
    public string SenderId { get; set; } = "";
    public string Sender { get; set; } = "";
    public string Type { get; set; } = "";
    public string Message { get; set; } = "";
    public string Status { get; set; } = "";
}

public class CreateRequestDto
{
    [Required]
    public int BookId { get; set; }

    [Required, RegularExpression("^(sale|exchange)$", ErrorMessage = "Тип запиту має бути sale або exchange.")]
    public string Type { get; set; } = "";

    [Required(ErrorMessage = "Введіть повідомлення."), StringLength(1000)]
    public string Message { get; set; } = "";
}

public class UpdateRequestStatusDto
{
    [Required, RegularExpression("^(accepted|rejected)$", ErrorMessage = "Статус має бути accepted або rejected.")]
    public string Status { get; set; } = "";
}
