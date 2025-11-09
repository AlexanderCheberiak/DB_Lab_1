using System;
using System.Linq;
using System.Threading.Tasks;
using System.Text;

// Переконайтесь, що всі класи та інтерфейси вище доступні
// (напр., в одному файлі або в різних файлах з 'using')

public class Program
{
    // ВАЖЛИВО: Замініть це на ваш рядок підключення до MySQL
    private const string ConnectionString = "Server=localhost;Database=RealEstateDB;User=admin;Password=qwerty1234;";

    public static async Task Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        // Створимо сервіс, який використовує UoW
        var clientService = new ClientService(ConnectionString);

        // Потрібно попередньо додати дані в БД, щоб цей код спрацював
        // Наприклад, користувачів з ID 1 (Admin) та 2 (Manager), та клієнта з ID 5
        const int clientIdToArchive = 5;
        const int currentUserId = 1; // ID Адміна
        const int managerId = 2; // ID Менеджера

        try
        {
            Console.WriteLine($"Архівуємо клієнта {clientIdToArchive}...");
            await clientService.ArchiveClientAsync(clientIdToArchive, currentUserId, managerId);
            Console.WriteLine("Клієнт успішно архівований, завдання створено (Транзакція успішна).");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Помилка! Транзакцію відкочено. {ex.Message}");
        }

        // Приклад читання даних (поза транзакцією)
        Console.WriteLine("\n--- Перевірка активних клієнтів (з v_Active_Clients) ---");
        var activeClients = await clientService.GetActiveClientsAsync();
        foreach (var client in activeClients)
        {
            Console.WriteLine($"- ID: {client.Id}, ПІБ: {client.FullName}, Email: {client.Email}");
        }
    }
}

// Сервісний клас, що демонструє бізнес-логіку
public class ClientService
{
    private readonly string _connectionString;

    public ClientService(string connectionString)
    {
        _connectionString = connectionString;
    }

    // Операція ЗАПИСУ (використовує транзакцію)
    public async Task ArchiveClientAsync(int clientIdToArchive, int currentUserId, int managerId)
    {
        using (var uow = new UnitOfWork(_connectionString))
        {
            try
            {
                // 1. Починаємо транзакцію
                uow.BeginTransaction();

                // 2. Операція 1: "Видаляємо" клієнта
                await uow.ClientRepository.SoftDeleteAsync(clientIdToArchive, currentUserId);

                // 3. Операція 2: Створюємо завдання
                await uow.TaskRepository.CreateTaskAsync(
                    title: "Перевірити документи архівного клієнта",
                    assignedToUserId: managerId,
                    createdByUserId: currentUserId,
                    description: $"Клієнт {clientIdToArchive} був архівований.",
                    clientId: clientIdToArchive,
                    propertyId: null
                );

                // 4. Фіксуємо транзакцію
                uow.Commit();
            }
            catch (Exception)
            {
                // 5. Відкочуємо в разі помилки
                uow.Rollback();
                throw;
            }
        }
    }

    // Операція ЧИТАННЯ (може використовувати UoW, але без Commit/Rollback)
    public async Task<IEnumerable<ActiveClientView>> GetActiveClientsAsync()
    {
        using (var uow = new UnitOfWork(_connectionString))
        {
            // Для читання нам теж потрібна транзакція/з'єднання
            uow.BeginTransaction();
            return await uow.ClientRepository.GetAllActiveAsync();
            // Commit/Rollback не потрібні, Dispose() просто закриє з'єднання
        }
    }
}