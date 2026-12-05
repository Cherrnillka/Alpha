using AlphaBot.Data.Models;
using Dapper;

namespace AlphaBot.Data.Repositories;

public sealed class StaffRepository
{
    private readonly SqliteConnectionFactory _factory;

    public StaffRepository(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task RegisterAsync(StaffRecord record)
    {
        using var conn = _factory.CreateConnection();
        const string sql = @"
            INSERT OR REPLACE INTO staff
            (guild_id, userid, name, age, description, competence, vocation, exp, status, schedule, admin)
            VALUES (@GuildId, @UserId, @Name, @Age, @Description, @Competence, @Vocation, @Exp, @Status, @Schedule, @Admin);";
        await conn.ExecuteAsync(sql, new
        {
            GuildId = (long)record.GuildId,
            UserId = (long)record.UserId,
            record.Name,
            record.Age,
            record.Description,
            record.Competence,
            Vocation = (long)record.Vocation,
            record.Exp,
            record.Status,
            record.Schedule,
            Admin = (long)record.Admin
        });
    }

    public async Task<StaffRecord?> GetAsync(ulong guildId, ulong userId)
    {
        using var conn = _factory.CreateConnection();
        const string sql = @"
            SELECT guild_id AS GuildId, userid AS UserId, name AS Name, age AS Age, description AS Description,
                   competence AS Competence, vocation AS Vocation, exp AS Exp,
                   status AS Status, schedule AS Schedule, admin AS Admin
            FROM staff WHERE guild_id = @GuildId AND userid = @UserId;";
        return await conn.QueryFirstOrDefaultAsync<StaffRecord>(sql, new { GuildId = (long)guildId, UserId = (long)userId });
    }

    public async Task<string?> UpdateStatusAsync(ulong guildId, ulong userId, string newStatus)
    {
        var staff = await GetAsync(guildId, userId);
        if (staff is null) return null;

        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE staff SET status = @Status WHERE guild_id = @GuildId AND userid = @UserId;",
            new { Status = newStatus, GuildId = (long)guildId, UserId = (long)userId });
        return staff.Status;
    }

    public async Task<List<StaffRecord>> GetAllAsync(ulong guildId, ulong? roleFilter = null)
    {
        using var conn = _factory.CreateConnection();
        if (roleFilter is null)
        {
            var rows = await conn.QueryAsync<StaffRecord>(
                "SELECT guild_id AS GuildId, userid AS UserId, name AS Name, age AS Age, description AS Description, competence AS Competence, vocation AS Vocation, exp AS Exp, status AS Status, schedule AS Schedule, admin AS Admin FROM staff WHERE guild_id = @GuildId;",
                new { GuildId = (long)guildId });
            return rows.ToList();
        }
        else
        {
            var rows = await conn.QueryAsync<StaffRecord>(
                "SELECT guild_id AS GuildId, userid AS UserId, name AS Name, age AS Age, description AS Description, competence AS Competence, vocation AS Vocation, exp AS Exp, status AS Status, schedule AS Schedule, admin AS Admin FROM staff WHERE guild_id = @GuildId AND vocation = @Vocation;",
                new { GuildId = (long)guildId, Vocation = (long)roleFilter.Value });
            return rows.ToList();
        }
    }

    public async Task<bool> DeleteAsync(ulong guildId, ulong userId)
    {
        using var conn = _factory.CreateConnection();
        int rows = await conn.ExecuteAsync("DELETE FROM staff WHERE guild_id = @GuildId AND userid = @UserId;",
            new { GuildId = (long)guildId, UserId = (long)userId });
        return rows > 0;
    }
}
