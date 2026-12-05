using AlphaBot.Data.Models;
using Dapper;

namespace AlphaBot.Data.Repositories;

public sealed class RpProgressRepository
{
    private readonly SqliteConnectionFactory _factory;

    public RpProgressRepository(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<HashSet<ulong>> GetRpCategoriesAsync(ulong guildId)
    {
        using var conn = _factory.CreateConnection();
        var rows = await conn.QueryAsync<long>("SELECT categoryid FROM rp_categories WHERE guild_id = @GuildId;",
            new { GuildId = (long)guildId });
        return rows.Select(r => (ulong)r).ToHashSet();
    }

    public async Task AddRpCategoryAsync(ulong guildId, ulong categoryId)
    {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(
            "INSERT OR IGNORE INTO rp_categories (guild_id, categoryid) VALUES (@GuildId, @CategoryId);",
            new { GuildId = (long)guildId, CategoryId = (long)categoryId });
    }

    public async Task AddRpXpSymbolsAsync(ulong guildId, ulong userId, long deltaSymbols)
    {
        using var conn = _factory.CreateConnection();
        const string sql = @"
            INSERT INTO rp_xp (guild_id, userid, symbols)
            VALUES (@GuildId, @UserId, MAX(0, @Delta))
            ON CONFLICT(guild_id, userid)
            DO UPDATE SET symbols = MAX(0, rp_xp.symbols + @Delta);";
        await conn.ExecuteAsync(sql, new { GuildId = (long)guildId, UserId = (long)userId, Delta = deltaSymbols });
    }

    public async Task<long> GetUserRpSymbolsAsync(ulong guildId, ulong userId)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<long?>(
            "SELECT symbols FROM rp_xp WHERE guild_id = @GuildId AND userid = @UserId;",
            new { GuildId = (long)guildId, UserId = (long)userId }) ?? 0L;
    }

    public async Task<(int Likes, int Dislikes)> GetUserRpLikesAsync(ulong guildId, ulong userId)
    {
        using var conn = _factory.CreateConnection();
        var rec = await conn.QueryFirstOrDefaultAsync<RpLikesRecord>(
            "SELECT guild_id AS GuildId, userid AS UserId, likes AS Likes, dislikes AS Dislikes FROM rp_likes WHERE guild_id = @GuildId AND userid = @UserId;",
            new { GuildId = (long)guildId, UserId = (long)userId });
        return rec is null ? (0, 0) : (rec.Likes, rec.Dislikes);
    }

    public async Task ModifyRpLikesAsync(ulong guildId, ulong userId, int deltaLikes, int deltaDislikes)
    {
        using var conn = _factory.CreateConnection();
        const string sql = @"
            INSERT INTO rp_likes (guild_id, userid, likes, dislikes)
            VALUES (@GuildId, @UserId, MAX(0, @DeltaLikes), MAX(0, @DeltaDislikes))
            ON CONFLICT(guild_id, userid)
            DO UPDATE SET
                likes = MAX(0, rp_likes.likes + @DeltaLikes),
                dislikes = MAX(0, rp_likes.dislikes + @DeltaDislikes);";
        await conn.ExecuteAsync(sql, new
        {
            GuildId = (long)guildId,
            UserId = (long)userId,
            DeltaLikes = deltaLikes,
            DeltaDislikes = deltaDislikes
        });
    }
}
