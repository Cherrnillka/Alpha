using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.Development;

public sealed class DevUserDossierModal : IModal
{
    public string Title => "Глобальное Досье Игрока";

    [InputLabel("Discord ID пользователя")]
    [ModalTextInput("user_id", TextInputStyle.Short, "Например: 1028041181478780948", maxLength: 30)]
    public string UserId { get; set; } = string.Empty;
}
