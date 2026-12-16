namespace CalAI.Core.DTOs;

/// <summary>
/// Represents food recognition and nutrition estimates returned from a scan.
/// </summary>
/// <param name="FoodName">The recognized food name.</param>
/// <param name="CaloriesPer100g">The estimated calories per 100 grams.</param>
/// <param name="PortionGrams">The estimated portion size in grams.</param>
/// <param name="TotalCalories">The estimated total calories for the portion.</param>
/// <param name="Protein">The estimated protein amount in grams.</param>
/// <param name="Carbs">The estimated carbohydrate amount in grams.</param>
/// <param name="Fat">The estimated fat amount in grams.</param>
/// <param name="Confidence">The scan confidence score from 0 to 1.</param>
public sealed record FoodScanResponse(
    string FoodName,
    float CaloriesPer100g,
    float PortionGrams,
    float TotalCalories,
    float Protein,
    float Carbs,
    float Fat,
    float Confidence);
