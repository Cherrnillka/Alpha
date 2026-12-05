namespace AlphaBot.Data.Models;

public sealed class ClanRecord
{
    public int Id { get; set; }
    public ulong GuildId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Level { get; set; }
    public ulong Owner { get; set; }
    public ulong Role { get; set; }
    public uint Color { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Party { get; set; } = string.Empty;
    public int MaxChar { get; set; }
}
