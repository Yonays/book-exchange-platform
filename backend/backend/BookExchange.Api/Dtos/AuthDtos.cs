using System.ComponentModel.DataAnnotations;

namespace BookExchange.Api.Dtos;

public class RegisterDto
{
    [Required(ErrorMessage = "Введіть ім’я."), StringLength(80, MinimumLength = 2, ErrorMessage = "Ім’я має містити від 2 до 80 символів.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Введіть електронну пошту."), EmailAddress(ErrorMessage = "Некоректна електронна пошта.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Введіть пароль.")]
    public string Password { get; set; } = "";
}

public class LoginDto
{
    [Required(ErrorMessage = "Введіть електронну пошту.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Введіть пароль.")]
    public string Password { get; set; } = "";
}

public class UserDto
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
}

public class AuthResponse
{
    public UserDto User { get; set; } = new();
    public string Token { get; set; } = "";
}
