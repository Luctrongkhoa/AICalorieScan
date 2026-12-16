using CalAI.Core.Models;

namespace CalAI.Core.DTOs;

/// <summary>
/// Represents an image-based food scan request.
/// </summary>
/// <param name="Base64ImageData">The food image encoded as a Base64 string.</param>
/// <param name="MealType">The meal category associated with the scan.</param>
public sealed record FoodScanRequest(string Base64ImageData, MealType MealType);
