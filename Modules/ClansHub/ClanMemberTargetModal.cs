using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.ClansHub;

public sealed class ClanMemberTargetModal : IModal
{
    public string Title => "Участник Клана";

    [InputLabel("ID или @упоминание участника")]
    [ModalTextInput("user_id", TextInputStyle.Short, "Discord ID игрока", maxLength: 30)]
    public string UserId { get; set; } = string.Empty;
}
