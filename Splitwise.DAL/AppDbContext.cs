using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Splitwise.DAL.Entities;

namespace Splitwise.DAL;

public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Group> Groups => Set<Group>();
    public DbSet<GroupMember> GroupMembers => Set<GroupMember>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ExpenseSplit> ExpenseSplits => Set<ExpenseSplit>();
    public DbSet<Settlement> Settlements => Set<Settlement>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Group>().Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Entity<Group>().Property(x => x.Currency).HasMaxLength(3).IsRequired().HasDefaultValue("UAH");

        b.Entity<GroupMember>().HasKey(x => new { x.GroupId, x.UserId });
        b.Entity<GroupMember>().HasOne(x => x.Group).WithMany(g => g.Members)
            .HasForeignKey(x => x.GroupId);
        b.Entity<GroupMember>().HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Expense>().Property(x => x.Amount).HasPrecision(18, 2);
        b.Entity<Expense>().Property(x => x.OriginalAmount).HasPrecision(18, 2);
        b.Entity<Expense>().Property(x => x.OriginalCurrency).HasMaxLength(3).IsRequired().HasDefaultValue("UAH");
        b.Entity<Expense>().Property(x => x.ExchangeRate).HasPrecision(18, 6).HasDefaultValue(1m);
        b.Entity<Expense>().Property(x => x.Description).HasMaxLength(200).IsRequired();
        b.Entity<Expense>().Property(x => x.ReceiptKey).HasMaxLength(200);
        b.Entity<Expense>().Property(x => x.ReceiptContentType).HasMaxLength(50);
        b.Entity<Expense>().Property(x => x.ReceiptFileName).HasMaxLength(255);
        b.Entity<Expense>().HasOne(x => x.Group).WithMany(g => g.Expenses)
            .HasForeignKey(x => x.GroupId);
        b.Entity<Expense>().HasOne(x => x.PaidBy).WithMany()
            .HasForeignKey(x => x.PaidByUserId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<ExpenseSplit>().Property(x => x.Amount).HasPrecision(18, 2);
        b.Entity<ExpenseSplit>().HasOne(x => x.Expense).WithMany(e => e.Splits)
            .HasForeignKey(x => x.ExpenseId);
        b.Entity<ExpenseSplit>().HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Settlement>().Property(x => x.Amount).HasPrecision(18, 2);
        b.Entity<Settlement>().HasOne(x => x.Group).WithMany()
            .HasForeignKey(x => x.GroupId);
        b.Entity<Settlement>().HasOne(x => x.FromUser).WithMany()
            .HasForeignKey(x => x.FromUserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Settlement>().HasOne(x => x.ToUser).WithMany()
            .HasForeignKey(x => x.ToUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
