using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Splitwise.Api.Filters;
using Splitwise.Api.Middleware;
using Splitwise.BLL;
using Splitwise.BLL.Services;
using Splitwise.DAL;
using Splitwise.DAL.Entities;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

// --- База даних (PostgreSQL) ---
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString, npgsql => npgsql.MigrationsAssembly("Splitwise.DAL")));

// --- Microsoft Identity: реєстрація/логін + bearer-токени ---
builder.Services.AddAuthorization();
builder.Services.AddIdentityApiEndpoints<AppUser>()
    .AddEntityFrameworkStores<AppDbContext>();

// --- Бізнес-логіка + FluentValidation + клієнт НБУ + сховище чеків ---
builder.Services.Configure<NbuOptions>(builder.Configuration.GetSection("Nbu"));
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection("Storage"));
builder.Services.AddBusinessLogic();

// --- Контролери + фільтр валідації DTO ---
builder.Services.AddControllers(options => options.Filters.Add<ValidationFilter>());

// --- Глобальна обробка помилок ---
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// --- Swagger з кнопкою Authorize ---
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Splitwise API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        In = ParameterLocation.Header,
        Description = "Встав accessToken, який повернув POST /auth/login"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Застосовуємо міграції при старті (потрібно для деплою на Render + Neon)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.IsRelational())
        db.Database.Migrate();
}

app.UseExceptionHandler();

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

app.MapGroup("/auth").MapIdentityApi<AppUser>();
app.MapControllers();

app.Run();

public partial class Program;
