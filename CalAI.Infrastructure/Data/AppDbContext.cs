using CalAI.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace CalAI.Infrastructure.Data;

/// <summary>
/// Entity Framework database context for CalAI persistence.
/// </summary>
/// <param name="options">The configured database context options.</param>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    /// <summary>
    /// Gets the users table.
    /// </summary>
    public DbSet<User> Users => Set<User>();

    /// <summary>
    /// Gets the food logs table.
    /// </summary>
    public DbSet<FoodLog> FoodLogs => Set<FoodLog>();

    /// <summary>
    /// Gets the daily summaries table.
    /// </summary>
    public DbSet<DailySummary> DailySummaries => Set<DailySummary>();

    /// <summary>
    /// Gets the nutrition goals table.
    /// </summary>
    public DbSet<NutritionGoal> NutritionGoals => Set<NutritionGoal>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(user => user.Id);
            entity.HasIndex(user => user.Email).IsUnique();
            entity.Property(user => user.Email).HasMaxLength(320);
            entity.Property(user => user.PasswordHash).HasMaxLength(512);
            entity.Property(user => user.Name).HasMaxLength(200);
            entity.Property(user => user.Gender).HasConversion<string>().HasMaxLength(32);
            entity.Property(user => user.ActivityLevel).HasConversion<string>().HasMaxLength(32);
            entity.Property(user => user.GoalType).HasConversion<string>().HasMaxLength(32);
        });

        modelBuilder.Entity<FoodLog>(entity =>
        {
            entity.HasKey(foodLog => foodLog.Id);
            entity.Property<DateOnly>("Date");
            entity.HasIndex(nameof(FoodLog.UserId), "Date");
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(foodLog => foodLog.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Property(foodLog => foodLog.MealType).HasConversion<string>().HasMaxLength(32);
            entity.Property(foodLog => foodLog.FoodName).HasMaxLength(200);
            entity.Property(foodLog => foodLog.ImageUrl).HasMaxLength(2048);
            entity.Ignore(foodLog => foodLog.TotalCalories);
        });

        modelBuilder.Entity<DailySummary>(entity =>
        {
            entity.HasKey(summary => summary.Id);
            entity.HasIndex(summary => new { summary.UserId, summary.Date }).IsUnique();
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(summary => summary.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<NutritionGoal>(entity =>
        {
            entity.HasKey(goal => goal.Id);
            entity.HasIndex(goal => goal.UserId).IsUnique();
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(goal => goal.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.ApplySnakeCaseNames();
    }

    /// <inheritdoc />
    public override int SaveChanges()
    {
        SetFoodLogDates();
        return base.SaveChanges();
    }

    /// <inheritdoc />
    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        SetFoodLogDates();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    /// <inheritdoc />
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SetFoodLogDates();
        return base.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        SetFoodLogDates();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void SetFoodLogDates()
    {
        var entries = ChangeTracker.Entries<FoodLog>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified);

        foreach (var entry in entries)
        {
            entry.Property("Date").CurrentValue = DateOnly.FromDateTime(entry.Entity.LoggedAt.ToUniversalTime());
        }
    }
}
