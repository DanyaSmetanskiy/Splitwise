# Splitwise API

ASP.NET Core 8 Web API для обліку спільних витрат (клон Splitwise).

## Живий деплой

- API (Swagger): https://splitwise-1-re87.onrender.com/swagger
- Хостинг API: Render (Docker)
- База даних: Neon (PostgreSQL)
- Безкоштовний Render «засинає», тому перший запит може йти до хвилини.

## Архітектура

- `Splitwise.Api`: контролери, Identity, обробка помилок, валідація
- `Splitwise.BLL`: бізнес-логіка, DTO, винятки, FluentValidation
- `Splitwise.DAL`: EF Core, сутності, міграції
- `Splitwise.Tests`: xUnit-тести

## Що реалізовано

1. Шар бізнес-логіки + авторизація через Microsoft Identity
2. Кастомні винятки (глобальний обробник) + FluentValidation
3. Unit-тести + GitHub Actions pipeline (вкладка Actions)
4. Деплой: Render (API) + Neon (база)

## Як користуватись

1. `POST /auth/register`: email і пароль (наприклад, `Test123!`)
2. `POST /auth/login`: скопіюй `accessToken`, натисни Authorize у Swagger
3. Далі `/api/groups`, `/api/groups/{id}/expenses`, `/api/groups/{id}/balances`