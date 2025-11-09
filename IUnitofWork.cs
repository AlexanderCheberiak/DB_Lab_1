using System.Data;

public interface IUnitOfWork : IDisposable
{
    // Властивості, що надають доступ до репозиторіїв
    IPropertyRepository PropertyRepository { get; }
    ITaskRepository TaskRepository { get; }
    IClientRepository ClientRepository { get; }

    // Методи для керування транзакцією
    void BeginTransaction();
    void Commit();
    void Rollback();
}