namespace AlphaBot.Data.Models;

public sealed class WarnRecord
{
    public ulong GuildId { get; set; }
    public int Id { get; set; }
    public ulong UserId { get; set; }
    public int Grade { get; set; }
    public string Reason { get; set; } = string.Empty;
}
