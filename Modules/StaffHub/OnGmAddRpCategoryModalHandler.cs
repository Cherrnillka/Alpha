using Discord.Interactions;

namespace AlphaBot.Modules.StaffHub;

public sealed partial class StaffHubModule
{
    [ModalInteraction("modal_staff:gm_cat")]
    public async Task OnGmAddRpCategoryModalAsync(GmAddRpCategoryModal modal)
    {
        ulong guildId = Context.Guild.Id;
        ulong catId = ParseDiscordId(modal.CategoryId);
        if (catId == 0)
        {
            await RenderStaffTabAsync("gm", isUpdate: true, notice: "❌ Некорректный ID категории.");
            return;
        }

        await rpRating.AddRpCategoryAsync(guildId, catId);
        await RenderStaffTabAsync("gm", isUpdate: true, notice: $"✅ Категория `{catId}` добавлена в список РП-локаций сервера!");
    }
}
