namespace RankingUp.Infrastructure.Configuration
{
    public sealed class Settings
    {
        public DatabaseContext? DatabaseContext { get; set; }
    }

    public class DatabaseContext
    {
        public string? ConnectionString { get; set; }
    }
}
