# DB_Lab_1

Детальний опис проекту
---------------------
Цей проєкт — каркас для роботи з репозиторіями доменних сутностей (клієнти, нерухомість, задачі). Його мета — забезпечити чітко визначені контракти доступу до даних (`IClientRepository`, `IPropertyRepository`, `ITaskRepository`) та шаблон для реалізацій (через EF Core або інший механізм доступу до БД).

Технології
----------
- .NET8
- C#12

Файли та структура
-------------------
- `IRepository.cs` — view-моделі (`ActiveClientView`, `ActivePropertyDetailedView`) і інтерфейси репозиторіїв.
- `Repositories.cs` — очікувані реалізації репозиторіїв (реальну реалізацію перевірте в цьому файлі).
- `UnitOfWork.cs` — інтерфейс/клас для узгоджених транзакцій між репозиторіями.
- `Program.cs` — конфігурація додатку, DI, налаштування DbContext (якщо є).

Як логічно працює система
-------------------------
1. Контракти (інтерфейси)
 - Інтерфейси в `IRepository.cs` визначають поведінку: отримання активних записів, логічне видалення (soft-delete) та створення/завершення задач.
 - Вищі рівні (сервіси, контролери) звертаються до репозиторіїв через залежності (DI).

2. Моделі та view-моделі
 - Внутрішні ентіті БД можуть мати поля для аудиту: `Id`, `IsDeleted`, `DeletedAt`, `DeletedByUserId`, `CreatedAt`, `UpdatedAt`.
 - `ActiveClientView` і `ActivePropertyDetailedView` — спрощені DTO/проекції, які повертаються зовнішнім клієнтам/API.

3. Отримання активних записів
 - Репозиторій формує запит до БД з фільтром `IsDeleted == false`.
 - Запит проєктується в view-модель (`.Select(...)`) і повертається асинхронно.

4. Soft-delete (логічне видалення)
 - `SoftDeleteAsync(id, deletedByUserId)` повинен встановлювати: `IsDeleted = true`, `DeletedAt = DateTime.UtcNow`, `DeletedByUserId = deletedByUserId`.
 - Перевага: збереження історії та можливість відновлення; необхідно фільтрувати "видалені" записи у всіх запитах читання.

5. Робота з задачами
 - `CreateTaskAsync(...)`:
 - Валідовує вхідні параметри, створює ентіті задачі з полями (`Title`, `Description`, `AssignedToUserId`, `CreatedByUserId`, `ClientId?`, `PropertyId?`, `Status`, `CreatedAt`).
 - Зберігає через `UnitOfWork` або `DbContext`.
 - `CompleteTaskAsync(taskId, completedByUserId)`:
 - Завантажує задачу, перевіряє її статус/права, встановлює `Status = Completed`, `CompletedByUserId`, `CompletedAt` і зберігає зміни.

6. UnitOfWork і транзакції
 - Якщо операція змінює кілька сутностей, її потрібно обернути в транзакцію (`UnitOfWork.Begin/Commit/Rollback` або `DbContext.Database.BeginTransactionAsync`).
 - `UnitOfWork` інкапсулює логіку комміта змін і використовується для узгоджених операцій між репозиторіями.

7. Інтеграція та DI
 - Приклад реєстрації в DI (в `Program.cs`):

```csharp
services.AddScoped<IClientRepository, ClientRepository>();
services.AddScoped<IPropertyRepository, PropertyRepository>();
services.AddScoped<ITaskRepository, TaskRepository>();
services.AddScoped<IUnitOfWork, UnitOfWork>();
services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
```

Тестування
---------
- Основні сценарії тестів:
 - `GetAllActiveAsync` повертає тільки записи з `IsDeleted == false`.
 - `SoftDeleteAsync` коректно встановлює поля аудиту.
 - `CreateTaskAsync` та `CompleteTaskAsync` виконують валідації і змінюють стан задачі.

Приклади використання (сценарії)
-------------------------------
1) Отримати всі активні клієнти
 - Controller -> `IClientRepository.GetAllActiveAsync()` -> репозиторій фільтрує `IsDeleted` і повертає `IEnumerable<ActiveClientView>`.

2) Логічно видалити нерухомість
 - Controller -> `IPropertyRepository.SoftDeleteAsync(propertyId, currentUserId)` -> репозиторій встановлює поля аудиту і виконує збереження.

3) Створити та завершити задачу
 - Controller -> `ITaskRepository.CreateTaskAsync(...)` -> створення ентіті задачі.
 - Controller -> `ITaskRepository.CompleteTaskAsync(taskId, currentUserId)` -> установка статусу `Completed`.


