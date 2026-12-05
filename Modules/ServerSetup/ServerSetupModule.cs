using System.Collections.Concurrent;
using System.Globalization;
using AlphaBot.Configuration;
using AlphaBot.Services;
using Discord;
using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.Modules.ServerSetup;

[RequireContext(ContextType.Guild)]
[RequireUserPermission(GuildPermission.Administrator)]
public sealed partial class ServerSetupModule(
    SettingsManager settings,
    TicketService ticketService,
    ForumApplicationService forumAppService) : InteractionModuleBase<SocketInteractionContext>
{
    private static readonly ConcurrentDictionary<(ulong GuildId, ulong UserId), string> SelectedChannelSlot = new();
    private static readonly ConcurrentDictionary<(ulong GuildId, ulong UserId), string> SelectedRoleSlot = new();

    private static uint? TryParseColor(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        string clean = raw.Trim().TrimStart('#');
        if (uint.TryParse(clean, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint hex) && hex <= 0xFFFFFF)
            return hex;
        if (uint.TryParse(clean, out uint dec) && dec <= 0xFFFFFF)
            return dec;
        return null;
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

    [SlashCommand("настройки", "Визуальный центр настройки каналов, ролей, цветов и тикетов сервера (Components V2).")]
    public async Task OpenSetupHubAsync() => await RenderSetupTabAsync("channels", isUpdate: false);

    [ComponentInteraction("setup_tab:*")]
    public async Task SwitchSetupTabAsync(string tab) => await RenderSetupTabAsync(tab, isUpdate: true);

    private async Task RenderSetupTabAsync(string tab, bool isUpdate, string? notice = null)
    {
        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        var key = (guildId, Context.User.Id);

        static string FmtChan(ulong id) => id == 0 ? "`не задан`" : $"<#{id}>";
        static string FmtRole(ulong id) => id == 0 ? "`не задана`" : $"<@&{id}>";

        var container = new ContainerBuilder().WithAccentColor(cfg.MainColor);
        if (!string.IsNullOrWhiteSpace(notice))
        {
            container.WithTextDisplay($"> 🔔 **{notice}**")
                     .WithSeparator(SeparatorSpacingSize.Small, isDivider: true);
        }

        if (tab == "channels")
        {
            string activeSlot = SelectedChannelSlot.GetOrAdd(key, "General");

            container.WithTextDisplay(
                $"## ⚙️ Настройка Каналов Сервера: {Context.Guild.Name}\n" +
                $"• **Основной чат (`General`):** {FmtChan(cfg.Channels.General)}\n" +
                $"• **РП Общий (`RpGeneral`):** {FmtChan(cfg.Channels.RpGeneral)}\n" +
                $"• **Форум анкет (`RpProfile`):** {FmtChan(cfg.Channels.RpProfile)}\n" +
                $"• **Реестр персонажей (`RegisteredCharacter`):** {FmtChan(cfg.Channels.RegisteredCharacter)}\n" +
                $"• **Панель тикетов (`MasterTickets`):** {FmtChan(cfg.Channels.MasterTickets)}\n" +
                $"• **Логи (Мод / РП / Персонажи):** {FmtChan(cfg.Channels.ModerationLogs)} / {FmtChan(cfg.Channels.RpLogs)} / {FmtChan(cfg.Channels.CharacterLogs)}\n" +
                $"• **Валентинки / Статистика стаффа:** {FmtChan(cfg.Ids.ValentineChannel)} / {FmtChan(cfg.Ids.StaffStatisticsChannel)}\n" +
                $"• **Ключевые слова (Словарь / Игра):** {FmtChan(cfg.Ids.KeywordSourceChannel)} / {FmtChan(cfg.Ids.KeywordGameChannel)}\n\n" +
                $"👉 **Шаг 1:** Выберите назначение канала (`сейчас выбрано: {activeSlot}`).\n" +
                "👉 **Шаг 2:** Укажите сам текстовый канал или форум во втором списке ниже.");

            var slotSelect = new SelectMenuBuilder()
                .WithCustomId("setup_chan_slot")
                .WithPlaceholder("1️⃣ Выберите назначение канала...")
                .AddOption("Основной чат (General)", "General", isDefault: activeSlot == "General")
                .AddOption("РП Общий (RpGeneral)", "RpGeneral", isDefault: activeSlot == "RpGeneral")
                .AddOption("Форум анкет (RpProfile)", "RpProfile", isDefault: activeSlot == "RpProfile")
                .AddOption("Реестр принятых персонажей (RegisteredCharacter)", "RegisteredCharacter", isDefault: activeSlot == "RegisteredCharacter")
                .AddOption("Панель тикетов Мастеров (MasterTickets)", "MasterTickets", isDefault: activeSlot == "MasterTickets")
                .AddOption("Логи модерации (ModerationLogs)", "ModerationLogs", isDefault: activeSlot == "ModerationLogs")
                .AddOption("Логи РП экономики (RpLogs)", "RpLogs", isDefault: activeSlot == "RpLogs")
                .AddOption("Логи персонажей (CharacterLogs)", "CharacterLogs", isDefault: activeSlot == "CharacterLogs")
                .AddOption("Канал валентинок (ValentineChannel)", "ValentineChannel", isDefault: activeSlot == "ValentineChannel")
                .AddOption("Статистика анкетологов (StaffStatisticsChannel)", "StaffStatisticsChannel", isDefault: activeSlot == "StaffStatisticsChannel")
                .AddOption("Словарь ключевых слов (KeywordSourceChannel)", "KeywordSourceChannel", isDefault: activeSlot == "KeywordSourceChannel")
                .AddOption("Игра в ключевые слова (KeywordGameChannel)", "KeywordGameChannel", isDefault: activeSlot == "KeywordGameChannel")
                .AddOption("Тревога снятия РП-блока (BlockAlertChannel)", "BlockAlertChannel", isDefault: activeSlot == "BlockAlertChannel");

            var nativeChannelPicker = new SelectMenuBuilder()
                .WithCustomId("setup_chan_pick")
                .WithType(ComponentType.ChannelSelect)
                .WithChannelTypes(ChannelType.Text, ChannelType.Forum)
                .WithPlaceholder($"2️⃣ Выберите канал или форум для [{activeSlot}]...");

            container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                .WithActionRow([slotSelect])
                .WithActionRow([nativeChannelPicker]);
        }
        else if (tab == "roles")
        {
            string activeRoleSlot = SelectedRoleSlot.GetOrAdd(key, "Staff");

            container.WithTextDisplay(
                $"## 🛡️ Настройка Ролей Сервера: {Context.Guild.Name}\n" +
                $"• **Персонал (`Staff`):** {FmtRole(cfg.Roles.Staff)}\n" +
                $"• **Модератор / Хелпер:** {FmtRole(cfg.Roles.Moderator)} / {FmtRole(cfg.Roles.Helper)}\n" +
                $"• **Анкетолог / Гейм-Мастер:** {FmtRole(cfg.Roles.Anketolog)} / {FmtRole(cfg.Roles.Master)}\n" +
                $"• **Ролевик / На проверке:** {FmtRole(cfg.Roles.Roleplayer)} / {FmtRole(cfg.Roles.OnCheking)}\n" +
                $"• **РП-Блок / Иммунитет к блоку:** {FmtRole(cfg.Roles.RpBlock)} / {FmtRole(cfg.Roles.AntiRpBlock)}\n" +
                $"• **Доверенный в тикетах (`RpTrusted`):** {FmtRole(cfg.Roles.RpTrusted)}\n" +
                $"• **Спонсор 1 / Спонсор Премиум:** {FmtRole(cfg.Roles.SponsorAssistant)} / {FmtRole(cfg.Roles.SponsorRightHand)}\n" +
                $"• **Доп. слоты персонажей (2-й / 3-й):** {FmtRole(cfg.Ids.SecondSlotRole)} / {FmtRole(cfg.Ids.ThirdSlotRole)}\n\n" +
                $"👉 **Шаг 1:** Выберите назначение роли (`сейчас выбрано: {activeRoleSlot}`).\n" +
                "👉 **Шаг 2:** Укажите роль сервера во втором списке ниже.");

            var roleSlotSelect = new SelectMenuBuilder()
                .WithCustomId("setup_role_slot")
                .WithPlaceholder("1️⃣ Выберите назначение роли...")
                .AddOption("Персонал (Staff)", "Staff", isDefault: activeRoleSlot == "Staff")
                .AddOption("Модератор (Moderator)", "Moderator", isDefault: activeRoleSlot == "Moderator")
                .AddOption("Хелпер (Helper)", "Helper", isDefault: activeRoleSlot == "Helper")
                .AddOption("Анкетолог (Anketolog)", "Anketolog", isDefault: activeRoleSlot == "Anketolog")
                .AddOption("Гейм-Мастер (Master)", "Master", isDefault: activeRoleSlot == "Master")
                .AddOption("Ролевик (Roleplayer)", "Roleplayer", isDefault: activeRoleSlot == "Roleplayer")
                .AddOption("На проверке анкеты (OnCheking)", "OnCheking", isDefault: activeRoleSlot == "OnCheking")
                .AddOption("РП Блокировка (RpBlock)", "RpBlock", isDefault: activeRoleSlot == "RpBlock")
                .AddOption("Иммунитет к РП-блоку (AntiRpBlock)", "AntiRpBlock", isDefault: activeRoleSlot == "AntiRpBlock")
                .AddOption("Доверенный в тикетах (RpTrusted)", "RpTrusted", isDefault: activeRoleSlot == "RpTrusted")
                .AddOption("Спонсор 1 (SponsorAssistant)", "SponsorAssistant", isDefault: activeRoleSlot == "SponsorAssistant")
                .AddOption("Спонсор Премиум (SponsorRightHand)", "SponsorRightHand", isDefault: activeRoleSlot == "SponsorRightHand")
                .AddOption("Второй слот персонажа (SecondSlotRole)", "SecondSlotRole", isDefault: activeRoleSlot == "SecondSlotRole")
                .AddOption("Третий слот персонажа (ThirdSlotRole)", "ThirdSlotRole", isDefault: activeRoleSlot == "ThirdSlotRole");

            var nativeRolePicker = new SelectMenuBuilder()
                .WithCustomId("setup_role_pick")
                .WithType(ComponentType.RoleSelect)
                .WithPlaceholder($"2️⃣ Выберите роль сервера для [{activeRoleSlot}]...");

            container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                .WithActionRow([roleSlotSelect])
                .WithActionRow([nativeRolePicker]);
        }
        else if (tab == "style")
        {
            container.WithTextDisplay(
                $"## 🎨 Оформление, Ссылки и Панель Тикетов\n" +
                $"• **Основной цвет:** `#{cfg.MainColorRaw:X6}` | **Премиум цвет:** `#{cfg.PremiumColorRaw:X6}`\n" +
                $"• **Эмодзи валюты:** {cfg.Emoji.Coin} | **Премиум-участников:** `{cfg.PremiumUsers.Count}`\n" +
                $"• **ID Категории тикетов Мастеров:** `{cfg.Categories.MasterTickets}`\n" +
                $"• **Канал панели тикетов:** {FmtChan(cfg.Channels.MasterTickets)}\n" +
                $"• **Заголовок панели тикетов:** `{cfg.TicketPanel.PanelTitle}`\n" +
                $"• **Кнопка панели тикетов:** `{cfg.TicketPanel.ButtonEmoji} {cfg.TicketPanel.ButtonLabel}`\n" +
                $"• **Ссылки приветствия / правил тикетов:** `{(string.IsNullOrWhiteSpace(cfg.Links.Arrival) ? "не заданы" : "настроены")}`")
                .WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
                .WithActionRow([
                    new ButtonBuilder("Цвета, Эмодзи и Категория", "setup_act:colors", ButtonStyle.Primary, emote: new Emoji("🎨")),
                    new ButtonBuilder("Текст Панели Тикетов", "setup_act:ticket_panel", ButtonStyle.Primary, emote: new Emoji("📝")),
                    new ButtonBuilder("Настроить Ссылки", "setup_act:links", ButtonStyle.Secondary, emote: new Emoji("🔗")),
                    new ButtonBuilder("Пинги Стаффа", "setup_act:pings", ButtonStyle.Secondary, emote: new Emoji("📡")),
                    new ButtonBuilder("Опубликовать Панель Тикетов", "setup_act:pub_tickets", ButtonStyle.Success, emote: new Emoji("📩"))
                ]);
        }

        container.WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
            .WithActionRow([
                new ButtonBuilder("1. Каналы", "setup_tab:channels", tab == "channels" ? ButtonStyle.Primary : ButtonStyle.Secondary, emote: new Emoji("📺")),
                new ButtonBuilder("2. Роли", "setup_tab:roles", tab == "roles" ? ButtonStyle.Primary : ButtonStyle.Secondary, emote: new Emoji("🛡️")),
                new ButtonBuilder("3. Оформление и Тикеты", "setup_tab:style", tab == "style" ? ButtonStyle.Primary : ButtonStyle.Secondary, emote: new Emoji("🎨"))
            ]);

        var components = new ComponentBuilderV2().WithContainer(container).Build();
        await ApplyMenuResponseAsync(components, isUpdate);
    }

    [ComponentInteraction("setup_chan_slot")]
    public async Task OnChannelSlotSelectedAsync(string[] selected)
    {
        string slot = selected.FirstOrDefault() ?? "General";
        SelectedChannelSlot[(Context.Guild.Id, Context.User.Id)] = slot;
        await RenderSetupTabAsync("channels", isUpdate: true, notice: $"Выбрано назначение канала: {slot}. Теперь укажите канал во втором списке.");
    }

    [ComponentInteraction("setup_chan_pick")]
    public async Task OnNativeChannelPickedAsync(string[] selectedIds)
    {
        if (!ulong.TryParse(selectedIds.FirstOrDefault(), out ulong channelId))
            return;

        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        string slot = SelectedChannelSlot.GetOrAdd((guildId, Context.User.Id), "General");

        switch (slot)
        {
            case "General": cfg.Channels.General = channelId; break;
            case "RpGeneral": cfg.Channels.RpGeneral = channelId; break;
            case "RpProfile": cfg.Channels.RpProfile = channelId; break;
            case "RegisteredCharacter": cfg.Channels.RegisteredCharacter = channelId; break;
            case "MasterTickets": cfg.Channels.MasterTickets = channelId; break;
            case "ModerationLogs": cfg.Channels.ModerationLogs = channelId; break;
            case "RpLogs": cfg.Channels.RpLogs = channelId; break;
            case "CharacterLogs": cfg.Channels.CharacterLogs = channelId; break;
            case "ValentineChannel": cfg.Ids.ValentineChannel = channelId; break;
            case "StaffStatisticsChannel": cfg.Ids.StaffStatisticsChannel = channelId; break;
            case "KeywordSourceChannel": cfg.Ids.KeywordSourceChannel = channelId; break;
            case "KeywordGameChannel": cfg.Ids.KeywordGameChannel = channelId; break;
            case "BlockAlertChannel": cfg.Ids.BlockAlertChannel = channelId; break;
        }

        await settings.SaveGuildConfigAsync(guildId, cfg);

        string extraInfo = string.Empty;
        if (slot == "RpProfile" && Context.Guild.GetForumChannel(channelId) is SocketForumChannel forumChan)
        {
            await DeferMenuUpdateAsync();
            await forumAppService.EnsureForumStatusTagsAsync(forumChan);
            extraInfo = " Теги «На проверке», «Принято» и «Отклонено» автоматически синхронизированы!";
        }

        await RenderSetupTabAsync("channels", isUpdate: true, notice: $"Канал [{slot}] успешно привязан к <#{channelId}>!{extraInfo}");
    }

    [ComponentInteraction("setup_role_slot")]
    public async Task OnRoleSlotSelectedAsync(string[] selected)
    {
        string slot = selected.FirstOrDefault() ?? "Staff";
        SelectedRoleSlot[(Context.Guild.Id, Context.User.Id)] = slot;
        await RenderSetupTabAsync("roles", isUpdate: true, notice: $"Выбрано назначение роли: {slot}. Теперь выберите роль во втором списке.");
    }

    [ComponentInteraction("setup_role_pick")]
    public async Task OnNativeRolePickedAsync(string[] selectedIds)
    {
        if (!ulong.TryParse(selectedIds.FirstOrDefault(), out ulong roleId))
            return;

        ulong guildId = Context.Guild.Id;
        var cfg = settings.GetGuildConfig(guildId);
        string slot = SelectedRoleSlot.GetOrAdd((guildId, Context.User.Id), "Staff");

        switch (slot)
        {
            case "Staff": cfg.Roles.Staff = roleId; break;
            case "Moderator": cfg.Roles.Moderator = roleId; break;
            case "Helper": cfg.Roles.Helper = roleId; break;
            case "Anketolog": cfg.Roles.Anketolog = roleId; break;
            case "Master": cfg.Roles.Master = roleId; break;
            case "Roleplayer": cfg.Roles.Roleplayer = roleId; break;
            case "OnCheking": cfg.Roles.OnCheking = roleId; break;
            case "RpBlock": cfg.Roles.RpBlock = roleId; break;
            case "AntiRpBlock": cfg.Roles.AntiRpBlock = roleId; break;
            case "RpTrusted": cfg.Roles.RpTrusted = roleId; break;
            case "SponsorAssistant": cfg.Roles.SponsorAssistant = roleId; break;
            case "SponsorRightHand": cfg.Roles.SponsorRightHand = roleId; break;
            case "SecondSlotRole": cfg.Ids.SecondSlotRole = roleId; break;
            case "ThirdSlotRole": cfg.Ids.ThirdSlotRole = roleId; break;
        }

        await settings.SaveGuildConfigAsync(guildId, cfg);
        await RenderSetupTabAsync("roles", isUpdate: true, notice: $"Роль [{slot}] успешно привязана к <@&{roleId}>!");
    }

    [ComponentInteraction("setup_act:*")]
    public async Task OnSetupActionButtonAsync(string action)
    {
        switch (action)
        {
            case "colors":
                await RespondWithModalAsync<SetupColorsAndTicketCatModal>("modal_setup:colors");
                break;
            case "ticket_panel":
                await RespondWithModalAsync<SetupTicketPanelModal>("modal_setup:ticket_panel");
                break;
            case "links":
                await RespondWithModalAsync<SetupLinksModal>("modal_setup:links");
                break;
            case "pings":
                await RespondWithModalAsync<SetupStaffPingModal>("modal_setup:pings");
                break;
            case "pub_tickets":
            {
                ulong guildId = Context.Guild.Id;
                var cfg = settings.GetGuildConfig(guildId);
                if (cfg.Channels.MasterTickets == 0)
                {
                    await RenderSetupTabAsync("style", isUpdate: true, notice: "Сначала привяжите канал тикетов (MasterTickets) во вкладке «1. Каналы»!");
                    return;
                }
                await DeferMenuUpdateAsync();
                await ticketService.LoadGuildTicketPanelAsync(guildId);
                await RenderSetupTabAsync("style", isUpdate: true, notice: $"Панель вызова Мастера успешно опубликована в <#{cfg.Channels.MasterTickets}>!");
                break;
            }
        }
    }
}
