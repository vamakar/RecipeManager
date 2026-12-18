namespace RecipeManager.Application.Common;

/// <summary>Запрошенный объект не найден (API вернёт 404).</summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string entity, object key)
        : base($"{entity} с идентификатором «{key}» не найден.")
    {
        Entity = entity;
        Key = key;
    }

    public string Entity { get; }

    public object Key { get; }
}

/// <summary>Операция конфликтует с текущим состоянием данных (API вернёт 409).</summary>
public sealed class ConflictException : Exception
{
    public ConflictException(string message)
        : base(message)
    {
    }
}
