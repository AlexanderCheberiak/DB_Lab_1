using Dapper;
using System.Data;
using System.Collections.Generic;
using System.Threading.Tasks;

// Базовий клас для спільної логіки
public abstract class BaseRepository
{
    protected readonly IDbTransaction _transaction;
    protected IDbConnection Connection => _transaction.Connection;

    public BaseRepository(IDbTransaction transaction)
    {
        _transaction = transaction;
    }
}

// --- Реалізація репозиторіїв ---

public class ClientRepository : BaseRepository, IClientRepository
{
    public ClientRepository(IDbTransaction transaction) : base(transaction) { }

    public async Task<ActiveClientView> GetByIdAsync(int clientId)
    {
        // ВИМОГА: Читаємо дані ВИКЛЮЧНО з розрізу (View)
        return await Connection.QuerySingleOrDefaultAsync<ActiveClientView>(
            "SELECT * FROM v_Active_Clients WHERE Id = @Id",
            new { Id = clientId },
            transaction: _transaction
        );
    }

    public async Task<IEnumerable<ActiveClientView>> GetAllActiveAsync()
    {
        return await Connection.QueryAsync<ActiveClientView>(
            "SELECT * FROM v_Active_Clients",
            transaction: _transaction
        );
    }

    public async Task SoftDeleteAsync(int clientId, int deletedByUserId)
    {
        // ВИМОГА: Запис (Delete) йде ВИКЛЮЧНО через збережену процедуру
        await Connection.ExecuteAsync(
            "sp_SoftDelete_Client",
            new { p_client_id = clientId, p_user_id = deletedByUserId },
            commandType: CommandType.StoredProcedure,
            transaction: _transaction
        );
    }
}

public class PropertyRepository : BaseRepository, IPropertyRepository
{
    public PropertyRepository(IDbTransaction transaction) : base(transaction) { }

    public async Task<IEnumerable<ActivePropertyDetailedView>> GetAllActiveAsync()
    {
        // ВИМОГА: Читаємо дані ВИКЛЮЧНО з розрізу (View)
        return await Connection.QueryAsync<ActivePropertyDetailedView>(
            "SELECT * FROM v_Active_Properties_Detailed",
            transaction: _transaction
        );
    }

    public async Task SoftDeleteAsync(int propertyId, int deletedByUserId)
    {
        // ВИМОГА: Запис (Delete) йде ВИКЛЮЧНО через збережену процедуру
        await Connection.ExecuteAsync(
            "sp_SoftDelete_Property",
            new { p_property_id = propertyId, p_user_id = deletedByUserId },
            commandType: CommandType.StoredProcedure,
            transaction: _transaction
        );
    }
}

public class TaskRepository : BaseRepository, ITaskRepository
{
    public TaskRepository(IDbTransaction transaction) : base(transaction) { }

    public async Task CreateTaskAsync(string title, int assignedToUserId, int createdByUserId, string description, int? clientId, int? propertyId)
    {
        // ВИМОГА: Запис (Create) йде ВИКЛЮЧНО через збережену процедуру
        var parameters = new DynamicParameters();
        parameters.Add("p_title", title);
        parameters.Add("p_assigned_to_user_id", assignedToUserId);
        parameters.Add("p_created_by_user_id", createdByUserId);
        parameters.Add("p_description", description);
        parameters.Add("p_client_id", clientId);
        parameters.Add("p_property_id", propertyId);

        await Connection.ExecuteAsync(
            "sp_Create_Task",
            parameters,
            commandType: CommandType.StoredProcedure,
            transaction: _transaction
        );
    }

    public async Task CompleteTaskAsync(int taskId, int completedByUserId)
    {
        // ВИМОГА: Запис (Update) йде ВИКЛЮЧНО через збережену процедуру
        await Connection.ExecuteAsync(
            "sp_Complete_Task",
            new { p_task_id = taskId, p_user_id = completedByUserId },
            commandType: CommandType.StoredProcedure,
            transaction: _transaction
        );
    }
}