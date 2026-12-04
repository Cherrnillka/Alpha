using AlphaBot.Data.Models;
using Dapper;

namespace AlphaBot.Data.Repositories;

public sealed class AchievementRepository
{
    private readonly SqliteConnectionFactory _factory;

    public AchievementRepository(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task CreateAsync(ulong guildId, int id, string name, string emoji, string descr)
    {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(
            "INSERT OR REPLACE INTO achievements (guild_id, id, name, emoji, descr) VALUES (@GuildId, @Id, @Name, @Emoji, @Descr);",
            new { GuildId = (long)guildId, Id = id, Name = name, Emoji = emoji, Descr = descr });
    }

    public async Task<List<AchievementRecord>> GetAllAsync(ulong guildId)
    {
        using var conn = _factory.CreateConnection();
        var rows = await conn.QueryAsync<AchievementRecord>(
            "SELECT guild_id AS GuildId, id AS Id, name AS Name, emoji AS Emoji, descr AS Descr FROM achievements WHERE guild_id = @GuildId ORDER BY id;",
            new { GuildId = (long)guildId });
        return rows.ToList();
    }

    public async Task<AchievementRecord?> GetByIdAsync(ulong guildId, int id)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<AchievementRecord>(
            "SELECT guild_id AS GuildId, id AS Id, name AS Name, emoji AS Emoji, descr AS Descr FROM achievements WHERE guild_id = @GuildId AND id = @Id;",
            new { GuildId = (long)guildId, Id = id });
    }

    public async Task<List<AchievementRecord>> GetUserAchievementsAsync(ulong guildId, ulong userId)
    {
        using var conn = _factory.CreateConnection();
        const string sql = @"
            SELECT a.guild_id AS GuildId, a.id AS Id, a.name AS Name, a.emoji AS Emoji, a.descr AS Descr
            FROM achievements a
            INNER JOIN users_achiv u ON u.guild_id = a.guild_id AND u.achivid = a.id
            WHERE u.guild_id = @GuildId AND u.userid = @UserId
            ORDER BY a.id;";
        var rows = await conn.QueryAsync<AchievementRecord>(sql, new { GuildId = (long)guildId, UserId = (long)userId });
        return rows.ToList();
    }

    public async Task<bool> GrantAsync(ulong guildId, ulong userId, int achievementId)
    {
        using var conn = _factory.CreateConnection();
        var exists = await conn.QueryFirstOrDefaultAsync<int?>(
            "SELECT 1 FROM users_achiv WHERE guild_id = @GuildId AND userid = @UserId AND achivid = @AchivId;",
            new { GuildId = (long)guildId, UserId = (long)userId, AchivId = achievementId });
        if (exists.HasValue) return false;

        await conn.ExecuteAsync(
            "INSERT INTO users_achiv (guild_id, userid, achivid) VALUES (@GuildId, @UserId, @AchivId);",
            new { GuildId = (long)guildId, UserId = (long)userId, AchivId = achievementId });
        return true;
    }

    public async Task<bool> RevokeAsync(ulong guildId, ulong userId, int achievementId)
    {
        using var conn = _factory.CreateConnection();
        int affected = await conn.ExecuteAsync(
            "DELETE FROM users_achiv WHERE guild_id = @GuildId AND userid = @UserId AND achivid = @AchivId;",
            new { GuildId = (long)guildId, UserId = (long)userId, AchivId = achievementId });
        return affected > 0;
    }
}
