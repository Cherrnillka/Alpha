using AlphaBot.Data.Models;
using Dapper;

namespace AlphaBot.Data.Repositories;

public sealed class TagRepository
{
    private readonly SqliteConnectionFactory _factory;

    public TagRepository(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<TagRecord?> GetAsync(ulong guildId, string tag)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<TagRecord>(
            "SELECT guild_id AS GuildId, tag AS Tag, value AS Value, author AS Author FROM tags WHERE guild_id = @GuildId AND tag = @Tag;",
            new { GuildId = (long)guildId, Tag = tag.ToLowerInvariant() });
    }

    public async Task CreateAsync(ulong guildId, string tag, string value, ulong authorId)
    {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(
            "INSERT INTO tags (guild_id, tag, value, author) VALUES (@GuildId, @Tag, @Value, @Author);",
            new { GuildId = (long)guildId, Tag = tag.ToLowerInvariant(), Value = value, Author = (long)authorId });
    }

    public async Task DeleteAsync(ulong guildId, string tag)
    {
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync("DELETE FROM tags WHERE guild_id = @GuildId AND tag = @Tag;",
            new { GuildId = (long)guildId, Tag = tag.ToLowerInvariant() });
    }
}
