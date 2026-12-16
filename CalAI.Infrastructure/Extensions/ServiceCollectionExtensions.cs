using CalAI.Core.Interfaces;
using CalAI.Core.Models;
using CalAI.Infrastructure.Data;
using CalAI.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CalAI.Infrastructure.Extensions;

/// <summary>
/// Provides dependency injection registration for infrastructure services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the database context and repository implementations.
    /// </summary>
    /// <param name="services">The service collection to register with.</param>
    /// <param name="config">The application configuration containing connection strings.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var connectionString = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

        services.AddScoped<IRepository<User>, UserRepository>();
        services.AddScoped<IRepository<FoodLog>, FoodLogRepository>();
        services.AddScoped<IRepository<DailySummary>, DailySummaryRepository>();
        services.AddScoped<IRepository<NutritionGoal>, NutritionGoalRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IFoodLogRepository, FoodLogRepository>();
        services.AddScoped<IDailySummaryRepository, DailySummaryRepository>();
        services.AddScoped<INutritionGoalRepository, NutritionGoalRepository>();
        services.AddScoped<UserRepository>();
        services.AddScoped<FoodLogRepository>();
        services.AddScoped<DailySummaryRepository>();
        services.AddScoped<NutritionGoalRepository>();

        return services;
    }
}
