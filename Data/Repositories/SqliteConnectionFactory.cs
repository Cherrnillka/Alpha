using Dapper;
using Microsoft.Data.Sqlite;

namespace AlphaBot.Data.Repositories;

public sealed class SqliteConnectionFactory
{
    private readonly string _connectionString;
    private readonly string _schemaPath;

    public SqliteConnectionFactory(string? baseDirectory = null)
    {
        string root = baseDirectory ?? AppContext.BaseDirectory;
        if (!Directory.Exists(Path.Combine(root, "Resources")) &&
            Directory.Exists(Path.Combine(Directory.GetCurrentDirectory(), "Resources")))
        {
            root = Directory.GetCurrentDirectory();
        }

        string resourcesDir = Path.Combine(root, "Resources");
        Directory.CreateDirectory(resourcesDir);

        string dbPath = Path.Combine(resourcesDir, "xcore.db");
        _schemaPath = Path.Combine(resourcesDir, "schema.sql");
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared,
            Pooling = true
        }.ToString();
    }

    public SqliteConnection CreateConnection() => new(_connectionString);

    public async Task InitializeDatabaseAsync(ulong defaultSeedGuildId = 0)
    {
        using var conn = CreateConnection();
        await conn.OpenAsync();
        await conn.ExecuteAsync("PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL;");

        if (File.Exists(_schemaPath))
        {
            string schemaSql = await File.ReadAllTextAsync(_schemaPath);
            using var transaction = await conn.BeginTransactionAsync();
            await conn.ExecuteAsync(schemaSql, transaction: transaction);
            await transaction.CommitAsync();
        }

        // Автоматическая миграция старых односерверных таблиц: добавление колонки guild_id, если её не было
        string[] multiGuildTables =
        {
            "blocked", "characters", "economy", "inventories", "rp_categories",
            "rp_likes", "rp_xp", "tags", "used_character", "warns",
            "staff", "valentine", "achievements", "clans", "nrp", "users_achiv", "tickets"
        };

        foreach (string table in multiGuildTables)
        {
            var columns = await conn.QueryAsync<string>($"SELECT name FROM pragma_table_info('{table}');");
            if (!columns.Contains("guild_id", StringComparer.OrdinalIgnoreCase))
            {
                await conn.ExecuteAsync($"ALTER TABLE {table} ADD COLUMN guild_id INTEGER NOT NULL DEFAULT {(long)defaultSeedGuildId};");
            }
            else if (defaultSeedGuildId != 0)
            {
                await conn.ExecuteAsync($"UPDATE {table} SET guild_id = @GuildId WHERE guild_id = 0;",
                    new { GuildId = (long)defaultSeedGuildId });
            }
        }
    }
}
