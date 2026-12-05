namespace AlphaBot.Data.Models;

public sealed class InventoryItemRecord
{
    public ulong GuildId { get; set; }
    public ulong UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Amount { get; set; }
}
