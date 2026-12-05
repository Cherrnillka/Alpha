using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.Modules.PlayerHub;

public sealed partial class PlayerHubModule
{
    [ModalInteraction("modal_hub:tag")]
    public async Task OnTagModalAsync(TagManageModal modal)
    {
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        string cleanTag = modal.TagName.Trim().TrimStart('.').ToLowerInvariant();
        string val = modal.TagValue.Trim();

        var existing = await tagRepo.GetAsync(guildId, cleanTag);

        if (string.IsNullOrWhiteSpace(val))
        {
            if (existing is null)
            {
                await RenderHubTabAsync("social", Context.User.Id, isUpdate: true, notice: $"❌ Тега `.{cleanTag}` не существует.");
                return;
            }

            bool isAdmin = ((SocketGuildUser)Context.User).GuildPermissions.Administrator;
            if (existing.Author != Context.User.Id && Context.User.Id != cfg.Ids.TagModeratorUser && !isAdmin)
            {
                await RenderHubTabAsync("social", Context.User.Id, isUpdate: true, notice: "❌ Вы не являетесь автором этого тега!");
                return;
            }

            await tagRepo.DeleteAsync(guildId, cleanTag);
            await RenderHubTabAsync("social", Context.User.Id, isUpdate: true, notice: $"🗑️ Тег `.{cleanTag}` удалён.");
            return;
        }

        if (existing is not null)
        {
            await RenderHubTabAsync("social", Context.User.Id, isUpdate: true, notice: $"❌ Тег `.{cleanTag}` уже занят пользователем <@{existing.Author}>.");
            return;
        }

        if (cleanTag.Length > 12 && !cfg.IsPremium(Context.User.Id))
        {
            await RenderHubTabAsync("social", Context.User.Id, isUpdate: true, notice: "❌ Длина тега без Premium не может превышать 12 символов.");
            return;
        }

        await tagRepo.CreateAsync(guildId, cleanTag, val, Context.User.Id);
        await RenderHubTabAsync("social", Context.User.Id, isUpdate: true, notice: $"✅ Тег `.{cleanTag}` успешно создан!");
    }
}
