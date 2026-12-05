using Dapper;

namespace AlphaBot.Data.Repositories;

/// <summary>
/// Репозиторий для хранения и загрузки индивидуальных настроек каждого Discord-сервера в таблице guild_settings.
/// </summary>
public sealed class GuildSettingsRepository
{
    private readonly SqliteConnectionFactory _factory;

    public GuildSettingsRepository(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<List<(ulong GuildId, string ConfigJson)>> GetAllGuildSettingsAsync()
    {
        using var conn = _factory.CreateConnection();
        var rows = await conn.QueryAsync<(long GuildId, string ConfigJson)>(
            "SELECT guild_id, config_json FROM guild_settings;");
        return rows.Select(r => ((ulong)r.GuildId, r.ConfigJson)).ToList();
    }

    public async Task<string?> GetGuildSettingsJsonAsync(ulong guildId)
    {
        using var conn = _factory.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<string>(
            "SELECT config_json FROM guild_settings WHERE guild_id = @GuildId;",
            new { GuildId = (long)guildId });
    }

    public async Task UpsertGuildSettingsAsync(ulong guildId, string configJson)
    {
        using var conn = _factory.CreateConnection();
        const string sql = @"
            INSERT INTO guild_settings (guild_id, config_json)
            VALUES (@GuildId, @ConfigJson)
            ON CONFLICT(guild_id) DO UPDATE SET config_json = @ConfigJson;";
        await conn.ExecuteAsync(sql, new { GuildId = (long)guildId, ConfigJson = configJson });
    }
}
