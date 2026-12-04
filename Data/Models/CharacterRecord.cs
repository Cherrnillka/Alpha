namespace AlphaBot.Data.Models;

public sealed class CharacterRecord
{
    public ulong GuildId { get; set; }
    public ulong UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Au { get; set; } = string.Empty;
    public ulong Channel { get; set; }
    public ulong Anketolog { get; set; }
}
