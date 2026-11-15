using Microsoft.EntityFrameworkCore;
using Splitwise.DAL;
using Splitwise.DAL.Entities;

namespace Splitwise.Tests;

public static class TestHelper
{
    // Кожен тест отримує свою чисту in-memory базу
    public static AppDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    public static AppUser AddUser(AppDbContext db, string name)
    {
        var user = new AppUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = name,
            Email = $"{name}@test.com"
        };
        db.Users.Add(user);
        db.SaveChanges();
        return user;
    }
}
