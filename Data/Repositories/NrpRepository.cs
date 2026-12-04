using AlphaBot.Data.Models;
using Dapper;

namespace AlphaBot.Data.Repositories;

public sealed class NrpRepository
{
    private readonly SqliteConnectionFactory _factory;

    public NrpRepository(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task EnsureAccountAsync(ulong guildId, ulong userId)
    {
        using var conn = _factory.CreateConnection();
        const string sql = @"
            INSERT INTO nrp (guild_id, userid, money, series, dover, max_char)
            SELECT @GuildId, @UserId, 0.0, 0, 0, 1
            WHERE NOT EXISTS (SELECT 1 FROM nrp WHERE guild_id = @GuildId AND userid = @UserId);";
        await conn.ExecuteAsync(sql, new { GuildId = (long)guildId, UserId = (long)userId });
    }

    public async Task<NrpAccount> GetAccountAsync(ulong guildId, ulong userId)
    {
        await EnsureAccountAsync(guildId, userId);
        using var conn = _factory.CreateConnection();
        const string sql = @"
            SELECT guild_id AS GuildId, userid AS UserId, money AS Money, series AS Series, date AS Date,
                   clan_role AS ClanRole, COALESCE(dover, 0) AS Dover, COALESCE(max_char, 1) AS MaxChar
            FROM nrp WHERE guild_id = @GuildId AND userid = @UserId;";
        return await conn.QueryFirstAsync<NrpAccount>(sql, new { GuildId = (long)guildId, UserId = (long)userId });
    }

    public async Task SetBalanceAsync(ulong guildId, ulong userId, double balance)
    {
        await EnsureAccountAsync(guildId, userId);
        using var conn = _factory.CreateConnection();
        const string sql = "UPDATE nrp SET money = @Balance WHERE guild_id = @GuildId AND userid = @UserId;";
        await conn.ExecuteAsync(sql, new { Balance = balance, GuildId = (long)guildId, UserId = (long)userId });
    }

    public async Task SetEveryoneBalanceAsync(ulong guildId, double balance)
    {
        using var conn = _factory.CreateConnection();
        const string sql = "UPDATE nrp SET money = @Balance WHERE guild_id = @GuildId;";
        await conn.ExecuteAsync(sql, new { Balance = balance, GuildId = (long)guildId });
    }

    public async Task UpdateMoneyAndStreakAsync(ulong guildId, ulong userId, double newMoney, int series, string dateStr)
    {
        await EnsureAccountAsync(guildId, userId);
        using var conn = _factory.CreateConnection();
        const string sql = @"
            UPDATE nrp
            SET money = @Money, series = @Series, date = @DateStr
            WHERE guild_id = @GuildId AND userid = @UserId;";
        await conn.ExecuteAsync(sql, new
        {
            Money = newMoney,
            Series = series,
            DateStr = dateStr,
            GuildId = (long)guildId,
            UserId = (long)userId
        });
    }

    public async Task ResetActiveStreaksDateOnStartupAsync(string todayDate)
    {
        using var conn = _factory.CreateConnection();
        const string sql = @"
            UPDATE nrp
            SET date = @Today
            WHERE userid != 0 AND (date IS NOT NULL OR series != 0);";
        await conn.ExecuteAsync(sql, new { Today = todayDate });
    }

    public async Task<bool> TransferMoneyAsync(ulong guildId, ulong fromUserId, ulong toUserId, double amount)
    {
        await EnsureAccountAsync(guildId, fromUserId);
        await EnsureAccountAsync(guildId, toUserId);

        using var conn = _factory.CreateConnection();
        await conn.OpenAsync();
        using var tx = await conn.BeginTransactionAsync();

        double senderBalance = await conn.QueryFirstOrDefaultAsync<double>(
            "SELECT money FROM nrp WHERE guild_id = @GuildId AND userid = @UserId;",
            new { GuildId = (long)guildId, UserId = (long)fromUserId }, tx);

        if (senderBalance < amount)
        {
            await tx.RollbackAsync();
            return false;
        }

        await conn.ExecuteAsync(
            "UPDATE nrp SET money = money - @Amount WHERE guild_id = @GuildId AND userid = @UserId;",
            new { Amount = amount, GuildId = (long)guildId, UserId = (long)fromUserId }, tx);

        await conn.ExecuteAsync(
            "UPDATE nrp SET money = money + @Amount WHERE guild_id = @GuildId AND userid = @UserId;",
            new { Amount = amount, GuildId = (long)guildId, UserId = (long)toUserId }, tx);

        await tx.CommitAsync();
        return true;
    }

    public async Task<List<(ulong UserId, double Money)>> GetTopRatingAsync(ulong guildId)
    {
        using var conn = _factory.CreateConnection();
        const string sql = "SELECT userid, money FROM nrp WHERE guild_id = @GuildId ORDER BY money DESC;";
        var rows = await conn.QueryAsync<(long UserId, double Money)>(sql, new { GuildId = (long)guildId });
        return rows.Select(r => ((ulong)r.UserId, r.Money)).ToList();
    }

    public async Task UpdateMaxCharSlotsAsync(ulong guildId, ulong userId, int deltaSlots)
    {
        await EnsureAccountAsync(guildId, userId);
        using var conn = _factory.CreateConnection();
        const string sql = "UPDATE nrp SET max_char = COALESCE(max_char, 1) + @Delta WHERE guild_id = @GuildId AND userid = @UserId;";
        await conn.ExecuteAsync(sql, new { Delta = deltaSlots, GuildId = (long)guildId, UserId = (long)userId });
    }

    public async Task SetTrustAsync(ulong guildId, ulong userId, bool trusted)
    {
        await EnsureAccountAsync(guildId, userId);
        using var conn = _factory.CreateConnection();
        const string sql = "UPDATE nrp SET dover = @Dover WHERE guild_id = @GuildId AND userid = @UserId;";
        await conn.ExecuteAsync(sql, new { Dover = trusted ? 1 : 0, GuildId = (long)guildId, UserId = (long)userId });
    }

    public async Task<List<ulong>> GetTrustedUsersAsync(ulong guildId)
    {
        using var conn = _factory.CreateConnection();
        const string sql = "SELECT userid FROM nrp WHERE guild_id = @GuildId AND dover = 1;";
        var rows = await conn.QueryAsync<long>(sql, new { GuildId = (long)guildId });
        return rows.Select(id => (ulong)id).ToList();
    }
}
