using AlphaBot.Data.Models;
using Dapper;

namespace AlphaBot.Data.Repositories;

/// <summary>
/// Безопасный репозиторий телеметрии, аналитики и обслуживания БД для Дев-панели (без риска SQL-инъекций и ручных запросов).
/// </summary>
public sealed class DeveloperQueryRepository(SqliteConnectionFactory factory)
{
    public static string GetDatabaseFilePath()
    {
        string root = AppContext.BaseDirectory;
        if (!Directory.Exists(Path.Combine(root, "Resources")) &&
            Directory.Exists(Path.Combine(Directory.GetCurrentDirectory(), "Resources")))
        {
            root = Directory.GetCurrentDirectory();
        }
        return Path.Combine(root, "Resources", "xcore.db");
    }

    public async Task<DatabaseMetrics> GetDatabaseMetricsAsync()
    {
        using var conn = factory.CreateConnection();
        const string sql = @"
            SELECT
                (SELECT COUNT(*) FROM guild_settings) AS Guilds,
                (SELECT COUNT(*) FROM nrp) AS Nrp,
                (SELECT COUNT(*) FROM characters) AS Chars,
                (SELECT COUNT(*) FROM clans) AS Clans,
                (SELECT COUNT(*) FROM inventories) AS Inv,
                (SELECT COUNT(*) FROM warns) AS Warns,
                (SELECT COUNT(*) FROM tags) AS Tags,
                (SELECT COUNT(*) FROM staff) AS Staff;";

        var counts = await conn.QuerySingleAsync<(int Guilds, int Nrp, int Chars, int Clans, int Inv, int Warns, int Tags, int Staff)>(sql);

        string dbPath = GetDatabaseFilePath();
        long size = File.Exists(dbPath) ? new FileInfo(dbPath).Length : 0L;

        return new DatabaseMetrics(
            counts.Guilds,
            counts.Nrp,
            counts.Chars,
            counts.Clans,
            counts.Inv,
            counts.Warns,
            counts.Tags,
            counts.Staff,
            size);
    }

    public async Task<(int NrpUsers, int Characters, int Clans, int Warns, int Tags)> GetGuildSummaryAsync(ulong guildId)
    {
        using var conn = factory.CreateConnection();
        const string sql = @"
            SELECT
                (SELECT COUNT(*) FROM nrp WHERE guild_id = @GuildId) AS NrpUsers,
                (SELECT COUNT(*) FROM characters WHERE guild_id = @GuildId) AS Characters,
                (SELECT COUNT(*) FROM clans WHERE guild_id = @GuildId) AS Clans,
                (SELECT COUNT(*) FROM warns WHERE guild_id = @GuildId) AS Warns,
                (SELECT COUNT(*) FROM tags WHERE guild_id = @GuildId) AS Tags;";

        return await conn.QuerySingleAsync<(int NrpUsers, int Characters, int Clans, int Warns, int Tags)>(
            sql,
            new { GuildId = (long)guildId });
    }

    public async Task<UserCrossGuildDossier> GetUserDossierAsync(ulong userId)
    {
        using var conn = factory.CreateConnection();
        const string sql = @"
            SELECT guild_id AS GuildId, userid AS UserId, money AS Money, series AS Series, date AS Date, clan_role AS ClanRole, COALESCE(dover, 0) AS Dover, COALESCE(max_char, 1) AS MaxChar FROM nrp WHERE userid = @UserId;
            SELECT guild_id AS GuildId, userid AS UserId, name AS Name, au AS Au, channel AS Channel, anketolog AS Anketolog FROM characters WHERE userid = @UserId;
            SELECT id AS Id, guild_id AS GuildId, name AS Name, level AS Level, owner AS Owner, role AS Role, CAST(color AS INTEGER) AS Color, description AS Description, party AS Party, max_char AS MaxChar FROM clans WHERE owner = @UserId;
            SELECT guild_id AS GuildId, id AS Id, userid AS UserId, grade AS Grade, reason AS Reason FROM warns WHERE userid = @UserId;";

        using var multi = await conn.QueryMultipleAsync(sql, new { UserId = (long)userId });
        var nrp = (await multi.ReadAsync<NrpAccount>()).ToList();
        var chars = (await multi.ReadAsync<CharacterRecord>()).ToList();
        var clans = (await multi.ReadAsync<ClanRecord>()).ToList();
        var warns = (await multi.ReadAsync<WarnRecord>()).ToList();

        return new UserCrossGuildDossier(userId, nrp, chars, clans, warns);
    }

    public async Task ClearAllUserWarnsAsync(ulong guildId, ulong userId)
    {
        using var conn = factory.CreateConnection();
        await conn.ExecuteAsync(
            "DELETE FROM warns WHERE guild_id = @GuildId AND userid = @UserId;",
            new { GuildId = (long)guildId, UserId = (long)userId });
    }

    public async Task SetUserMaxSlotsAsync(ulong guildId, ulong userId, int maxSlots)
    {
        using var conn = factory.CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE nrp SET max_char = @MaxSlots WHERE guild_id = @GuildId AND userid = @UserId;",
            new { MaxSlots = Math.Max(1, maxSlots), GuildId = (long)guildId, UserId = (long)userId });
    }

    public async Task OptimizeDatabaseAsync()
    {
        using var conn = factory.CreateConnection();
        await conn.ExecuteAsync("PRAGMA wal_checkpoint(TRUNCATE); VACUUM;");
    }

    public async Task<string> CreateSafeBackupCopyAsync()
    {
        using var conn = factory.CreateConnection();
        await conn.ExecuteAsync("PRAGMA wal_checkpoint(FULL);");

        string sourcePath = GetDatabaseFilePath();
        string backupPath = Path.Combine(Path.GetDirectoryName(sourcePath)!, $"xcore_backup_{DateTime.UtcNow:yyyyMMdd_HHmmss}.db");
        File.Copy(sourcePath, backupPath, overwrite: true);
        return backupPath;
    }
}
