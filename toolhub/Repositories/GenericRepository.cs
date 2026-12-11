using System.ComponentModel.DataAnnotations.Schema;
using System.Data;
using System.Reflection;
using Dapper;

public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly IDbConnection _connection;
    private readonly string _tablename;
    public GenericRepository(IDbConnection connection)
    {
        _connection = connection;
        var tableAttr = typeof(T).GetCustomAttribute<TableAttribute>();
        _tablename = tableAttr != null ? tableAttr.Name : $"{typeof(T).Name}s";
    } 
    public async Task<int> AddAsync(T entity)
    {
        var properties = GetProperties();
        var columns = string.Join(", ",properties);
        var parameters = string.Join(", ",properties.Select(p=>$"@{p}"));
        string query = $"Insert Into {_tablename} ({columns}) values ({parameters})";
        return await _connection.ExecuteAsync(query,entity);
    }

    public async Task<bool> DeleteAsync(int Id)
    {
        string query = $"Delete From {_tablename} Where Id = @Id";
        var rowsAffected = await _connection.ExecuteAsync(query,new { Id = Id });
        return rowsAffected > 0;
    }

    public async Task<IEnumerable<T>> GetAllAsync()
    {
        string query = $"Select * From {_tablename}";
        return await _connection.QueryAsync<T>(query);
    }

    public async Task<T?> GetByIdAsync(int Id)
    {
        string query = $"Select * From {_tablename} Where Id = @Id";
        return await _connection.QueryFirstOrDefaultAsync<T>(query,new {Id = Id});
    }

    public async Task<bool> UpdateAsync(T entity)
    {
        var properties = GetProperties();
        var setClause = string.Join(", ",properties.Select(p=>$"{p} = @{p}"));
        string query = $"Update {_tablename} Set {setClause} Where Id = @Id";
        var rowsAffected = await _connection.ExecuteAsync(query,entity);
        return rowsAffected > 0;
    }
    public IEnumerable<string> GetProperties()
    {
        return typeof(T).GetProperties()
                        .Where(p =>
                            p.Name != "Id"
                            && p.GetCustomAttribute<NotMappedAttribute>() == null
                            && IsSimpleType(p.PropertyType)
                        )
                        .Select(p => p.Name);
    }
    public bool IsSimpleType(Type type)
    {
        var underlaying = Nullable.GetUnderlyingType(type) ?? type; 
        return underlaying.IsPrimitive || underlaying.IsEnum || underlaying == typeof(string) || underlaying == typeof(decimal) || underlaying == typeof(DateTime); 
    }
}