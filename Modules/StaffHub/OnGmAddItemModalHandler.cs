using Discord.Interactions;

namespace AlphaBot.Modules.StaffHub;

public sealed partial class StaffHubModule
{
    [ModalInteraction("modal_staff:gm_item")]
    public async Task OnGmAddItemModalAsync(GmAddItemModal modal)
    {
        ulong guildId = Context.Guild.Id;
        ulong targetId = ParseDiscordId(modal.UserId);
        if (targetId == 0 || !int.TryParse(modal.Amount, out int amount))
        {
            await RenderStaffTabAsync("gm", isUpdate: true, notice: "❌ Проверьте ID игрока и количество.");
            return;
        }

        await inventoryRepo.AddItemAsync(guildId, targetId, modal.ItemName.Trim(), modal.ItemDesc.Trim(), amount);
        var target = Context.Guild.GetUser(targetId);
        if (target is not null)
            await logs.LogAddItemAsync(guildId, Context.User, target, modal.ItemName.Trim(), modal.ItemDesc.Trim(), amount);

        await RenderStaffTabAsync("gm", isUpdate: true, notice: $"🎁 Игроку <@{targetId}> выдано **{modal.ItemName.Trim()}** (`x{amount}`).");
    }
}
