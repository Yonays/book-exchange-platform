using Microsoft.AspNetCore.Identity;

namespace BookExchange.Api.Models;

public class ApplicationUser : IdentityUser
{
    /// <summary>Ім'я, яке бачать інші користувачі (поле name у фронтенді).</summary>
    public string DisplayName { get; set; } = "";
}
