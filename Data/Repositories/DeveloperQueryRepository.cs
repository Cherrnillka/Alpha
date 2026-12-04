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
        int guilds = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM guild_settings;");
        int nrp = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM nrp;");
        int chars = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM characters;");
        int clans = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM clans;");
        int inv = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM inventories;");
        int warns = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM warns;");
        int tags = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM tags;");
        int staff = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM staff;");

        string dbPath = GetDatabaseFilePath();
        long size = File.Exists(dbPath) ? new FileInfo(dbPath).Length : 0L;

        return new DatabaseMetrics(guilds, nrp, chars, clans, inv, warns, tags, staff, size);
    }

    public async Task<(int NrpUsers, int Characters, int Clans, int Warns, int Tags)> GetGuildSummaryAsync(ulong guildId)
    {
        using var conn = factory.CreateConnection();
        var param = new { GuildId = (long)guildId };
        int nrp = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM nrp WHERE guild_id = @GuildId;", param);
        int chars = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM characters WHERE guild_id = @GuildId;", param);
        int clans = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM clans WHERE guild_id = @GuildId;", param);
        int warns = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM warns WHERE guild_id = @GuildId;", param);
        int tags = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM tags WHERE guild_id = @GuildId;", param);
        return (nrp, chars, clans, warns, tags);
    }

    public async Task<UserCrossGuildDossier> GetUserDossierAsync(ulong userId)
    {
        using var conn = factory.CreateConnection();
        var param = new { UserId = (long)userId };

        var nrp = (await conn.QueryAsync<NrpAccount>(
            "SELECT guild_id AS GuildId, userid AS UserId, money AS Money, series AS Series, date AS Date, clan_role AS ClanRole, COALESCE(dover, 0) AS Dover, COALESCE(max_char, 1) AS MaxChar FROM nrp WHERE userid = @UserId;",
            param)).ToList();

        var chars = (await conn.QueryAsync<CharacterRecord>(
            "SELECT guild_id AS GuildId, userid AS UserId, name AS Name, au AS Au, channel AS Channel, anketolog AS Anketolog FROM characters WHERE userid = @UserId;",
            param)).ToList();

        var clans = (await conn.QueryAsync<ClanRecord>(
            "SELECT id AS Id, guild_id AS GuildId, name AS Name, level AS Level, owner AS Owner, role AS Role, CAST(color AS INTEGER) AS Color, description AS Description, party AS Party, max_char AS MaxChar FROM clans WHERE owner = @UserId;",
            param)).ToList();

        var warns = (await conn.QueryAsync<WarnRecord>(
            "SELECT guild_id AS GuildId, id AS Id, userid AS UserId, grade AS Grade, reason AS Reason FROM warns WHERE userid = @UserId;",
            param)).ToList();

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
