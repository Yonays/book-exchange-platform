# BookExchange — backend (ASP.NET Core Web API)

ASP.NET Core 8 Web API + EF Core (SQLite) + ASP.NET Core Identity + JWT.

## Запуск

Потрібно: [.NET SDK 8+](https://dotnet.microsoft.com/download) та інструмент `dotnet-ef`.

```bash
dotnet tool install --global dotnet-ef        # один раз
cd backend/BookExchange.Api
dotnet ef migrations add InitialCreate        # один раз: створює міграцію (папка Migrations/)
dotnet run                                    # застосує міграцію, додасть тестові дані, відкриє Swagger
```

Swagger: http://localhost:8080/swagger  
API: http://localhost:8080/api

Папку `Migrations/` після створення закоммітьте в git. Файл бази `bookexchange.db` створюється автоматично і ігнорується git.

## Тестові користувачі (лише Development)

`demo1@example.com` … `demo6@example.com`, пароль `Demo123!` — власники 6 тестових книг.

## Перевірка у Swagger

1. `POST /api/auth/register` або `/api/auth/login` → скопіюйте `token`.
2. Кнопка **Authorize** (вгорі) → вставте токен.
3. `GET /api/books`, `GET /api/books/{id}` працюють без токена; `POST/DELETE /api/books` і `/api/requests` — лише з токеном.

## Контракт API (для фронтенду)

Базовий URL: `http://localhost:8080/api` (`VITE_API_URL` у `frontend/.env`). Токен: `Authorization: Bearer <token>`.
Помилки мають вигляд `{ "message": "..." }`.

| Method | Path | Auth | Тіло / відповідь |
| --- | --- | --- | --- |
| POST | /auth/register | — | `{name,email,password}` → `{user:{id,name,email},token}` |
| POST | /auth/login | — | `{email,password}` → `{user:{id,name,email},token}` |
| GET | /books | — | `Book[]` (необов’язково `?genre=&type=`) |
| GET | /books/{id} | — | `Book` / 404 |
| POST | /books | ✔ | `{title,author,genre,condition,type,price,city,description}` → `Book` (201) |
| DELETE | /books/{id} | ✔ власник | 204 / 403 / 404 |
| GET | /requests | ✔ | `Request[]` (надіслані й отримані) |
| POST | /requests | ✔ | `{bookId,type,message}` → `Request` |
| PATCH | /requests/{id} | ✔ власник книги | `{status: "accepted"\|"rejected"}` → `Request` |

`Book`: `{id,title,author,genre,condition,type,price,city,description,owner,ownerId,cover}`, де `type` ∈ `sale|exchange|both`, `id` — число.  
`Request`: `{id,bookId,bookTitle,ownerId,owner,senderId,sender,type,message,status}`, де `type` ∈ `sale|exchange`, `status` ∈ `pending|accepted|rejected`.

## Структура

- `Models/` — сутності `ApplicationUser`, `Book`, `ExchangeRequest`
- `Data/` — `AppDbContext`, `DbSeeder`
- `Dtos/` — формати запитів і відповідей
- `Controllers/` — `AuthController`, `BooksController`, `RequestsController`
- `Services/TokenService.cs` — генерація JWT
- `appsettings.json` — рядок підключення, JWT, CORS

## Безпека

`Jwt:Key` в `appsettings.json` — лише для розробки. Для реального використання задайте свій ключ через
`dotnet user-secrets set "Jwt:Key" "<довгий випадковий рядок>"` або змінну середовища `Jwt__Key`.
