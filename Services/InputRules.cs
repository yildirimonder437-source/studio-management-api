using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace StudioManagement.Services;

// API tarafı doğrulama kuralları. DTO üzerindeki [Required]/[Range] ilk kontrolü yapar;
// bu kurallar Service'te ikinci kez uygulanır (ör. yalnızca boşluktan oluşan ad).
public static class InputRules
{
    public static decimal Money(decimal? value, string field)
    {
        if (value is null || value < 0 || value > 1000000 || decimal.Round(value.Value, 2) != value)
            throw new ValidationException($"{field} 0-1000000 arasında, en fazla iki ondalık basamaklı olmalıdır.");
        return value.Value;
    }

    public static string Name(string? value, string field, int min = 2, int max = 100)
    {
        var trimmed = value?.Trim() ?? "";
        if (trimmed.Length < min || trimmed.Length > max)
            throw new ValidationException($"{field} boş olamaz; {min}-{max} karakter olmalıdır.");
        return trimmed;
    }

    public static void Period(string? period)
    {
        if (period is null || period.Length != 7 || !DateOnly.TryParseExact(period + "-01", "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) || date.Year < 1)
            throw new ValidationException("Dönem yyyy-MM biçiminde olmalıdır; örnek: 2026-12.");
    }
}
