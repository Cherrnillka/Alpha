namespace AlphaBot.Data.Models;

public sealed class AchievementRecord
{
    public ulong GuildId { get; set; }
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Emoji { get; set; } = string.Empty;
    public string Descr { get; set; } = string.Empty;
}
