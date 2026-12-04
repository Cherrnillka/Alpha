using Discord.Interactions;

namespace AlphaBot.Modules.ServerSetup;

public sealed partial class ServerSetupModule
{
    [ModalInteraction("modal_setup:links")]
    public async Task OnLinksModalAsync(SetupLinksModal modal)
    {
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);

        if (!string.IsNullOrWhiteSpace(modal.Arrival)) cfg.Links.Arrival = modal.Arrival.Trim();
        if (!string.IsNullOrWhiteSpace(modal.Guide1)) cfg.Links.WelcomeGuide1 = modal.Guide1.Trim();
        if (!string.IsNullOrWhiteSpace(modal.Guide2)) cfg.Links.WelcomeGuide2 = modal.Guide2.Trim();
        if (!string.IsNullOrWhiteSpace(modal.TicketGuidelines)) cfg.Links.TicketGuidelines = modal.TicketGuidelines.Trim();

        await settings.SaveGuildConfigAsync(guildId, cfg);
        await RenderSetupTabAsync("style", isUpdate: true, notice: "✅ Справочные ссылки сервера обновлены!");
    }
}
