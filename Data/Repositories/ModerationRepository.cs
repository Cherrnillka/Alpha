using AlphaBot.Data.Models;
using Dapper;

namespace AlphaBot.Data.Repositories;

public sealed class ModerationRepository
{
    private readonly SqliteConnectionFactory _factory;

    public ModerationRepository(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<List<WarnRecord>> GetUserWarnsAsync(ulong guildId, ulong userId)
    {
        using var conn = _factory.CreateConnection();
        const string sql = "SELECT guild_id AS GuildId, id AS Id, userid AS UserId, grade AS Grade, reason AS Reason FROM warns WHERE guild_id = @GuildId AND userid = @UserId ORDER BY id;";
        var rows = await conn.QueryAsync<WarnRecord>(sql, new { GuildId = (long)guildId, UserId = (long)userId });
        return rows.ToList();
    }

    public async Task<int> AddWarnAsync(ulong guildId, ulong userId, int grade, string reason)
    {
        using var conn = _factory.CreateConnection();
        const string sql = @"
            INSERT INTO warns (guild_id, id, userid, grade, reason)
            VALUES (
                @GuildId,
                COALESCE((SELECT MAX(id) FROM warns WHERE guild_id = @GuildId AND userid = @UserId), 0) + 1,
                @UserId,
                @Grade,
                @Reason
            )
            RETURNING id;";
        return await conn.ExecuteScalarAsync<int>(sql, new { GuildId = (long)guildId, UserId = (long)userId, Grade = grade, Reason = reason });
    }

    public async Task<WarnRecord?> RemoveWarnAsync(ulong guildId, ulong userId, int warnId)
    {
        using var conn = _factory.CreateConnection();
        const string selectSql = "SELECT guild_id AS GuildId, id AS Id, userid AS UserId, grade AS Grade, reason AS Reason FROM warns WHERE guild_id = @GuildId AND id = @Id AND userid = @UserId;";
        var warn = await conn.QueryFirstOrDefaultAsync<WarnRecord>(selectSql, new { GuildId = (long)guildId, Id = warnId, UserId = (long)userId });
        if (warn is null) return null;

        await conn.ExecuteAsync("DELETE FROM warns WHERE guild_id = @GuildId AND id = @Id AND userid = @UserId;",
            new { GuildId = (long)guildId, Id = warnId, UserId = (long)userId });
        return warn;
    }

    public async Task AddBlockedUserAsync(ulong guildId, ulong userId, long timestamp)
    {
        using var conn = _factory.CreateConnection();
        const string sql = "INSERT OR REPLACE INTO blocked (guild_id, userid, time) VALUES (@GuildId, @UserId, @Time);";
        await conn.ExecuteAsync(sql, new { GuildId = (long)guildId, UserId = (long)userId, Time = timestamp });
    }

    public async Task RemoveBlockedUserAsync(ulong guildId, ulong userId)
    {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync("DELETE FROM blocked WHERE guild_id = @GuildId AND userid = @UserId;",
            new { GuildId = (long)guildId, UserId = (long)userId });
    }

    public async Task<List<ulong>> GetAllBlockedUsersAsync(ulong guildId)
    {
        using var conn = _factory.CreateConnection();
        var ids = await conn.QueryAsync<long>("SELECT userid FROM blocked WHERE guild_id = @GuildId;",
            new { GuildId = (long)guildId });
        return ids.Select(id => (ulong)id).ToList();
    }
}
