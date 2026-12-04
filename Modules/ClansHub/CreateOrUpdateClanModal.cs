using Discord;
using Discord.Interactions;

namespace AlphaBot.Modules.ClansHub;

public sealed class CreateOrUpdateClanModal : IModal
{
    public string Title => "Настройки Клана";

    [InputLabel("Название клана")]
    [ModalTextInput("clan_name", TextInputStyle.Short, "Например: Стражи Руин", maxLength: 60)]
    public string ClanName { get; set; } = string.Empty;

    [InputLabel("Описание клана")]
    [ModalTextInput("clan_desc", TextInputStyle.Paragraph, "Лор, правила или девиз вашего клана", maxLength: 800)]
    public string ClanDescription { get; set; } = string.Empty;

    [InputLabel("Цвет роли (HEX или число, напр. FFAA00)")]
    [ModalTextInput("clan_color", TextInputStyle.Short, "Например: AF69EF", maxLength: 12)]
    public string ClanColor { get; set; } = "AF69EF";
}
