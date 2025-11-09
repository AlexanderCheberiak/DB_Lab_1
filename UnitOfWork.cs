using System.Data;
using Microsoft.Data.SqlClient;

public class UnitOfWork : IUnitOfWork
{
    private IDbConnection _connection;
    private IDbTransaction _transaction;
    private readonly string _connectionString;
    private bool _disposed;

    // Репозиторії
    public IPropertyRepository PropertyRepository { get; private set; }
    public ITaskRepository TaskRepository { get; private set; }
    public IClientRepository ClientRepository { get; private set; }

    public UnitOfWork(string connectionString)
    {
        _connectionString = connectionString;
    }

    // 1. Починаємо транзакцію
    public void BeginTransaction()
    {
        _connection = new SqlConnection(_connectionString);
        _connection.Open();
        _transaction = _connection.BeginTransaction();

        // 2. Створюємо репозиторії, передаючи їм транзакцію
        // Це гарантує, що всі вони працюють в єдиному контексті
        PropertyRepository = new PropertyRepository(_transaction);
        TaskRepository = new TaskRepository(_transaction);
        ClientRepository = new ClientRepository(_transaction);
    }

    public void Commit()
    {
        try
        {
            _transaction.Commit();
        }
        catch
        {
            _transaction.Rollback();
            throw;
        }
        finally
        {
            _transaction.Dispose();
            _transaction = null;
        }
    }

    public void Rollback()
    {
        try
        {
            _transaction.Rollback();
        }
        finally
        {
            _transaction.Dispose();
            _transaction = null;
        }
    }

    public void Dispose()
    {
        if (_transaction != null)
        {
            _transaction.Dispose();
            _transaction = null;
        }

        if (_connection != null)
        {
            _connection.Dispose();
            _connection = null;
        }

        GC.SuppressFinalize(this);
    }
}