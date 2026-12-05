using Discord.Interactions;

namespace AlphaBot.Modules.PlayerHub;

public sealed partial class PlayerHubModule
{
    [ModalInteraction("modal_hub:give_rp_item")]
    public async Task OnGiveRpItemModalAsync(TransferRpItemModal modal)
    {
        ulong guildId = Context.Guild.Id;
        ulong targetId = ParseDiscordId(modal.TargetId);
        if (targetId == 0 || !int.TryParse(modal.Amount, out int amount) || amount < 1)
        {
            await RenderHubTabAsync("inventory", Context.User.Id, isUpdate: true, notice: "❌ Проверьте ID получателя и количество предметов.");
            return;
        }

        var target = Context.Guild.GetUser(targetId);
        if (target is null)
        {
            await RenderHubTabAsync("inventory", Context.User.Id, isUpdate: true, notice: "❌ Получатель не найден на сервере.");
            return;
        }

        var (ok, err, desc) = await inventoryRepo.TransferItemAsync(guildId, Context.User.Id, targetId, modal.ItemName.Trim(), amount);
        if (!ok)
        {
            await RenderHubTabAsync("inventory", Context.User.Id, isUpdate: true, notice: $"❌ {err}");
            return;
        }

        await logs.LogGiveItemAsync(guildId, Context.User, target, modal.ItemName.Trim(), amount);
        await RenderHubTabAsync("inventory", Context.User.Id, isUpdate: true, notice: $"🎁 Вы передали предмет **{modal.ItemName.Trim()}** (`x{amount}`) игроку {target.Mention}!");
    }
}
