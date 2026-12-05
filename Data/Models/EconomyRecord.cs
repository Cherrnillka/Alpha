namespace AlphaBot.Data.Models;

public sealed class EconomyRecord
{
    public ulong GuildId { get; set; }
    public ulong UserId { get; set; }
    public int Money { get; set; }
    public string Currency { get; set; } = string.Empty;
}
