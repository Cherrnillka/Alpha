namespace AlphaBot.Data.Models;

public sealed class TicketRecord
{
    public ulong GuildId { get; set; }
    public int Id { get; set; }
    public ulong ChannelId { get; set; }
    public ulong CreatorId { get; set; }
    public ulong? ClaimedBy { get; set; }
    public ulong PanelMessageId { get; set; }
    public string Topic { get; set; } = string.Empty;
    public string Links { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public string Status { get; set; } = "Открыт";
    public long CreatedAt { get; set; }
    public ulong? ClosedBy { get; set; }
    public long? ClosedAt { get; set; }
    public string? Resolution { get; set; }
}
