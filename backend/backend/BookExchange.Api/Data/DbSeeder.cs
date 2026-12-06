using BookExchange.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace BookExchange.Api.Data;

/// <summary>Тестові дані (ті самі 6 книг, що в frontend/src/data.js). Запускається лише в Development.</summary>
public static class DbSeeder
{
    public const string DemoPassword = "Demo123!";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();

        if (db.Books.Any()) return;

        var names = new[] { "Марія", "Олександр", "Анна", "Петро", "Ірина", "Софія" };
        var owners = new List<ApplicationUser>();

        for (var i = 0; i < names.Length; i++)
        {
            var email = $"demo{i + 1}@example.com";
            var user = await users.FindByEmailAsync(email);
            if (user is null)
            {
                user = new ApplicationUser { UserName = email, Email = email, DisplayName = names[i] };
                var result = await users.CreateAsync(user, DemoPassword);
                if (!result.Succeeded)
                    throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
            }
            owners.Add(user);
        }

        Book B(int owner, int cover, string title, string author, string genre, string condition,
               string type, decimal price, string city, string description) => new()
        {
            OwnerId = owners[owner].Id, Cover = cover, Title = title, Author = author, Genre = genre,
            Condition = condition, Type = type, Price = price, City = city, Description = description
        };

        db.Books.AddRange(
            B(0, 0, "1984", "Джордж Орвелл", "Класика", "Хороший", "sale", 350, "Кошице",
              "Антиутопія про суспільство тотального контролю. Книга в хорошому стані."),
            B(1, 1, "Гобіт", "Дж. Р. Р. Толкін", "Фентезі", "Як нова", "exchange", 0, "Кошице",
              "Пригоди Більбо Беґінса. Обміняю на інше фентезі."),
            B(2, 2, "Дюна", "Френк Герберт", "Фантастика", "Хороший", "both", 600, "Ужгород",
              "Класика наукової фантастики про пустельну планету Арракіс."),
            B(3, 3, "Шерлок Голмс", "Артур Конан Дойл", "Детектив", "Як нова", "sale", 450, "Братислава",
              "Збірка детективних історій. Без пошкоджень."),
            B(4, 4, "Атомні звички", "Джеймс Клір", "Саморозвиток", "Хороший", "both", 500, "Кошице",
              "Практичні поради для формування корисних звичок."),
            B(5, 5, "Маленький принц", "Антуан де Сент-Екзюпері", "Класика", "Задовільний", "exchange", 0, "Пряшів",
              "Філософська казка. Є невеликі сліди використання.")
        );

        await db.SaveChangesAsync();
    }
}
