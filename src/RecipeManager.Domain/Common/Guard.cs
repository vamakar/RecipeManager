namespace RecipeManager.Domain.Common;

/// <summary>
/// Проверки инвариантов. Все сообщения на русском, так как их видит пользователь через API.
/// </summary>
internal static class Guard
{
    public static string Required(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{field}: значение обязательно и не может быть пустым.");
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new DomainException($"{field}: длина не может превышать {maxLength} символов.");
        }

        return trimmed;
    }

    public static string? Optional(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new DomainException($"{field}: длина не может превышать {maxLength} символов.");
        }

        return trimmed;
    }

    public static int NonNegative(int value, string field)
    {
        if (value < 0)
        {
            throw new DomainException($"{field}: значение не может быть отрицательным.");
        }

        return value;
    }

    public static int Positive(int value, string field)
    {
        if (value <= 0)
        {
            throw new DomainException($"{field}: значение должно быть больше нуля.");
        }

        return value;
    }

    public static decimal? PositiveOrNull(decimal? value, string field)
    {
        if (value is <= 0m)
        {
            throw new DomainException($"{field}: количество должно быть больше нуля.");
        }

        return value;
    }
}
