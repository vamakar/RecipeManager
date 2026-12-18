namespace RecipeManager.Domain.Common;

/// <summary>
/// Исключение домена: нарушено бизнес-правило предметной области.
/// API-слой превращает его в ответ 400/409, Infrastructure о нём не знает.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string message)
        : base(message)
    {
    }
}
