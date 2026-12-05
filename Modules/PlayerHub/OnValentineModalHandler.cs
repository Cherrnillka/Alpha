using Discord;
using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.Modules.PlayerHub;

public sealed partial class PlayerHubModule
{
    [ModalInteraction("modal_hub:valentine")]
    public async Task OnValentineModalAsync(ValentineModal modal)
    {
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        ulong targetId = ParseDiscordId(modal.TargetId);
        if (targetId == 0)
        {
            await RenderHubTabAsync("social", Context.User.Id, isUpdate: true, notice: "❌ Укажите корректный ID получателя.");
            return;
        }

        var key = (guildId, Context.User.Id);
        var now = DateTimeOffset.UtcNow;
        if (ValentineCooldowns.TryGetValue(key, out var nextAllowed) && nextAllowed > now)
        {
            int rem = (int)Math.Ceiling((nextAllowed - now).TotalSeconds);
            await RenderHubTabAsync("social", Context.User.Id, isUpdate: true, notice: $"⏳ Следующую валентинку можно отправить через `{rem}` сек.");
            return;
        }

        ValentineCooldowns[key] = now.AddSeconds(300);
        if (cfg.Ids.ValentineChannel != 0 && Context.Guild.GetTextChannel(cfg.Ids.ValentineChannel) is SocketTextChannel valChan)
        {
            var container = new ContainerBuilder()
                .WithAccentColor(cfg.MainColor)
                .WithTextDisplay($"## 💌 Анонимная валентинка для <@{targetId}>")
                .WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                .WithTextDisplay(modal.Message.Trim());

            await valChan.SendMessageAsync(components: new ComponentBuilderV2().WithContainer(container).Build());
        }

        await RenderHubTabAsync("social", Context.User.Id, isUpdate: true, notice: $"💌 Ваша анонимная валентинка для <@{targetId}> доставлена!");
    }
}
