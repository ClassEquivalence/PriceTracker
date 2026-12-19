using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using PriceTracker.Modules.Repository.DataAccess.EFCore;

namespace PriceTrackerTest.Utils.TestAppBuilder.Repository
{
    public class PriceTrackerTestContext : PriceTrackerContext
    {
        private SqliteConnection _connection;
        public PriceTrackerTestContext(SqliteConnection connection,
            ILogger<PriceTrackerTestContext>? logger) : base(logger)
        {
            _connection = connection;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            var options = optionsBuilder
                .UseSqlite(_connection).LogTo((id, level) => true,
                data => _logger?.Log(data.LogLevel, data.ToString()));
        }

    }
}
