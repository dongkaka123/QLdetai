using Microsoft.Data.SqlClient;

namespace QLDeTaiNCKH.Api.Shared;

/// <summary>
/// Lớp mở kết nối trực tiếp tới SQL Server LocalDB (đơn giản, tường minh, không qua ORM phức tạp).
/// </summary>
public class DbHelper
{
    private readonly string _connectionString;

    public DbHelper(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=QL_DeTai_NCKH;Trusted_Connection=True;TrustServerCertificate=True;";
    }

    public DbHelper(string connectionString)
    {
        _connectionString = connectionString;
    }

    public string ConnectionString => _connectionString;

    public SqlConnection CreateConnection()
    {
        return new SqlConnection(_connectionString);
    }
}
