# Splitwise API

ASP.NET Core 8 Web API для обліку спільних витрат (клон Splitwise).
Шари: `Splitwise.Api` (контролери) → `Splitwise.BLL` (бізнес-логіка, DTO, винятки, валідатори) → `Splitwise.DAL` (EF Core, сутності).

## Запуск локально

```bash
docker compose up -d                       # PostgreSQL
dotnet run --project Splitwise.Api         # міграції застосуються самі
```
Swagger: `http://localhost:<port>/swagger`

Авторизація: `POST /auth/register` (email + пароль: мін. 6 символів, велика й мала літера, цифра, спецсимвол),
`POST /auth/login` → `accessToken` → кнопка **Authorize** у Swagger.

## Основні ендпоінти (усі під `[Authorize]`)

| Метод | URL | Що робить |
|---|---|---|
| POST/GET | `/api/groups` | створити групу / мої групи |
| GET | `/api/groups/{id}` | група з учасниками |
| POST | `/api/groups/{id}/members` | додати учасника за email |
| POST/GET | `/api/groups/{id}/expenses` | додати витрату / список витрат |
| GET | `/api/groups/{id}/balances` | баланси та мінімальні борги |
| POST | `/api/groups/{id}/settlements` | повернути борг |

## Тести

```bash
dotnet test
```

## Деплой (Render + Neon)

1. Neon: створи проєкт, скопіюй connection string у форматі Npgsql:
   `Host=...neon.tech;Database=neondb;Username=...;Password=...;SSL Mode=Require;Trust Server Certificate=true`
2. Render: New → Web Service → цей репозиторій → Runtime **Docker**.
   Environment: `ConnectionStrings__DefaultConnection` = рядок з Neon, `PORT` = `8080`.
3. Render → Settings → Deploy Hook → скопіюй URL → GitHub Secret `RENDER_DEPLOY_HOOK_URL`.
   У Render вимкни Auto-Deploy, щоб деплоїв тільки pipeline.
