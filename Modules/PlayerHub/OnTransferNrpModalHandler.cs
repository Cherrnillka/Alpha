using Discord.Interactions;

namespace AlphaBot.Modules.PlayerHub;

public sealed partial class PlayerHubModule
{
    [ModalInteraction("modal_hub:transfer_nrp")]
    public async Task OnTransferNrpModalAsync(TransferNrpModal modal)
    {
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        ulong targetId = ParseDiscordId(modal.TargetUser);

        if (targetId == 0 || targetId == Context.User.Id || !double.TryParse(modal.Amount.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double amount) || amount <= 0)
        {
            await RenderHubTabAsync("economy", Context.User.Id, isUpdate: true, notice: "❌ Проверьте корректность ID получателя и суммы перевода.");
            return;
        }

        bool ok = await nrpRepo.TransferMoneyAsync(guildId, Context.User.Id, targetId, amount);
        if (!ok)
        {
            await RenderHubTabAsync("economy", Context.User.Id, isUpdate: true, notice: $"❌ На вашем балансе недостаточно {cfg.Emoji.Coin}!");
            return;
        }

        await RenderHubTabAsync("economy", Context.User.Id, isUpdate: true, notice: $"✅ Вы успешно перевели **{amount}** {cfg.Emoji.Coin} пользователю <@{targetId}>!");
    }
}
