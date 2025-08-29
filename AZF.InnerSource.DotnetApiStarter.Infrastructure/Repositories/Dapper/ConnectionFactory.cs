using System.Data;
using Npgsql;

namespace AZF.InnerSource.DotnetApiStarter.Infrastructure.Repositories.Dapper
{
    public interface IConnectionFactory
    {
        IDbConnection CreateConnection();
    }

    public class PostgresConnectionFactory : IConnectionFactory
    {
        private readonly string _connectionString;

        public PostgresConnectionFactory(string connectionString)
        {
            _connectionString = connectionString;
        }

        public IDbConnection CreateConnection()
        {
            return new NpgsqlConnection(_connectionString);
        }
    }
}
