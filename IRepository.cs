using System.Collections.Generic;
using System.Threading.Tasks;

// --- Моделі ---

public class ActiveClientView
{
    public int Id { get; set; }
    public string FullName { get; set; }
    public string Email { get; set; }
    public string Phone { get; set; }
}

public class ActivePropertyDetailedView
{
    public int Id { get; set; }
    public string Title { get; set; }
    public string PropertyType { get; set; }
    public string PropertyStatus { get; set; }
    public decimal Area { get; set; }
    public string FullAddress { get; set; }
    public string OwnerName { get; set; }
}

// --- Репозиторії ---

public interface IClientRepository
{
    Task<ActiveClientView> GetByIdAsync(int clientId);
    Task<IEnumerable<ActiveClientView>> GetAllActiveAsync();
    Task SoftDeleteAsync(int clientId, int deletedByUserId);
}

public interface IPropertyRepository
{
    Task<IEnumerable<ActivePropertyDetailedView>> GetAllActiveAsync();
    Task SoftDeleteAsync(int propertyId, int deletedByUserId);
}

public interface ITaskRepository
{
    Task CreateTaskAsync(string title, int assignedToUserId, int createdByUserId, string description, int? clientId, int? propertyId);

    Task CompleteTaskAsync(int taskId, int completedByUserId);
}