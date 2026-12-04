namespace AlphaBot.Data.Models;

public sealed class RpLikesRecord
{
    public ulong GuildId { get; set; }
    public ulong UserId { get; set; }
    public int Likes { get; set; }
    public int Dislikes { get; set; }
}
