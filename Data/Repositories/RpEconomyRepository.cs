using AlphaBot.Data.Models;
using Dapper;

namespace AlphaBot.Data.Repositories;

public sealed class RpEconomyRepository
{
    private readonly SqliteConnectionFactory _factory;

    public RpEconomyRepository(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<List<EconomyRecord>> GetBalancesAsync(ulong guildId, ulong userId)
    {
        using var conn = _factory.CreateConnection();
        const string sql = "SELECT guild_id AS GuildId, userid AS UserId, money AS Money, currency AS Currency FROM economy WHERE guild_id = @GuildId AND userid = @UserId;";
        var rows = await conn.QueryAsync<EconomyRecord>(sql, new { GuildId = (long)guildId, UserId = (long)userId });
        return rows.ToList();
    }

    public async Task ModifyCurrencyAsync(ulong guildId, ulong userId, int deltaAmount, string currency)
    {
        if (deltaAmount == 0) return;

        using var conn = _factory.CreateConnection();
        const string sql = @"
            INSERT INTO economy (guild_id, userid, money, currency)
            VALUES (@GuildId, @UserId, @Delta, @Currency)
            ON CONFLICT(guild_id, userid, currency)
            DO UPDATE SET money = economy.money + @Delta;

            DELETE FROM economy
            WHERE guild_id = @GuildId AND userid = @UserId AND currency = @Currency AND money = 0;";
        await conn.ExecuteAsync(sql, new { GuildId = (long)guildId, UserId = (long)userId, Delta = deltaAmount, Currency = currency });
    }

    public async Task<(bool Success, string? ErrorMessage)> TransferCurrencyAsync(ulong guildId, ulong fromUserId, ulong toUserId, int amount, string currency)
    {
        if (amount <= 0) return (false, "Нельзя передавать отрицательное количество валюты!");

        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        var senderMoney = await conn.QueryFirstOrDefaultAsync<int?>(
            "SELECT money FROM economy WHERE guild_id = @GuildId AND userid = @UserId AND currency = @Currency;",
            new { GuildId = (long)guildId, UserId = (long)fromUserId, Currency = currency }, tx);

        if (senderMoney is null)
        {
            await tx.RollbackAsync();
            return (false, $"У вас нет {currency}!");
        }
        if (senderMoney.Value < amount)
        {
            await tx.RollbackAsync();
            return (false, $"У вас недостаточно {currency}!");
        }

        if (senderMoney.Value == amount)
        {
            await conn.ExecuteAsync(
                "DELETE FROM economy WHERE guild_id = @GuildId AND userid = @UserId AND currency = @Currency;",
                new { GuildId = (long)guildId, UserId = (long)fromUserId, Currency = currency }, tx);
        }
        else
        {
            await conn.ExecuteAsync(
                "UPDATE economy SET money = money - @Amount WHERE guild_id = @GuildId AND userid = @UserId AND currency = @Currency;",
                new { Amount = amount, GuildId = (long)guildId, UserId = (long)fromUserId, Currency = currency }, tx);
        }

        await conn.ExecuteAsync(@"
            INSERT INTO economy (guild_id, userid, money, currency)
            VALUES (@GuildId, @UserId, @Amount, @Currency)
            ON CONFLICT(guild_id, userid, currency)
            DO UPDATE SET money = economy.money + @Amount;",
            new { GuildId = (long)guildId, UserId = (long)toUserId, Amount = amount, Currency = currency }, tx);

        await tx.CommitAsync();
        return (true, null);
    }
}
