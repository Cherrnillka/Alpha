namespace AlphaBot.Data.Models;

public sealed class NrpAccount
{
    public ulong GuildId { get; set; }
    public ulong UserId { get; set; }
    public double Money { get; set; }
    public int Series { get; set; }
    public string? Date { get; set; }
    public ulong? ClanRole { get; set; }
    public int Dover { get; set; } = 0;
    public int MaxChar { get; set; } = 1;
}
