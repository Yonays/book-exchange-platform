# BookExchange — React frontend

Навчальний проєкт для продажу та обміну книгами. Лише frontend, без змін backend.

## Запуск

Встановіть Node.js 20+ (рекомендовано 22 LTS). Відкрийте цю папку у VS Code:

```bash
npm install
npm run dev
```

Відкрийте адресу, яку покаже Vite (зазвичай http://localhost:5173).

`npm run build` — production-збірка, `npm run preview` — локальний перегляд збірки.

## Що реалізовано

- Каталог із шістьма демонстраційними книгами, пошук, фільтри, сортування.
- Деталі книги, обране, адаптивна верстка.
- Форми входу, реєстрації, створення оголошення, надсилання запиту.
- Профіль: власні оголошення, видалення, надіслані та отримані запити, прийняття/відхилення.
- Демонстраційний режим працює через localStorage; це не реальна автентифікація, оплата або серверна БД. Не вводьте справжні паролі. Обране зберігається для браузера, а не акаунта.
- Обкладинки — стилізовані CSS-макети, а не справжні зображення книг.

## Підключення до backend

Файл `src/api.js` — єдиний модуль доступу до даних. Після узгодження контракту API з командою скопіюйте `.env.example` у `.env`, задайте `VITE_API_URL`, перезапустіть Vite. Наприклад `VITE_API_URL=http://localhost:8080/api`. Сервер має дозволити CORS для frontend або використайте Vite proxy. Шляхи нижче є **пропозицією**, їх не звірено з поточним backend репозиторію. Не вмикайте API-режим, доки не погодите контракт. Очистіть демо-сесію через кнопку «Вийти» перед перемиканням режиму.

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

Book: `{id,title,author,genre,condition,type,price,city,description,owner,ownerId,cover}`. Type: `sale`, `exchange`, `both`; price in EUR. Request: `{id,bookId,bookTitle,ownerId,owner,senderId,sender,type,message,status}`; type `sale`/`exchange`; status `pending`/`accepted`/`rejected`. POST book sends only editable fields, POST request sends `bookId,type,message`. PATCH request sends `status`. Backend must verify identity and authorization for every mutation; local browser checks are not security. For production, agree on secure session/token handling with backend developer.

## Структура

- `src/main.jsx` — точка входу React.
- `src/App.jsx` — компоненти, форми, стан та навігація.
- `src/data.js` — тестові дані й константи.
- `src/api.js` — демо-сховище та HTTP-запити.
- `src/styles.css` — оформлення та адаптивність.

## Сценарій перевірки вручну

1. Відкрити каталог, знайти «Дюна», перемкнути тип на «Обмін».
2. Додати книгу до обраного, відкрити обране.
3. Увійти з тестовою адресою `reader1@example.com`, додати власну книгу, перевірити профіль.
4. Вийти. Увійти з `reader2@example.com`, відкрити книгу першого користувача й надіслати запит.
5. Вийти, знову увійти як `reader1@example.com`, прийняти запит у профілі. Переконатися, що другий користувач бачить його новий статус.
6. Оновити сторінку, перевірити збереження даних.

## GitHub

Клонуйте командний репозиторій, створіть гілку `feature/react-frontend`, перегляньте наявні файли frontend та перенесіть ці файли, не видаляючи чужі зміни. Додавайте до коміту тільки frontend. Після перевірки відкрийте Pull Request до main.
