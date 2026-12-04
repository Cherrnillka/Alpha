using Discord.Interactions;

namespace AlphaBot.Modules.ServerSetup;

public sealed partial class ServerSetupModule
{
    [ModalInteraction("modal_setup:colors")]
    public async Task OnColorsModalAsync(SetupColorsAndTicketCatModal modal)
    {
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);

        if (TryParseColor(modal.MainColor) is uint mCol) cfg.MainColorRaw = mCol;
        if (TryParseColor(modal.PremiumColor) is uint pCol) cfg.PremiumColorRaw = pCol;
        if (!string.IsNullOrWhiteSpace(modal.CoinEmoji)) cfg.Emoji.Coin = modal.CoinEmoji.Trim();
        if (ulong.TryParse(modal.TicketCategoryId.Trim(), out ulong catId)) cfg.Categories.MasterTickets = catId;

        await settings.SaveGuildConfigAsync(guildId, cfg);
        await RenderSetupTabAsync("style", isUpdate: true, notice: "✅ Цвета, эмодзи и категория тикетов сохранены!");
    }
}
