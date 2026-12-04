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
        using var conn = _factory.CreateConnection();
        var current = await conn.QueryFirstOrDefaultAsync<int?>(
            "SELECT money FROM economy WHERE guild_id = @GuildId AND userid = @UserId AND currency = @Currency;",
            new { GuildId = (long)guildId, UserId = (long)userId, Currency = currency });

        if (current is null)
        {
            if (deltaAmount != 0)
            {
                await conn.ExecuteAsync(
                    "INSERT INTO economy (guild_id, userid, money, currency) VALUES (@GuildId, @UserId, @Money, @Currency);",
                    new { GuildId = (long)guildId, UserId = (long)userId, Money = deltaAmount, Currency = currency });
            }
        }
        else if (current.Value + deltaAmount == 0)
        {
            await conn.ExecuteAsync(
                "DELETE FROM economy WHERE guild_id = @GuildId AND userid = @UserId AND currency = @Currency;",
                new { GuildId = (long)guildId, UserId = (long)userId, Currency = currency });
        }
        else
        {
            await conn.ExecuteAsync(
                "UPDATE economy SET money = @NewMoney WHERE guild_id = @GuildId AND userid = @UserId AND currency = @Currency;",
                new { NewMoney = current.Value + deltaAmount, GuildId = (long)guildId, UserId = (long)userId, Currency = currency });
        }
    }

    public async Task<(bool Success, string? ErrorMessage)> TransferCurrencyAsync(ulong guildId, ulong fromUserId, ulong toUserId, int amount, string currency)
    {
        if (amount <= 0) return (false, "Нельзя передавать отрицательное количество валюты!");

        using var conn = _factory.CreateConnection();
        var senderMoney = await conn.QueryFirstOrDefaultAsync<int?>(
            "SELECT money FROM economy WHERE guild_id = @GuildId AND userid = @UserId AND currency = @Currency;",
            new { GuildId = (long)guildId, UserId = (long)fromUserId, Currency = currency });

        if (senderMoney is null) return (false, $"У вас нет {currency}!");
        if (senderMoney.Value < amount) return (false, $"У вас недостаточно {currency}!");

        await ModifyCurrencyAsync(guildId, fromUserId, -amount, currency);
        await ModifyCurrencyAsync(guildId, toUserId, amount, currency);
        return (true, null);
    }
}
