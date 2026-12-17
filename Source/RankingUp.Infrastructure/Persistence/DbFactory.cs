using Npgsql;
using RankingUp.Infrastructure.Configuration;

namespace RankingUp.Infrastructure.Persistence
{
    /// <summary>Creates PostgreSQL connections, the only supported database (tech plan decision 10).</summary>
    public class DbFactory
    {
        private readonly string _connectionString;
        public DbFactory(Settings OptionsSettings)
        {
            this._connectionString = OptionsSettings?.DatabaseContext?.ConnectionString ?? "";
        }

        public NpgsqlConnection CreateConnection() => new NpgsqlConnection(this._connectionString);
    }
}
