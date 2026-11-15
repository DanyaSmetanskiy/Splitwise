# Перший запуск (один раз)

Файли `.sln` та міграції генеруються командами dotnet:

```bash
cd Splitwise
dotnet new sln -n Splitwise
dotnet sln add Splitwise.DAL Splitwise.BLL Splitwise.Api Splitwise.Tests

# міграція бази (потрібен: dotnet tool install --global dotnet-ef)
docker compose up -d
dotnet ef migrations add Initial -p Splitwise.DAL -s Splitwise.Api -o Migrations

dotnet build
dotnet test
dotnet run --project Splitwise.Api
```

# Як розкласти по Pull Request-ах

Гілка від main для кожного ДЗ, у PR — тільки файли свого ДЗ:

| ДЗ | Гілка | Файли |
|---|---|---|
| 1 | `hw1-bll-identity` | `Splitwise.DAL/*`, `Splitwise.BLL/{Services,Interfaces,Dtos,DependencyInjection.cs}`, `Splitwise.Api/{Controllers,Program.cs,Extensions}`, міграції, `docker-compose.yml` |
| 2 | `hw2-exceptions-validation` | `Splitwise.BLL/{Exceptions,Validators}`, `Splitwise.Api/{Filters,Middleware}` (+ рядки в Program.cs) |
| 3 | `hw3-tests-ci` | `Splitwise.Tests/*`, `.github/workflows/ci-cd.yml` (без job `deploy`) |
| 4 | `hw4-deploy` | `Dockerfile`, `.dockerignore`, job `deploy`, README (розділ деплою) |
