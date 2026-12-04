using Discord.Interactions;

namespace AlphaBot.Modules.PlayerHub;

public sealed partial class PlayerHubModule
{
    [ModalInteraction("modal_hub:main_char")]
    public async Task OnMainCharModalAsync(MainOrExitCharModal modal)
    {
        ulong guildId = Context.Guild.Id;
        string name = modal.CharName.Trim();
        await characterRepo.SetMainCharacterAsync(guildId, Context.User.Id, name);
        await RenderHubTabAsync("rp", Context.User.Id, isUpdate: true, notice: $"⭐ Основной активный персонаж изменён на **{name}**.");
    }
}
