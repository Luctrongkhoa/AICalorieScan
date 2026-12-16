namespace CalAI.Core.Models;

/// <summary>
/// Represents a logged food item and its estimated nutrition values.
/// </summary>
/// <param name="Id">The unique identifier for the food log entry.</param>
/// <param name="UserId">The unique identifier of the user who logged the food.</param>
/// <param name="MealType">The meal category for the food entry.</param>
/// <param name="FoodName">The recognized or entered food name.</param>
/// <param name="CaloriesPer100g">The estimated calories per 100 grams.</param>
/// <param name="PortionGrams">The logged portion size in grams.</param>
/// <param name="ProteinG">The estimated protein amount in grams.</param>
/// <param name="CarbsG">The estimated carbohydrate amount in grams.</param>
/// <param name="FatG">The estimated fat amount in grams.</param>
/// <param name="ImageUrl">An optional URL for the source food image.</param>
/// <param name="LoggedAt">The UTC date and time when the food was logged.</param>
public sealed record FoodLog(
    Guid Id,
    Guid UserId,
    MealType MealType,
    string FoodName,
    float CaloriesPer100g,
    float PortionGrams,
    float ProteinG,
    float CarbsG,
    float FatG,
    string? ImageUrl,
    DateTime LoggedAt)
{
    /// <summary>
    /// Gets the total calories for the logged portion.
    /// </summary>
    public float TotalCalories => CaloriesPer100g * PortionGrams / 100f;
}

/// <summary>
/// Defines meal categories used when logging food.
/// </summary>
public enum MealType
{
    /// <summary>
    /// Breakfast meal.
    /// </summary>
    Breakfast,

    /// <summary>
    /// Lunch meal.
    /// </summary>
    Lunch,

    /// <summary>
    /// Dinner meal.
    /// </summary>
    Dinner,

    /// <summary>
    /// Snack or non-main meal.
    /// </summary>
    Snack
}
