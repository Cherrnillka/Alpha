using System.Collections.Concurrent;
using System.Text;
using System.Text.RegularExpressions;
using AlphaBot.Configuration;
using AlphaBot.Data.Repositories;
using AlphaBot.Services;
using Discord;
using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.Modules.PlayerHub;

[RequireContext(ContextType.Guild)]
public sealed partial class PlayerHubModule(
    NrpRepository nrpRepo,
    CharacterRepository characterRepo,
    ClanRepository clanRepo,
    RpEconomyRepository economyRepo,
    InventoryRepository inventoryRepo,
    RpProgressRepository progressRepo,
    AchievementRepository achivRepo,
    TagRepository tagRepo,
    ModerationRepository modRepo,
    SettingsManager settings,
    LoggingService logs) : InteractionModuleBase<SocketInteractionContext>
{
    private static readonly ConcurrentDictionary<(ulong GuildId, ulong UserId), DateTimeOffset> ValentineCooldowns = new();
    private static readonly Random Rng = Random.Shared;

    private static ulong ParseDiscordId(string raw)
    {
        string digits = new(raw.Where(char.IsDigit).ToArray());
        return ulong.TryParse(digits, out ulong id) ? id : 0;
    }

    private async Task ApplyMenuResponseAsync(MessageComponent components, bool isUpdate)
    {
        if (Context.Interaction.HasResponded)
        {
            await ModifyOriginalResponseAsync(msg =>
            {
                msg.Components = components;
                msg.Embed = null;
            });
        }
        else if (isUpdate && Context.Interaction is SocketMessageComponent comp)
        {
            await comp.UpdateAsync(msg =>
            {
                msg.Components = components;
                msg.Embed = null;
            });
        }
        else if (isUpdate && Context.Interaction is SocketModal modal && modal.Message is not null)
        {
            await modal.UpdateAsync(msg =>
            {
                msg.Components = components;
                msg.Embed = null;
            });
        }
        else
        {
            await RespondAsync(components: components, ephemeral: true);
        }
    }

    private Task DeferMenuUpdateAsync() => DeferAsync(ephemeral: true);

    [SlashCommand("меню", "Открывает ваш единый интерактивный кабинет (Экономика, РП, Инвентарь, Игры, Достижения).")]
    public async Task OpenPlayerHubAsync([Summary("участник", "Просмотр профиля другого игрока")] SocketGuildUser? user = null)
    {
        ulong targetId = user?.Id ?? Context.User.Id;
        await RenderHubTabAsync("economy", targetId, isUpdate: false);
    }

    [ComponentInteraction("hub_tab:*:*")]
    public async Task SwitchTabAsync(string tab, ulong targetId)
    {
        await RenderHubTabAsync(tab, targetId, isUpdate: true);
    }

    [ComponentInteraction("hub_select:*")]
    public async Task SelectTabAsync(ulong targetId, string[] selected)
    {
        string tab = selected.FirstOrDefault() ?? "economy";
        await RenderHubTabAsync(tab, targetId, isUpdate: true);
    }

    private async Task RenderHubTabAsync(string tab, ulong targetId, bool isUpdate, string? notice = null)
    {
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        var color = cfg.GetColorForUser(targetId);
        string coin = cfg.Emoji.Coin;
        var targetUser = Context.Guild.GetUser(targetId);
        string displayName = targetUser?.Mention ?? $"<@{targetId}>";

        var container = new ContainerBuilder().WithAccentColor(color);
        if (!string.IsNullOrWhiteSpace(notice))
        {
            container.WithTextDisplay($"> 🔔 **{notice}**")
                     .WithSeparator(SeparatorSpacingSize.Small, isDivider: true);
        }

        if (tab == "economy")
        {
            var acc = await nrpRepo.GetAccountAsync(guildId, targetId);
            var rating = await nrpRepo.GetTopRatingAsync(guildId, limit: 5);
            int rank = await nrpRepo.GetUserRankAsync(guildId, acc.Money);
            string premBadge = cfg.IsPremium(targetId) ? " • 🔓 **PREMIUM**" : string.Empty;

            var topLines = rating.Select((r, idx) =>
                $"`#{idx + 1}` <@{r.UserId}> — **{Math.Round(r.Money, 2)}** {coin}");

            container.WithTextDisplay(
                $"## 💰 НРП Кошелёк и Игры — {displayName}{premBadge}\n" +
                $"• **Баланс:** `{Math.Round(acc.Money, 2)}` {coin}\n" +
                $"• **Серия активности:** `{acc.Series}` дн. 🔥\n" +
                $"• **Место в рейтинге сервера:** `#{(rank > 0 ? rank : 1)}`\n\n" +
                $"### 🏆 Топ-5 богачей сервера:\n" +
                (topLines.Any() ? string.Join("\n", topLines) : "- Пока пусто"));

            container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                .WithActionRow([
                    new ButtonBuilder("Перевести монеты", "hub_act:transfer_nrp", ButtonStyle.Success, emote: new Emoji("💸")),
                    new ButtonBuilder("Крутить Слоты", "hub_act:slots", ButtonStyle.Primary, emote: new Emoji("🎰")),
                    new ButtonBuilder("Поджечь баланс (200)", "hub_act:fire", ButtonStyle.Danger, emote: new Emoji("🔥")),
                    new ButtonBuilder("Снять РП-блок (200)", "hub_act:unblock", ButtonStyle.Secondary, emote: new Emoji("🔓"))
                ]);
        }
        else if (tab == "rp")
        {
            var chars = await characterRepo.GetUserCharactersAsync(guildId, targetId);
            string? mainChar = await characterRepo.GetMainCharacterAsync(guildId, targetId);
            var acc = await nrpRepo.GetAccountAsync(guildId, targetId);
            long symbols = await progressRepo.GetUserRpSymbolsAsync(guildId, targetId);
            var (likes, dislikes) = await progressRepo.GetUserRpLikesAsync(guildId, targetId);
            double hours = Math.Round(symbols * 0.01 / 60.0, 1);

            int clanBonus = 0;
            if (acc.ClanRole.HasValue)
            {
                var clan = await clanRepo.GetByRoleAsync(guildId, acc.ClanRole.Value);
                clanBonus = clan?.MaxChar ?? 0;
            }
            int maxSlots = Math.Max(1, acc.MaxChar) + clanBonus;

            string charList = chars.Count > 0
                ? string.Join("\n", chars.Select((c, i) => $"`{i + 1}.` **{c.Name}** из *{c.Au}* (<#{c.Channel}>)"))
                : "- Нет зарегистрированных персонажей";

            container.WithTextDisplay(
                $"## 🎭 Ролевой Профиль — {displayName}\n" +
                $"• **Активный персонаж:** `{mainChar ?? "Не выбран"}`\n" +
                $"• **Слоты персонажей:** `{chars.Count} / {maxSlots}` (Статус доверенного: `{((acc.Dover == 1 || (cfg.Roles.RpTrusted != 0 && targetUser?.Roles.Any(r => r.Id == cfg.Roles.RpTrusted) == true)) ? "✅ Да — одобрение своей анкеты через /стафф" : "❌ Нет — проверка Анкетологами")}`)\n" +
                $"• **Статистика постов:** `{symbols}` симв. (~`{hours}` ч.) • 👍 `{likes}` / 👎 `{dislikes}`\n\n" +
                $"### 📜 Список персонажей:\n{charList}");

            container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                .WithActionRow([
                    new ButtonBuilder("Сменить основного", "hub_act:main_char", ButtonStyle.Primary, emote: new Emoji("⭐")),
                    new ButtonBuilder("Снять персонажа", "hub_act:exit_char", ButtonStyle.Danger, emote: new Emoji("🚪"))
                ]);
        }
        else if (tab == "inventory")
        {
            var balances = await economyRepo.GetBalancesAsync(guildId, targetId);
            var items = await inventoryRepo.GetInventoryAsync(guildId, targetId);

            string walletText = balances.Count > 0
                ? string.Join("\n", balances.Select(b => $"• **{b.Money}** `{b.Currency}`"))
                : "• Валюта отсутствует";

            string itemsText = items.Count > 0
                ? string.Join("\n", items.Take(10).Select(i => $"• **{i.Name}** (`x{i.Amount}`) — *{i.Description}*"))
                : "• Инвентарь пуст";

            container.WithTextDisplay(
                $"## 🎒 Инвентарь и РП-Кошелёк — {displayName}\n" +
                $"### 🪙 РП-Валюты:\n{walletText}\n\n" +
                $"### 📦 Предметы (показано {Math.Min(10, items.Count)} из {items.Count}):\n{itemsText}");

            container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                .WithActionRow([
                    new ButtonBuilder("Передать РП-валюту", "hub_act:give_rp_curr", ButtonStyle.Success, emote: new Emoji("🪙")),
                    new ButtonBuilder("Передать предмет", "hub_act:give_rp_item", ButtonStyle.Primary, emote: new Emoji("🎁"))
                ]);
        }
        else if (tab == "social")
        {
            var userAchivs = await achivRepo.GetUserAchievementsAsync(guildId, targetId);
            var allAchivs = await achivRepo.GetAllAsync(guildId);
            var warns = await modRepo.GetUserWarnsAsync(guildId, targetId);
            int totalWarnPoints = warns.Sum(w => w.Grade);

            string achivText = userAchivs.Count > 0
                ? string.Join("\n", userAchivs.Take(8).Select(a => $"• {a.Emoji} **{a.Name}** — *{a.Descr}*"))
                : "• Пока нет полученных достижений";

            container.WithTextDisplay(
                $"## 🏆 Достижения, Варны и Фан — {displayName}\n" +
                $"• **Открыто достижений:** `{userAchivs.Count} / {allAchivs.Count}`\n" +
                $"• **Баллы предупреждений (варнов):** `{totalWarnPoints} / 3`\n\n" +
                $"### 🎖️ Ваши достижения:\n{achivText}");

            container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                .WithActionRow([
                    new ButtonBuilder("Отправить Валентинку 💌", "hub_act:valentine", ButtonStyle.Primary, emote: new Emoji("💌")),
                    new ButtonBuilder("Создать / Удалить Тег", "hub_act:tag", ButtonStyle.Secondary, emote: new Emoji("🏷️")),
                    new ButtonBuilder("Весь сборник достижений", "hub_act:all_achivs", ButtonStyle.Secondary, emote: new Emoji("📚"))
                ]);
        }

        var tabSelect = new SelectMenuBuilder()
            .WithCustomId($"hub_select:{targetId}")
            .WithPlaceholder("📂 Переключить вкладку личного кабинета...")
            .AddOption("НРП Кошелёк и Мини-игры", "economy", "Баланс, топ богачей, слоты, поджог", new Emoji("💰"), isDefault: tab == "economy")
            .AddOption("Персонажи и Ролевой Профиль", "rp", "Анкеты, слоты, РП-опыт и лайки", new Emoji("🎭"), isDefault: tab == "rp")
            .AddOption("Инвентарь и РП-Валюта", "inventory", "Предметы и переводы внутри РП", new Emoji("🎒"), isDefault: tab == "inventory")
            .AddOption("Достижения, Теги и Валентинки", "social", "Награды, варны, теги и анонимные письма", new Emoji("🏆"), isDefault: tab == "social");

        container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
            .WithActionRow([tabSelect]);

        var components = new ComponentBuilderV2().WithContainer(container).Build();
        await ApplyMenuResponseAsync(components, isUpdate);
    }

    [ComponentInteraction("hub_act:*")]
    public async Task HandleHubActionButtonAsync(string action)
    {
        switch (action)
        {
            case "transfer_nrp":
                await RespondWithModalAsync<TransferNrpModal>("modal_hub:transfer_nrp");
                break;
            case "slots":
                await RespondWithModalAsync<SlotGameModal>("modal_hub:slots");
                break;
            case "fire":
                await RespondWithModalAsync<FireBalanceModal>("modal_hub:fire");
                break;
            case "unblock":
                await HandleUnblockSelfAsync();
                break;
            case "main_char":
                await RespondWithModalAsync<MainOrExitCharModal>("modal_hub:main_char");
                break;
            case "exit_char":
                await RespondWithModalAsync<MainOrExitCharModal>("modal_hub:exit_char");
                break;
            case "give_rp_curr":
                await RespondWithModalAsync<TransferRpCurrencyModal>("modal_hub:give_rp_curr");
                break;
            case "give_rp_item":
                await RespondWithModalAsync<TransferRpItemModal>("modal_hub:give_rp_item");
                break;
            case "valentine":
                await RespondWithModalAsync<ValentineModal>("modal_hub:valentine");
                break;
            case "tag":
                await RespondWithModalAsync<TagManageModal>("modal_hub:tag");
                break;
            case "all_achivs":
                await ShowAllAchievementsCompendiumAsync();
                break;
        }
    }

    private async Task HandleUnblockSelfAsync()
    {
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        var member = (SocketGuildUser)Context.User;
        var role = Context.Guild.GetRole(cfg.Roles.RpBlock);

        if (role is null || !member.Roles.Any(r => r.Id == role.Id))
        {
            await RenderHubTabAsync("economy", Context.User.Id, isUpdate: true, notice: "У вас нет роли «Заблокирован»!");
            return;
        }

        var acc = await nrpRepo.GetAccountAsync(guildId, Context.User.Id);
        if (acc.Money < 200.0)
        {
            await RenderHubTabAsync("economy", Context.User.Id, isUpdate: true, notice: $"Недостаточно средств (нужно 200 {cfg.Emoji.Coin}).");
            return;
        }

        await nrpRepo.SetBalanceAsync(guildId, Context.User.Id, acc.Money - 200.0);
        await modRepo.RemoveBlockedUserAsync(guildId, Context.User.Id);
        await member.RemoveRoleAsync(role);
        await RenderHubTabAsync("economy", Context.User.Id, isUpdate: true, notice: "Роль «Заблокирован» успешно снята за 200 монет!");
    }

    private async Task ShowAllAchievementsCompendiumAsync()
    {
        ulong guildId = Context.Guild.Id;
        var all = await achivRepo.GetAllAsync(guildId);
        string text = all.Count > 0
            ? string.Join("\n", all.Select(a => $"• `ID {a.Id}` {a.Emoji} **{a.Name}** — *{a.Descr}*"))
            : "На этом сервере пока не создано ни одного достижения.";

        await RenderHubTabAsync("social", Context.User.Id, isUpdate: true, notice: $"Сборник достижений сервера ({all.Count} шт.):\n{text}");
    }
}
