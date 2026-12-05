using System.Collections.Concurrent;
using AlphaBot.Data.Models;
using Dapper;

namespace AlphaBot.Data.Repositories;

public sealed class ClanRepository
{
    private readonly SqliteConnectionFactory _factory;
    private readonly NrpRepository _nrpRepo;
    private readonly ConcurrentDictionary<(ulong GuildId, ulong RoleId), ClanRecord?> _roleCache = new();

    public ClanRepository(SqliteConnectionFactory factory, NrpRepository nrpRepo)
    {
        _factory = factory;
        _nrpRepo = nrpRepo;
    }

    private void InvalidateGuildCache(ulong guildId)
    {
        foreach (var key in _roleCache.Keys)
        {
            if (key.GuildId == guildId)
            {
                _roleCache.TryRemove(key, out _);
            }
        }
    }

    public async Task<ClanRecord?> GetByOwnerAsync(ulong guildId, ulong ownerId)
    {
        using var conn = _factory.CreateConnection();
        const string sql = @"
            SELECT id AS Id, guild_id AS GuildId, name AS Name, level AS Level, owner AS Owner, role AS Role,
                   CAST(color AS INTEGER) AS Color, description AS Description, party AS Party, max_char AS MaxChar
            FROM clans WHERE guild_id = @GuildId AND owner = @OwnerId;";
        return await conn.QueryFirstOrDefaultAsync<ClanRecord>(sql, new { GuildId = (long)guildId, OwnerId = (long)ownerId });
    }

    public async Task<ClanRecord?> GetByRoleAsync(ulong guildId, ulong roleId)
    {
        var cacheKey = (guildId, roleId);
        if (_roleCache.TryGetValue(cacheKey, out var cached))
            return cached;

        using var conn = _factory.CreateConnection();
        const string sql = @"
            SELECT id AS Id, guild_id AS GuildId, name AS Name, level AS Level, owner AS Owner, role AS Role,
                   CAST(color AS INTEGER) AS Color, description AS Description, party AS Party, max_char AS MaxChar
            FROM clans WHERE guild_id = @GuildId AND role = @RoleId;";
        var record = await conn.QueryFirstOrDefaultAsync<ClanRecord>(sql, new { GuildId = (long)guildId, RoleId = (long)roleId });
        _roleCache[cacheKey] = record;
        return record;
    }

    public async Task<List<ClanRecord>> GetAllAsync(ulong guildId)
    {
        using var conn = _factory.CreateConnection();
        const string sql = @"
            SELECT id AS Id, guild_id AS GuildId, name AS Name, level AS Level, owner AS Owner, role AS Role,
                   CAST(color AS INTEGER) AS Color, description AS Description, party AS Party, max_char AS MaxChar
            FROM clans WHERE guild_id = @GuildId;";
        var rows = await conn.QueryAsync<ClanRecord>(sql, new { GuildId = (long)guildId });
        return rows.ToList();
    }

    public async Task CreateAsync(ulong guildId, string name, ulong ownerId, string description, ulong roleId, uint color)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        const string insertSql = @"
            INSERT INTO clans (guild_id, name, level, owner, role, color, description, party, max_char)
            VALUES (@GuildId, @Name, 0, @Owner, @Role, @Color, @Description, @Party, 0);";
        await conn.ExecuteAsync(insertSql, new
        {
            GuildId = (long)guildId,
            Name = name,
            Owner = (long)ownerId,
            Role = (long)roleId,
            Color = color,
            Description = description,
            Party = $"{ownerId},"
        }, tx);

        const string updateNrpSql = @"
            UPDATE nrp SET money = money - 2500, clan_role = @Role WHERE guild_id = @GuildId AND userid = @Owner;";
        await conn.ExecuteAsync(updateNrpSql, new { Role = (long)roleId, GuildId = (long)guildId, Owner = (long)ownerId }, tx);

        await tx.CommitAsync();
        InvalidateGuildCache(guildId);
    }

    public async Task DeleteAsync(ulong guildId, ulong ownerId, ulong roleId)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        await conn.ExecuteAsync("DELETE FROM clans WHERE guild_id = @GuildId AND owner = @Owner;",
            new { GuildId = (long)guildId, Owner = (long)ownerId }, tx);
        await conn.ExecuteAsync("UPDATE nrp SET money = money + 2500 WHERE guild_id = @GuildId AND userid = @Owner;",
            new { GuildId = (long)guildId, Owner = (long)ownerId }, tx);
        await conn.ExecuteAsync("UPDATE nrp SET clan_role = NULL WHERE guild_id = @GuildId AND clan_role = @Role;",
            new { GuildId = (long)guildId, Role = (long)roleId }, tx);

        await tx.CommitAsync();
        InvalidateGuildCache(guildId);
    }

    public async Task AddMemberAsync(ulong guildId, ulong ownerId, ulong memberId, ulong roleId, string newParty)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        await conn.ExecuteAsync(
            "UPDATE clans SET party = @Party WHERE guild_id = @GuildId AND owner = @Owner;",
            new { Party = newParty, GuildId = (long)guildId, Owner = (long)ownerId }, tx);

        await conn.ExecuteAsync(@"
            INSERT INTO nrp (guild_id, userid, money, series, clan_role, dover, max_char)
            VALUES (@GuildId, @UserId, 0.0, 0, @Role, 0, 1)
            ON CONFLICT(guild_id, userid)
            DO UPDATE SET clan_role = @Role;",
            new { Role = (long)roleId, GuildId = (long)guildId, UserId = (long)memberId }, tx);

        await tx.CommitAsync();
        InvalidateGuildCache(guildId);
    }

    public async Task RemoveMemberAsync(ulong guildId, ulong roleId, ulong memberId, string newParty)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        await conn.ExecuteAsync(
            "UPDATE clans SET party = @Party WHERE guild_id = @GuildId AND role = @Role;",
            new { Party = newParty, GuildId = (long)guildId, Role = (long)roleId }, tx);

        await conn.ExecuteAsync(
            "UPDATE nrp SET clan_role = NULL WHERE guild_id = @GuildId AND userid = @UserId;",
            new { GuildId = (long)guildId, UserId = (long)memberId }, tx);

        await tx.CommitAsync();
        InvalidateGuildCache(guildId);
    }

    public async Task UpdateDetailsAsync(ulong guildId, ulong ownerId, string name, string description, uint color)
    {
        using var conn = _factory.CreateConnection();
        const string sql = @"
            UPDATE clans
            SET name = @Name, description = @Description, color = @Color
            WHERE guild_id = @GuildId AND owner = @Owner;";
        await conn.ExecuteAsync(sql, new
        {
            Name = name,
            Description = description,
            Color = color,
            GuildId = (long)guildId,
            Owner = (long)ownerId
        });
        InvalidateGuildCache(guildId);
    }

    public async Task UpgradeLevelAsync(ulong guildId, ulong ownerId, int newLevel, double cost)
    {
        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        int maxCharBonus = newLevel >= 4 ? 1 : 0;
        await conn.ExecuteAsync(
            "UPDATE clans SET level = @Level, max_char = @MaxChar WHERE guild_id = @GuildId AND owner = @Owner;",
            new { Level = newLevel, MaxChar = maxCharBonus, GuildId = (long)guildId, Owner = (long)ownerId }, tx);

        await conn.ExecuteAsync(
            "UPDATE nrp SET money = money - @Cost WHERE guild_id = @GuildId AND userid = @Owner;",
            new { Cost = cost, GuildId = (long)guildId, Owner = (long)ownerId }, tx);

        await tx.CommitAsync();
        InvalidateGuildCache(guildId);
    }
}
