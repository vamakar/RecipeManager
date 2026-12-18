# RecipeManager

Менеджер рецептов: REST API на ASP.NET Core 9 + PostgreSQL через EF Core 9.

## Состояние проекта

| Этап | Что входит | Статус |
|---|---|---|
| 0 | Каркас решения, конфигурация, `docker-compose.yml` | ✅ готово |
| 1 | Domain: сущности, инварианты, юнит-тесты | ✅ готово (49 тестов) |
| 2 | Application: интерфейсы, DTO, сервисы, валидация | ✅ готово (39 тестов) |
| 3 | Infrastructure: `DbContext`, Fluent API, миграции, репозитории | ⬜ |
| 4 | API: контроллеры, middleware, OpenAPI | ⬜ |
| 5 | Функциональность: фильтры, поиск, пересчёт порций | ⬜ |
| 6 | Аутентификация, логирование, Docker-образ, CI | ⬜ |

## Архитектура

Четыре слоя, зависимости направлены внутрь:

```
API ──────────────► Application ──► Domain
 │                        ▲
 └──► Infrastructure ─────┘   (только для регистрации DI)
```

- **RecipeManager.Domain** — сущности и правила. Не зависит ни от чего, кроме BCL.
- **RecipeManager.Application** — сценарии использования, интерфейсы репозиториев.
- **RecipeManager.Infrastructure** — EF Core, конфигурации, миграции, репозитории.
- **RecipeManager.API** — HTTP, контроллеры, middleware, DI-регистрация.

## Требования

- .NET SDK 9.0
- Docker Desktop (для PostgreSQL и интеграционных тестов)

## Быстрый старт

```powershell
# 1. База данных
docker compose up -d --wait

# 2. Сборка
dotnet build

# 3. Тесты (xUnit v3 — каждый тестовый проект запускается как приложение)
dotnet run --project tests/RecipeManager.Domain.Tests
dotnet run --project tests/RecipeManager.Application.Tests
```

## Слой Application

- **Репозитории** (`Abstractions/Repositories.cs`): узкие интерфейсы `IRecipeRepository`, `IIngredientRepository`, `ICategoryRepository` + `IUnitOfWork`.
- **DTO** (`Dtos/`): запросы и ответы use-cases; сущности домена наружу не выходят.
- **Сервисы** (`Services/`): `RecipeService`, `IngredientService`, `CategoryService`.
- **Валидация**: FluentValidation (формат входных данных) + инварианты сущностей Domain.
- **Ошибки**: `NotFoundException` → 404, `ConflictException` → 409, `ValidationException` → 400, `DomainException` → 400 (маппинг сделает middleware в API).
- **Время**: `TimeProvider` внедряется в `RecipeService`, в тестах — `FakeTimeProvider`.
- **DI**: `services.AddApplication()`.

PostgreSQL доступен на `localhost:5433`, база `recipemanager`, пользователь `recipemanager`.

## Решения по модели данных

| Решение | Обоснование |
|---|---|
| **Category — многие ко многим** (`RecipeCategories`) | Рецепт может быть одновременно «Супы» и «Вегетарианское» |
| **Unit — enum**, в БД хранится строкой | Исключает разнобой «г / гр / грамм»; переименование — миграция данных |
| **RecipeIngredient — суррогатный `Id` + уникальный индекс `(RecipeId, IngredientId)`** | Та же гарантия «один ингредиент один раз в рецепте», но без проблем EF со составными ключами у новых сущностей |
| **`NormalizedName` у Ingredient и Category** | Уникальность без учёта регистра и лишних пробелов: «Помидор» = «помидор» |
| **`Quantity` — `decimal?`, null = «по вкусу»** | Позволяет пересчитывать количества; null явно означает отсутствие числа |
| **Даты — `DateTimeOffset` (UTC)** | Npgsql хранит `timestamptz` и отклоняет `DateTimeKind.Local` |
| **Инварианты в конструкторах/фабриках, сеттеры приватные** | Невалидный объект нельзя создать в принципе |

## Тестовый стек

- **xUnit v3** — проект тестов запускается как обычный процесс (`dotnet run`), без `vstest`
- **FluentAssertions 7.2** (Apache 2.0)
- Планируется: **NSubstitute** для Application, **Testcontainers.PostgreSql** для Infrastructure

## Структура

```
src/
  RecipeManager.Domain/          сущности, инварианты, Unit, DomainException
  RecipeManager.Application/     (этап 2)
  RecipeManager.Infrastructure/  (этап 3)
  RecipeManager.API/             (этап 4)
tests/
  RecipeManager.Domain.Tests/
  RecipeManager.Application.Tests/
  RecipeManager.Infrastructure.Tests/
  RecipeManager.API.Tests/
```
