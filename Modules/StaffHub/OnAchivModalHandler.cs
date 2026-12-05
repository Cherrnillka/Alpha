using Discord.Interactions;

namespace AlphaBot.Modules.StaffHub;

public sealed partial class StaffHubModule
{
    [ModalInteraction("modal_staff:achiv")]
    public async Task OnAchivModalAsync(CreateOrGrantAchivModal modal)
    {
        ulong guildId = Context.Guild.Id;
        if (!int.TryParse(modal.AchivId.Trim(), out int id))
        {
            await RenderStaffTabAsync("gm", isUpdate: true, notice: "❌ Укажите числовой ID достижения.");
            return;
        }

        ulong targetId = ParseDiscordId(modal.UserId);
        string rawName = modal.NameAndEmoji.Trim();

        if (targetId != 0)
        {
            var achiv = await achivRepo.GetByIdAsync(guildId, id);
            if (achiv is null)
            {
                await RenderStaffTabAsync("gm", isUpdate: true, notice: $"❌ Достижение с ID `{id}` не существует.");
                return;
            }

            if (rawName.Equals("забрать", StringComparison.OrdinalIgnoreCase))
            {
                bool revoked = await achivRepo.RevokeAsync(guildId, targetId, id);
                await RenderStaffTabAsync("gm", isUpdate: true, notice: revoked
                    ? $"🗑️ Достижение **{achiv.Emoji} {achiv.Name}** изъято у <@{targetId}>."
                    : $"ℹ️ У <@{targetId}> не было этого достижения.");
            }
            else
            {
                bool granted = await achivRepo.GrantAsync(guildId, targetId, id);
                await RenderStaffTabAsync("gm", isUpdate: true, notice: granted
                    ? $"🏆 Достижение **{achiv.Emoji} {achiv.Name}** выдано <@{targetId}>!"
                    : $"ℹ️ Это достижение уже есть у <@{targetId}>.");
            }
            return;
        }

        var parts = rawName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        string emoji = parts.Length > 1 ? parts[0] : "🏆";
        string title = parts.Length > 1 ? parts[1] : rawName;

        await achivRepo.CreateAsync(guildId, id, title, emoji, modal.Description.Trim());
        await RenderStaffTabAsync("gm", isUpdate: true, notice: $"✅ Создано достижение **#{id} {emoji} {title}**!");
    }
}
