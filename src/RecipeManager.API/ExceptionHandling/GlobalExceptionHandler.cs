using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using RecipeManager.Application.Common;
using RecipeManager.Domain.Common;

namespace RecipeManager.API.ExceptionHandling;

/// <summary>
/// Превращает исключения прикладного уровня в ProblemDetails:
/// NotFound → 404, Conflict → 409, Validation → 400 (с ошибками по полям), Domain → 400.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problem = Map(exception);
        if (problem is null)
        {
            return false;
        }

        httpContext.Response.StatusCode = problem.Value.Status;
        httpContext.Response.ContentType = "application/problem+json";

        var details = new ProblemDetails
        {
            Status = problem.Value.Status,
            Title = problem.Value.Title,
            Detail = problem.Value.Detail,
        };

        if (exception is ValidationException validation)
        {
            details.Extensions["errors"] = validation.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        }

        await httpContext.Response.WriteAsync(JsonSerializer.Serialize(details), cancellationToken);
        return true;
    }

    private static (int Status, string Title, string Detail)? Map(Exception exception) => exception switch
    {
        NotFoundException ex => (StatusCodes.Status404NotFound, "Запись не найдена", ex.Message),
        ConflictException ex => (StatusCodes.Status409Conflict, "Конфликт", ex.Message),
        ValidationException => (StatusCodes.Status400BadRequest, "Ошибка валидации", "Одно или несколько полей содержат ошибки."),
        DomainException ex => (StatusCodes.Status400BadRequest, "Некорректные данные", ex.Message),
        _ => null,
    };
}
