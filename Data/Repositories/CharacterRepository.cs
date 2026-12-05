using AlphaBot.Data.Models;
using Dapper;

namespace AlphaBot.Data.Repositories;

public sealed class CharacterRepository
{
    private readonly SqliteConnectionFactory _factory;

    public CharacterRepository(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<List<CharacterRecord>> GetUserCharactersAsync(ulong guildId, ulong userId)
    {
        using var conn = _factory.CreateConnection();
        const string sql = "SELECT guild_id AS GuildId, userid AS UserId, name AS Name, au AS Au, channel AS Channel, anketolog AS Anketolog FROM characters WHERE guild_id = @GuildId AND userid = @UserId;";
        var rows = await conn.QueryAsync<CharacterRecord>(sql, new { GuildId = (long)guildId, UserId = (long)userId });
        return rows.ToList();
    }

    public async Task<List<ulong>> GetAllAnketologsAsync(ulong guildId)
    {
        using var conn = _factory.CreateConnection();
        var rows = await conn.QueryAsync<long>("SELECT anketolog FROM characters WHERE guild_id = @GuildId;",
            new { GuildId = (long)guildId });
        return rows.Select(id => (ulong)id).ToList();
    }

    public async Task<List<(ulong UserId, int Count)>> GetAnketologStatisticsAsync(ulong guildId)
    {
        using var conn = _factory.CreateConnection();
        const string sql = @"
            SELECT anketolog AS UserId, COUNT(*) AS Count
            FROM characters
            WHERE guild_id = @GuildId AND anketolog != 0
            GROUP BY anketolog
            ORDER BY Count DESC;";
        var rows = await conn.QueryAsync<(long UserId, int Count)>(sql, new { GuildId = (long)guildId });
        return rows.Select(r => ((ulong)r.UserId, r.Count)).ToList();
    }

    public async Task RegisterAsync(ulong guildId, ulong userId, string name, string au, ulong channelId, ulong anketologId)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        await conn.ExecuteAsync(
            "INSERT INTO characters (guild_id, userid, name, au, channel, anketolog) VALUES (@GuildId, @UserId, @Name, @Au, @Channel, @Anketolog);",
            new { GuildId = (long)guildId, UserId = (long)userId, Name = name, Au = au, Channel = (long)channelId, Anketolog = (long)anketologId }, tx);

        await conn.ExecuteAsync(
            "INSERT OR REPLACE INTO used_character (guild_id, userid, name) VALUES (@GuildId, @UserId, @Name);",
            new { GuildId = (long)guildId, UserId = (long)userId, Name = name }, tx);

        await tx.CommitAsync();
    }

    public async Task<CharacterRecord?> RemoveAsync(ulong guildId, ulong userId, string name)
    {
        using var conn = _factory.CreateConnection();
        const string findSql = "SELECT guild_id AS GuildId, userid AS UserId, name AS Name, au AS Au, channel AS Channel, anketolog AS Anketolog FROM characters WHERE guild_id = @GuildId AND userid = @UserId AND name = @Name;";
        var character = await conn.QueryFirstOrDefaultAsync<CharacterRecord>(findSql, new { GuildId = (long)guildId, UserId = (long)userId, Name = name });
        if (character is null) return null;

        await conn.ExecuteAsync("DELETE FROM characters WHERE guild_id = @GuildId AND userid = @UserId AND name = @Name;",
            new { GuildId = (long)guildId, UserId = (long)userId, Name = name });
        return character;
    }

    public async Task SetMainCharacterAsync(ulong guildId, ulong userId, string name)
    {
        using var conn = _factory.CreateConnection();
        const string sql = "INSERT OR REPLACE INTO used_character (guild_id, userid, name) VALUES (@GuildId, @UserId, @Name);";
        await conn.ExecuteAsync(sql, new { GuildId = (long)guildId, UserId = (long)userId, Name = name });
    }

    public async Task<string?> GetMainCharacterAsync(ulong guildId, ulong userId)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<string>(
            "SELECT name FROM used_character WHERE guild_id = @GuildId AND userid = @UserId;",
            new { GuildId = (long)guildId, UserId = (long)userId });
    }
}
