namespace RecipeManager.Domain.Common;

/// <summary>
/// Нормализация названий для проверки уникальности без учёта регистра и лишних пробелов:
/// «Помидор», «помидор» и « Помидор » должны считаться одним значением.
/// </summary>
public static class NameNormalization
{
    public static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var collapsed = string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return collapsed.ToLowerInvariant();
    }
}
