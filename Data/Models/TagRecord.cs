namespace AlphaBot.Data.Models;

public sealed class TagRecord
{
    public ulong GuildId { get; set; }
    public string Tag { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public ulong Author { get; set; }
}
