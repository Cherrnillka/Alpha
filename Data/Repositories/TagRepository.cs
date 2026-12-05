using System.Collections.Concurrent;
using AlphaBot.Data.Models;
using Dapper;

namespace AlphaBot.Data.Repositories;

public sealed class TagRepository
{
    private readonly SqliteConnectionFactory _factory;
    private readonly ConcurrentDictionary<(ulong GuildId, string Tag), TagRecord?> _cache = new();

    public TagRepository(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<TagRecord?> GetAsync(ulong guildId, string tag)
    {
        string normalized = tag.ToLowerInvariant();
        var key = (guildId, normalized);
        if (_cache.TryGetValue(key, out var cached))
            return cached;

        using var conn = _factory.CreateConnection();
        var record = await conn.QueryFirstOrDefaultAsync<TagRecord>(
            "SELECT guild_id AS GuildId, tag AS Tag, value AS Value, author AS Author FROM tags WHERE guild_id = @GuildId AND tag = @Tag;",
            new { GuildId = (long)guildId, Tag = normalized });

        _cache[key] = record;
        return record;
    }

    public async Task CreateAsync(ulong guildId, string tag, string value, ulong authorId)
    {
        string normalized = tag.ToLowerInvariant();
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(
            "INSERT OR REPLACE INTO tags (guild_id, tag, value, author) VALUES (@GuildId, @Tag, @Value, @Author);",
            new { GuildId = (long)guildId, Tag = normalized, Value = value, Author = (long)authorId });

        _cache[(guildId, normalized)] = new TagRecord
        {
            GuildId = guildId,
            Tag = normalized,
            Value = value,
            Author = authorId
        };
    }

    public async Task DeleteAsync(ulong guildId, string tag)
    {
        string normalized = tag.ToLowerInvariant();
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync("DELETE FROM tags WHERE guild_id = @GuildId AND tag = @Tag;",
            new { GuildId = (long)guildId, Tag = normalized });

        _cache[(guildId, normalized)] = null;
    }
}
