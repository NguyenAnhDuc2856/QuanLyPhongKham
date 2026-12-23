using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace DAL.Helper;

public interface IDbConnectionFactory
{
    /// <summary>Mở kết nối mới (connection pooling của SqlClient lo việc tái sử dụng).</summary>
    Task<SqlConnection> OpenAsync();
}

public class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    static SqlConnectionFactory()
    {
        // ma_nguoi_dung  ->  MaNguoiDung (map cột snake_case vào property PascalCase)
        DefaultTypeMap.MatchNamesWithUnderscores = true;
        SqlMapper.AddTypeHandler(new DateOnlyHandler());
    }

    public SqlConnectionFactory(string connectionString) => _connectionString = connectionString;

    public async Task<SqlConnection> OpenAsync()
    {
        var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();
        return conn;
    }
}

internal class DateOnlyHandler : SqlMapper.TypeHandler<DateOnly>
{
    public override DateOnly Parse(object value) => DateOnly.FromDateTime((DateTime)value);

    public override void SetValue(IDbDataParameter parameter, DateOnly value)
    {
        parameter.DbType = DbType.Date;
        parameter.Value = value.ToDateTime(TimeOnly.MinValue);
    }
}
