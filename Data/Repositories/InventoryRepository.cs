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
        const string sql = @"
            INSERT INTO inventories (guild_id, userid, name, description, amount)
            VALUES (@GuildId, @UserId, @Name, @Description, @Amount)
            ON CONFLICT(guild_id, userid, name)
            DO UPDATE SET amount = inventories.amount + @Amount;";
        await conn.ExecuteAsync(sql, new { GuildId = (long)guildId, UserId = (long)userId, Name = name, Description = description, Amount = amount });
    }

    public async Task<(bool Success, string? Error, string? Description)> TransferItemAsync(ulong guildId, ulong fromUserId, ulong toUserId, string name, int amount)
    {
        if (amount < 1) return (false, "Нельзя передавать отрицательное количество предмета!", null);

        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        var item = await conn.QueryFirstOrDefaultAsync<InventoryItemRecord>(
            "SELECT guild_id AS GuildId, userid AS UserId, name AS Name, description AS Description, amount AS Amount FROM inventories WHERE guild_id = @GuildId AND userid = @UserId AND name = @Name;",
            new { GuildId = (long)guildId, UserId = (long)fromUserId, Name = name }, tx);

        if (item is null)
        {
            await tx.RollbackAsync();
            return (false, $"У вас нет предмета с названием \"{name}\"!", null);
        }
        if (item.Amount < amount)
        {
            await tx.RollbackAsync();
            return (false, $"У вас недостаточно \"{name}\"!", null);
        }

        if (item.Amount == amount)
        {
            await conn.ExecuteAsync(
                "DELETE FROM inventories WHERE guild_id = @GuildId AND userid = @UserId AND name = @Name;",
                new { GuildId = (long)guildId, UserId = (long)fromUserId, Name = name }, tx);
        }
        else
        {
            await conn.ExecuteAsync(
                "UPDATE inventories SET amount = amount - @Amount WHERE guild_id = @GuildId AND userid = @UserId AND name = @Name;",
                new { Amount = amount, GuildId = (long)guildId, UserId = (long)fromUserId, Name = name }, tx);
        }

        await conn.ExecuteAsync(@"
            INSERT INTO inventories (guild_id, userid, name, description, amount)
            VALUES (@GuildId, @UserId, @Name, @Description, @Amount)
            ON CONFLICT(guild_id, userid, name)
            DO UPDATE SET amount = inventories.amount + @Amount;",
            new { GuildId = (long)guildId, UserId = (long)toUserId, Name = name, Description = item.Description, Amount = amount }, tx);

        await tx.CommitAsync();
        return (true, null, item.Description);
    }
}
