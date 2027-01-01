using FinanceTracker.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Transaction> Transactions { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<Budget> Budgets { get; set; }
    public DbSet<SavingsGoal> SavingsGoals { get; set; }
    public DbSet<RecurringTransaction> RecurringTransactions { get; set; }
    public DbSet<Tag> Tags { get; set; }
    public DbSet<TransactionTag> TransactionTags { get; set; }
    public DbSet<SavedFilter> SavedFilters { get; set; }
    public DbSet<Account> Accounts { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);   // настройка Identity-таблиц

        // Начальные данные (Сидинг) категорий
        modelBuilder.Entity<Category>().HasData(
            // Доходы (системные)
            new Category { Id = 1, Name = "Зарплата", Type = TransactionType.Income, IsSystem = true },
            new Category { Id = 2, Name = "Фриланс", Type = TransactionType.Income, IsSystem = true },
            new Category { Id = 7, Name = "Подарки", Type = TransactionType.Income, IsSystem = true },
            new Category { Id = 8, Name = "Проценты по вкладам", Type = TransactionType.Income, IsSystem = true },

            // Расходы (системные)
            new Category { Id = 3, Name = "Продукты", Type = TransactionType.Expense, IsSystem = true },
            new Category { Id = 4, Name = "Транспорт", Type = TransactionType.Expense, IsSystem = true },
            new Category { Id = 5, Name = "Развлечения", Type = TransactionType.Expense, IsSystem = true },
            new Category { Id = 6, Name = "Коммунальные услуги", Type = TransactionType.Expense, IsSystem = true },
            new Category { Id = 9, Name = "Аренда", Type = TransactionType.Expense, IsSystem = true },
            new Category { Id = 10, Name = "Одежда", Type = TransactionType.Expense, IsSystem = true },
            new Category { Id = 11, Name = "Здоровье", Type = TransactionType.Expense, IsSystem = true },
            new Category { Id = 12, Name = "Образование", Type = TransactionType.Expense, IsSystem = true },
            new Category { Id = 13, Name = "Подписки", Type = TransactionType.Expense, IsSystem = true },
            new Category { Id = 14, Name = "Мобильная связь", Type = TransactionType.Expense, IsSystem = true },
            new Category { Id = 15, Name = "Интернет", Type = TransactionType.Expense, IsSystem = true },
            new Category { Id = 16, Name = "Маркетплейсы", Type = TransactionType.Expense, IsSystem = true },
            new Category { Id = 17, Name = "Кафе и рестораны", Type = TransactionType.Expense, IsSystem = true }
        );

        // === Бюджеты ===
        modelBuilder.Entity<Budget>()
            .HasIndex(b => new { b.UserId, b.CategoryId, b.Year, b.Month })
            .IsUnique();

        modelBuilder.Entity<Budget>()
            .HasOne(b => b.Category)
            .WithMany()
            .HasForeignKey(b => b.CategoryId)
            .OnDelete(DeleteBehavior.Cascade);

        // === Цели накоплений ===
        modelBuilder.Entity<SavingsGoal>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(g => g.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // === Регулярные транзакции ===
        modelBuilder.Entity<RecurringTransaction>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RecurringTransaction>()
            .HasOne(r => r.Category)
            .WithMany()
            .HasForeignKey(r => r.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RecurringTransaction>()
            .HasOne(r => r.Account)
            .WithMany()
            .HasForeignKey(r => r.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RecurringTransaction>()
            .HasOne(r => r.ToAccount)
            .WithMany()
            .HasForeignKey(r => r.ToAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        // === Теги ===
        modelBuilder.Entity<Tag>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TransactionTag>()
            .HasKey(tt => new { tt.TransactionId, tt.TagId });

        modelBuilder.Entity<TransactionTag>()
            .HasOne(tt => tt.Transaction)
            .WithMany(t => t.TransactionTags)
            .HasForeignKey(tt => tt.TransactionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TransactionTag>()
            .HasOne(tt => tt.Tag)
            .WithMany()
            .HasForeignKey(tt => tt.TagId)
            .OnDelete(DeleteBehavior.Cascade);

        // === Счета ===
        modelBuilder.Entity<Account>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Transaction>()
            .HasOne(t => t.Account)
            .WithMany()
            .HasForeignKey(t => t.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Transaction>()
            .HasOne(t => t.ToAccount)
            .WithMany()
            .HasForeignKey(t => t.ToAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        // === Сохранённые фильтры ===
        modelBuilder.Entity<SavedFilter>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(f => f.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}