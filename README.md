# RecipeManager

Менеджер рецептов: REST API на ASP.NET Core 9 + PostgreSQL через EF Core 9.

## Состояние проекта

| Этап | Что входит | Статус |
|---|---|---|
| 0 | Каркас решения, конфигурация, `docker-compose.yml` | ✅ готово |
| 1 | Domain: сущности, инварианты, юнит-тесты | ✅ готово (49 тестов) |
| 2 | Application: интерфейсы, DTO, сервисы, валидация | ✅ готово (39 тестов) |
| 3 | Infrastructure: `DbContext`, Fluent API, миграции, репозитории | ✅ готово (14 интеграционных тестов) |
| 4 | API: контроллеры, middleware, OpenAPI | ✅ готово (15 тестов) |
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

# 3. Миграции (к dev-базе)
dotnet tool install --global dotnet-ef --version 9.0.1
dotnet ef database update --project src/RecipeManager.Infrastructure --startup-project src/RecipeManager.Infrastructure

# 4. Тесты (xUnit v3 — каждый тестовый проект запускается как приложение)
dotnet run --project tests/RecipeManager.Domain.Tests
dotnet run --project tests/RecipeManager.Application.Tests
dotnet run --project tests/RecipeManager.Infrastructure.Tests   # интеграционные, требуют Docker
dotnet run --project tests/RecipeManager.API.Tests              # через WebApplicationFactory

# 5. Запуск API
dotnet run --project src/RecipeManager.API
# OpenAPI-документ: http://localhost:5285/openapi/v1.json
```

## Слой Application

- **Репозитории** (`Abstractions/Repositories.cs`): узкие интерфейсы `IRecipeRepository`, `IIngredientRepository`, `ICategoryRepository` + `IUnitOfWork`.
- **DTO** (`Dtos/`): запросы и ответы use-cases; сущности домена наружу не выходят.
- **Сервисы** (`Services/`): `RecipeService`, `IngredientService`, `CategoryService`.
- **Валидация**: FluentValidation (формат входных данных) + инварианты сущностей Domain.
- **Ошибки**: `NotFoundException` → 404, `ConflictException` → 409, `ValidationException` → 400, `DomainException` → 400 (маппинг сделает middleware в API).
- **Время**: `TimeProvider` внедряется в `RecipeService`, в тестах — `FakeTimeProvider`.
- **DI**: `services.AddApplication()`.

## Слой Infrastructure

- **`RecipeDbContext`** (`Data/`) — DbSet'ы и `ApplyConfigurationsFromAssembly`.
- **Конфигурации** (`Configurations/`) — Fluent API: длины строк, `numeric(10,3)`, `enum → varchar`, CHECK-ограничения, уникальные индексы по `NormalizedName`, каскады.
- **Репозитории** (`Repositories/`) — `RecipeRepository`, `IngredientRepository`, `CategoryRepository`, `UnitOfWork`.
- **`RecipeDbContextFactory`** (`Data/`) — для дизайн-тайма: строка подключения из `RECIPEMANAGER_CONNECTION`, иначе `localhost:5433`.
- **Миграции** (`Migrations/`) — `InitialCreate`.
- **DI**: `services.AddInfrastructure(configuration)` (строка `ConnectionStrings:RecipeManager`).

Строка подключения по умолчанию: `Host=localhost;Port=5433;Database=recipemanager;Username=recipemanager;Password=recipe_dev_pwd`.

PostgreSQL доступен на `localhost:5433`, база `recipemanager`, пользователь `recipemanager`.

## Слой API

- **Контроллеры** (`Controllers/`) — `RecipesController`, `IngredientsController`, `CategoriesController` (CRUD + поиск рецептов).
- **Обработчик ошибок** (`ExceptionHandling/`) — `GlobalExceptionHandler` на `IExceptionHandler` возвращает `ProblemDetails`:
  `NotFound` → 404, `Conflict` → 409, `Validation` → 400 (с ошибками по полям), `DomainException` → 400.
- **Сериализация** — enum `Unit` в JSON как строка (`JsonStringEnumConverter`).
- **OpenAPI** — встроенный `AddOpenApi()`/`MapOpenApi()` (`/openapi/v1.json` в Development).
- **Точка входа** — `Program.cs`: `AddApplication()` + `AddInfrastructure(configuration)`, `public partial class Program` для тестов.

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
- **NSubstitute** — моки для слоя Application
- **Testcontainers.PostgreSql 4.17** — интеграционные тесты Infrastructure (поднимают PostgreSQL в Docker)

## Структура

```
src/
  RecipeManager.Domain/          сущности, инварианты, Unit, DomainException
  RecipeManager.Application/     DTO, сервисы, валидаторы
  RecipeManager.Infrastructure/  DbContext, конфигурации, миграции, репозитории
  RecipeManager.API/             контроллеры, обработчик ошибок, Program.cs
tests/
  RecipeManager.Domain.Tests/
  RecipeManager.Application.Tests/
  RecipeManager.Infrastructure.Tests/
  RecipeManager.API.Tests/
```
