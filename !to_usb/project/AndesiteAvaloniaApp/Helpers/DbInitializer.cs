using Microsoft.Data.Sqlite;
using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;

namespace AndesiteAvaloniaApp.Helpers
{
    public class DbInitializer(string dbPath)
    {
        private readonly string _dbPath = dbPath;

        public async Task InitializeAsync()
        {
            var directory = Path.GetDirectoryName(_dbPath)!;
            Directory.CreateDirectory(directory);

            var connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = _dbPath
            };

            await using var connection = new SqliteConnection(connectionString.ToString());
            await connection.OpenAsync();

            await using (var command = connection.CreateCommand())
            {
                command.CommandText = "PRAGMA foreign_keys = ON;";
                await command.ExecuteNonQueryAsync();
            }

            await using (var command = connection.CreateCommand())
            {
                command.CommandText = @"SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '__AppMetadata';";

                var exists = Convert.ToInt32(await command.ExecuteScalarAsync());

                if (exists > 0)
                {
                    command.CommandText = @"SELECT COUNT(*) FROM __AppMetadata WHERE Key = 'Initialized' AND Value = 'true';";

                    var initialized = Convert.ToInt32(await command.ExecuteScalarAsync());

                    if (initialized > 0)
                        return;
                }
            }

            var assembly = Assembly.GetExecutingAssembly();

            await using var stream = assembly.GetManifestResourceStream("AndesiteAvaloniaApp.sqlite_script.sql")
                ?? throw new FileNotFoundException("SQL-скрипт не найден.");

            using var reader = new StreamReader(stream);
            var sql = await reader.ReadToEndAsync();

            await using var transaction = await connection.BeginTransactionAsync();

            await using (var command = connection.CreateCommand())
            {
                command.Transaction = (SqliteTransaction)transaction;

                command.CommandText = sql;

                await command.ExecuteNonQueryAsync();
            }

            await using (var command = connection.CreateCommand())
            {
                command.Transaction = (SqliteTransaction)transaction;

                command.CommandText = @"CREATE TABLE IF NOT EXISTS __AppMetadata (Key TEXT PRIMARY KEY, Value TEXT NOT NULL);
INSERT OR REPLACE INTO __AppMetadata (Key, Value) VALUES ('Initialized', 'true');";

                await command.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        }
    }
}
