using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace DAL;

public interface IDbConnectionFactory
{
    SqlConnection Create();
}

public class DbConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    static DbConnectionFactory()
    {
        // cột ma_nguoi_dung -> thuộc tính MaNguoiDung
        DefaultTypeMap.MatchNamesWithUnderscores = true;
        SqlMapper.AddTypeHandler(new DateOnlyHandler());
    }

    public DbConnectionFactory(string connectionString) => _connectionString = connectionString;

    public SqlConnection Create() => new SqlConnection(_connectionString);

    // Dapper chưa hỗ trợ sẵn DateOnly
    private class DateOnlyHandler : SqlMapper.TypeHandler<DateOnly>
    {
        public override DateOnly Parse(object value) => DateOnly.FromDateTime((DateTime)value);

        public override void SetValue(IDbDataParameter parameter, DateOnly value)
        {
            parameter.DbType = DbType.Date;
            parameter.Value = value.ToDateTime(TimeOnly.MinValue);
        }
    }
}
