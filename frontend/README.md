# BookExchange — React frontend

Навчальний проєкт для продажу та обміну книгами. Лише frontend, без змін backend.

## Запуск

Встановіть Node.js 20+ (рекомендовано 22 LTS). Відкрийте цю папку у VS Code:

```bash
npm install
npm run dev
```

Спочатку запустіть backend в окремому терміналі з папки `backend/backend/BookExchange.Api`: `dotnet run`. Відкрийте адресу, яку покаже Vite (зазвичай http://localhost:5173).

`npm run build` — production-збірка, `npm run preview` — локальний перегляд збірки.

## Що реалізовано

- Каталог із шістьма демонстраційними книгами, пошук, фільтри, сортування.
- Деталі книги, обране, адаптивна верстка.
- Форми входу, реєстрації, створення оголошення, надсилання запиту.
- Профіль: власні оголошення, видалення, надіслані та отримані запити, прийняття/відхилення.
- Демонстраційний режим працює через localStorage; це не реальна автентифікація, оплата або серверна БД. Не вводьте справжні паролі. Обране зберігається для браузера, а не акаунта.
- Обкладинки шести відомих книг завантажуються з Open Library за ISBN (ілюстрації відповідних видань, не фотографії конкретних примірників). Якщо зображення недоступне, показується CSS-макет.
- Запити в профілі можна фільтрувати та оновлювати вручну; автоматичне оновлення кожні 15 секунд під час відкритого профілю.

## Підключення до backend

Файл `src/api.js` — єдиний модуль доступу до даних. Контракт звірено з C#-контролерами і DTO наданого проєкту. За замовчуванням використовується `http://localhost:8080/api`, відповідно до launchSettings.json. Для іншої адреси скопіюйте `.env.example` у `.env`, змініть `VITE_API_URL` і перезапустіть Vite. Для автономного демо встановіть `VITE_DEMO_MODE=true`. Сесії та обране для демо і сервера розділені; після оновлення увійдіть заново. Бекенд має дозволити CORS для адреси фронтенду.

| Method | Path | Expected result |
| --- | --- | --- |
| GET | /books | Book[] |
| POST | /books | Book |
| DELETE | /books/:id | 204 |
| POST | /auth/login | { user: {id,name,email}, token } |
| POST | /auth/register | { user: {id,name,email}, token } |
| GET | /requests | Request[] |
| POST | /requests | Request |
| PATCH | /requests/:id | updated request or 204 |

Book: `{id,title,author,genre,condition,type,price,city,description,owner,ownerId,cover}`. Type: `sale`, `exchange`, `both`; price in UAH. Request: `{id,bookId,bookTitle,ownerId,owner,senderId,sender,type,message,status}`; type `sale`/`exchange`; status `pending`/`accepted`/`rejected`. POST book sends only editable fields, POST request sends `bookId,type,message`. PATCH request sends `status`. Backend must verify identity and authorization for every mutation; local browser checks are not security. For production, agree on secure session/token handling with backend developer.

## Структура

- `src/main.jsx` — точка входу React.
- `src/App.jsx` — компоненти, форми, стан та навігація.
- `src/data.js` — тестові дані й константи.
- `src/api.js` — демо-сховище та HTTP-запити.
- `src/styles.css` — оформлення та адаптивність.

## Сценарій перевірки вручну

1. Відкрити каталог, знайти «Дюна», перемкнути тип на «Обмін».
2. Додати книгу до обраного, відкрити обране.
3. Зареєструватися з тестовою адресою `reader1@example.com` і паролем `Demo123!` (або увійти, якщо акаунт вже існує), додати власну книгу, перевірити профіль.
4. Вийти. Зареєструватися або увійти з `reader2@example.com`, відкрити книгу першого користувача й надіслати запит.
5. Вийти, знову увійти як `reader1@example.com`, прийняти запит у профілі. Переконатися, що другий користувач бачить його новий статус.
6. Оновити сторінку, перевірити збереження даних.

## GitHub

Використовуйте окрему гілку від актуальної main, перенесіть оновлені файли frontend, не видаляючи чужі зміни. Додавайте до коміту тільки frontend. Після перевірки відкрийте Pull Request до main.
