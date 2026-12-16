using CalAI.Core.Models;

namespace CalAI.Core.DTOs;

public record CreateFoodLogRequest(
    string FoodName,
    float CaloriesPer100g,
    float PortionGrams,
    float ProteinG,
    float CarbsG,
    float FatG,
    MealType MealType,
    string? ImageUrl
);
