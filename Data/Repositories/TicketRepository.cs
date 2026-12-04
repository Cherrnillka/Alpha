using AlphaBot.Data.Models;
using Dapper;

namespace AlphaBot.Data.Repositories;

public sealed class TicketRepository(SqliteConnectionFactory factory)
{
    private const string SelectColumns = @"
        guild_id AS GuildId,
        id AS Id,
        channel_id AS ChannelId,
        creator_id AS CreatorId,
        claimed_by AS ClaimedBy,
        panel_message_id AS PanelMessageId,
        topic AS Topic,
        links AS Links,
        details AS Details,
        status AS Status,
        created_at AS CreatedAt,
        closed_by AS ClosedBy,
        closed_at AS ClosedAt,
        resolution AS Resolution";

    public async Task<int> GetNextTicketIdAsync(ulong guildId)
    {
        using var conn = factory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(
            "SELECT COALESCE(MAX(id), 0) + 1 FROM tickets WHERE guild_id = @GuildId;",
            new { GuildId = (long)guildId });
    }

    public async Task CreateAsync(TicketRecord record)
    {
        using var conn = factory.CreateConnection();
        const string sql = @"
            INSERT INTO tickets
            (guild_id, id, channel_id, creator_id, claimed_by, panel_message_id, topic, links, details, status, created_at)
            VALUES
            (@GuildId, @Id, @ChannelId, @CreatorId, @ClaimedBy, @PanelMessageId, @Topic, @Links, @Details, @Status, @CreatedAt);";

        await conn.ExecuteAsync(sql, new
        {
            GuildId = (long)record.GuildId,
            record.Id,
            ChannelId = (long)record.ChannelId,
            CreatorId = (long)record.CreatorId,
            ClaimedBy = record.ClaimedBy.HasValue ? (long?)record.ClaimedBy.Value : null,
            PanelMessageId = (long)record.PanelMessageId,
            record.Topic,
            record.Links,
            record.Details,
            record.Status,
            record.CreatedAt
        });
    }

    public async Task<TicketRecord?> GetByChannelAsync(ulong guildId, ulong channelId)
    {
        using var conn = factory.CreateConnection();
        string sql = $"SELECT {SelectColumns} FROM tickets WHERE guild_id = @GuildId AND channel_id = @ChannelId ORDER BY id DESC LIMIT 1;";
        return await conn.QueryFirstOrDefaultAsync<TicketRecord>(sql, new { GuildId = (long)guildId, ChannelId = (long)channelId });
    }

    public async Task<TicketRecord?> GetByIdAsync(ulong guildId, int id)
    {
        using var conn = factory.CreateConnection();
        string sql = $"SELECT {SelectColumns} FROM tickets WHERE guild_id = @GuildId AND id = @Id;";
        return await conn.QueryFirstOrDefaultAsync<TicketRecord>(sql, new { GuildId = (long)guildId, Id = id });
    }

    public async Task<TicketRecord?> GetUserActiveTicketAsync(ulong guildId, ulong userId)
    {
        using var conn = factory.CreateConnection();
        string sql = $"SELECT {SelectColumns} FROM tickets WHERE guild_id = @GuildId AND creator_id = @UserId AND closed_at IS NULL ORDER BY id DESC LIMIT 1;";
        return await conn.QueryFirstOrDefaultAsync<TicketRecord>(sql, new { GuildId = (long)guildId, UserId = (long)userId });
    }

    public async Task<List<TicketRecord>> GetActiveTicketsAsync(ulong guildId)
    {
        using var conn = factory.CreateConnection();
        string sql = $"SELECT {SelectColumns} FROM tickets WHERE guild_id = @GuildId AND closed_at IS NULL ORDER BY id DESC;";
        var rows = await conn.QueryAsync<TicketRecord>(sql, new { GuildId = (long)guildId });
        return rows.ToList();
    }

    public async Task UpdatePanelMessageIdAsync(ulong guildId, int id, ulong panelMessageId)
    {
        using var conn = factory.CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE tickets SET panel_message_id = @MsgId WHERE guild_id = @GuildId AND id = @Id;",
            new { MsgId = (long)panelMessageId, GuildId = (long)guildId, Id = id });
    }

    public async Task UpdateRequestContentAsync(ulong guildId, int id, string topic, string links, string details)
    {
        using var conn = factory.CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE tickets SET topic = @Topic, links = @Links, details = @Details WHERE guild_id = @GuildId AND id = @Id;",
            new { Topic = topic, Links = links, Details = details, GuildId = (long)guildId, Id = id });
    }

    public async Task SetClaimedByAsync(ulong guildId, int id, ulong? claimedBy, string status)
    {
        using var conn = factory.CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE tickets SET claimed_by = @ClaimedBy, status = @Status WHERE guild_id = @GuildId AND id = @Id;",
            new
            {
                ClaimedBy = claimedBy.HasValue ? (long?)claimedBy.Value : null,
                Status = status,
                GuildId = (long)guildId,
                Id = id
            });
    }

    public async Task UpdateStatusAsync(ulong guildId, int id, string status)
    {
        using var conn = factory.CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE tickets SET status = @Status WHERE guild_id = @GuildId AND id = @Id;",
            new { Status = status, GuildId = (long)guildId, Id = id });
    }

    public async Task CloseTicketAsync(ulong guildId, int id, ulong closedBy, long closedAt, string resolution)
    {
        using var conn = factory.CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE tickets SET status = 'Закрыт', closed_by = @ClosedBy, closed_at = @ClosedAt, resolution = @Resolution WHERE guild_id = @GuildId AND id = @Id;",
            new
            {
                ClosedBy = (long)closedBy,
                ClosedAt = closedAt,
                Resolution = resolution,
                GuildId = (long)guildId,
                Id = id
            });
    }
}
