using AlphaBot.Data.Models;
using Dapper;

namespace AlphaBot.Data.Repositories;

public sealed class InventoryRepository
{
    private readonly SqliteConnectionFactory _factory;

    public InventoryRepository(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<List<InventoryItemRecord>> GetInventoryAsync(ulong guildId, ulong userId)
    {
        using var conn = _factory.CreateConnection();
        const string sql = "SELECT guild_id AS GuildId, userid AS UserId, name AS Name, description AS Description, amount AS Amount FROM inventories WHERE guild_id = @GuildId AND userid = @UserId;";
        var rows = await conn.QueryAsync<InventoryItemRecord>(sql, new { GuildId = (long)guildId, UserId = (long)userId });
        return rows.ToList();
    }

    public async Task AddItemAsync(ulong guildId, ulong userId, string name, string description, int amount)
    {
        using var conn = _factory.CreateConnection();
        var existing = await conn.QueryFirstOrDefaultAsync<int?>(
            "SELECT amount FROM inventories WHERE guild_id = @GuildId AND userid = @UserId AND name = @Name;",
            new { GuildId = (long)guildId, UserId = (long)userId, Name = name });

        if (existing is null)
        {
            await conn.ExecuteAsync(
                "INSERT INTO inventories (guild_id, userid, name, description, amount) VALUES (@GuildId, @UserId, @Name, @Description, @Amount);",
                new { GuildId = (long)guildId, UserId = (long)userId, Name = name, Description = description, Amount = amount });
        }
        else
        {
            await conn.ExecuteAsync(
                "UPDATE inventories SET amount = @NewAmount WHERE guild_id = @GuildId AND userid = @UserId AND name = @Name;",
                new { NewAmount = existing.Value + amount, GuildId = (long)guildId, UserId = (long)userId, Name = name });
        }
    }

    public async Task<(bool Success, string? Error, string? Description)> TransferItemAsync(ulong guildId, ulong fromUserId, ulong toUserId, string name, int amount)
    {
        if (amount < 1) return (false, "Нельзя передавать отрицательное количество предмета!", null);

        using var conn = _factory.CreateConnection();
        var item = await conn.QueryFirstOrDefaultAsync<InventoryItemRecord>(
            "SELECT guild_id AS GuildId, userid AS UserId, name AS Name, description AS Description, amount AS Amount FROM inventories WHERE guild_id = @GuildId AND userid = @UserId AND name = @Name;",
            new { GuildId = (long)guildId, UserId = (long)fromUserId, Name = name });

        if (item is null) return (false, $"У вас нет предмета с названием \"{name}\"!", null);
        if (item.Amount < amount) return (false, $"У вас недостаточно \"{name}\"!", null);

        if (item.Amount == amount)
        {
            await conn.ExecuteAsync(
                "DELETE FROM inventories WHERE guild_id = @GuildId AND userid = @UserId AND name = @Name;",
                new { GuildId = (long)guildId, UserId = (long)fromUserId, Name = name });
        }
        else
        {
            await conn.ExecuteAsync(
                "UPDATE inventories SET amount = amount - @Amount WHERE guild_id = @GuildId AND userid = @UserId AND name = @Name;",
                new { Amount = amount, GuildId = (long)guildId, UserId = (long)fromUserId, Name = name });
        }

        await AddItemAsync(guildId, toUserId, name, item.Description, amount);
        return (true, null, item.Description);
    }
}
