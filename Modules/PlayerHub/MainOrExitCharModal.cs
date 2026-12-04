using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.PlayerHub;

public sealed class MainOrExitCharModal : IModal
{
    public string Title => "Управление персонажем";

    [InputLabel("Имя вашего персонажа")]
    [ModalTextInput("char_name", TextInputStyle.Short, "Точное имя персонажа", maxLength: 60)]
    public string CharName { get; set; } = string.Empty;
}
