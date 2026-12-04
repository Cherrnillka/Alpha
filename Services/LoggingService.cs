using System.Text;
using AlphaBot.Configuration;
using AlphaBot.Data.Models;
using Discord;
using Discord.WebSocket;

namespace AlphaBot.Services;

public sealed class LoggingService
{
    private readonly DiscordSocketClient _client;
    private readonly SettingsManager _settings;

    public LoggingService(DiscordSocketClient client, SettingsManager settings)
    {
        _client = client;
        _settings = settings;
    }

    private SocketTextChannel? GetChannel(ulong channelId)
    {
        if (channelId == 0) return null;
        return _client.GetChannel(channelId) as SocketTextChannel;
    }

    private static MessageComponent BuildLogComponent(Color color, string title, string body)
    {
        var container = new ContainerBuilder()
            .WithAccentColor(color)
            .WithTextDisplay($"## {title}")
            .WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
            .WithTextDisplay(body);

        return new ComponentBuilderV2().WithContainer(container).Build();
    }

    public async Task LogWarnAsync(ulong guildId, IUser staff, IUser target, int grade, string reason)
    {
        var cfg = _settings.GetGuildConfig(guildId);
        var channel = GetChannel(cfg.Channels.ModerationLogs);
        if (channel is not null)
        {
            var comp = BuildLogComponent(
                new Color(0xFEE75C),
                "⚠️ Выдано предупреждение (Warn)",
                $"• **Модератор:** {staff.Mention}\n• **Пользователь:** {target.Mention}\n• **Баллы:** `{grade}`\n• **Причина:** {reason}");
            await channel.SendMessageAsync(components: comp);
        }
    }

    public async Task LogDeleteWarnAsync(ulong guildId, IUser staff, IUser target, int grade, string reason)
    {
        var cfg = _settings.GetGuildConfig(guildId);
        var channel = GetChannel(cfg.Channels.ModerationLogs);
        if (channel is not null)
        {
            var comp = BuildLogComponent(
                new Color(0x57F287),
                "🗑️ Снято предупреждение (Delete Warn)",
                $"• **Модератор:** {staff.Mention}\n• **Пользователь:** {target.Mention}\n• **Баллы:** `{grade}`\n• **Причина:** {reason}");
            await channel.SendMessageAsync(components: comp);
        }
    }

    public async Task LogMuteAsync(ulong guildId, IUser staff, IUser target, int minutes, string reason)
    {
        var cfg = _settings.GetGuildConfig(guildId);
        var channel = GetChannel(cfg.Channels.ModerationLogs);
        if (channel is not null)
        {
            var comp = BuildLogComponent(
                new Color(0xEB459E),
                "🔇 Выдан мут (Mute)",
                $"• **Модератор:** {staff.Mention}\n• **Пользователь:** {target.Mention}\n• **Длительность:** `{minutes}` мин.\n• **Причина:** {reason}");
            await channel.SendMessageAsync(components: comp);
        }
    }

    public async Task LogBanAsync(ulong guildId, IUser target)
    {
        var cfg = _settings.GetGuildConfig(guildId);
        var channel = GetChannel(cfg.Channels.ModerationLogs);
        if (channel is not null)
        {
            var comp = BuildLogComponent(
                new Color(0xED4245),
                "🔨 Блокировка пользователя (Ban)",
                $"• **Пользователь:** {target.Mention} (`{target.Id}`)");
            await channel.SendMessageAsync(components: comp);
        }
    }

    public async Task LogAddCurrencyAsync(ulong guildId, IUser staff, IUser target, int amount, string currency)
    {
        var cfg = _settings.GetGuildConfig(guildId);
        var channel = GetChannel(cfg.Channels.RpLogs);
        if (channel is not null)
        {
            var comp = BuildLogComponent(
                cfg.MainColor,
                "🪙 Изменение РП-валюты (Add Currency)",
                $"• **Гейм-Мастер:** {staff.Mention}\n• **Игрок:** {target.Mention}\n• **Валюта:** `{currency}`\n• **Сумма:** `{amount}`");
            await channel.SendMessageAsync(components: comp);
        }
    }

    public async Task LogGiveCurrencyAsync(ulong guildId, IUser sender, IUser target, int amount, string currency)
    {
        var cfg = _settings.GetGuildConfig(guildId);
        var channel = GetChannel(cfg.Channels.RpLogs);
        if (channel is not null)
        {
            var comp = BuildLogComponent(
                cfg.MainColor,
                "💸 Перевод РП-валюты (Give Currency)",
                $"• **Отправитель:** {sender.Mention} ➡️ **Получатель:** {target.Mention}\n• **Валюта:** `{currency}`\n• **Сумма:** `{amount}`");
            await channel.SendMessageAsync(components: comp);
        }
    }

    public async Task LogAddItemAsync(ulong guildId, IUser staff, IUser target, string name, string desc, int amount)
    {
        var cfg = _settings.GetGuildConfig(guildId);
        var channel = GetChannel(cfg.Channels.RpLogs);
        if (channel is not null)
        {
            var comp = BuildLogComponent(
                cfg.MainColor,
                "🎁 Выдача предмета (Add Item)",
                $"• **Гейм-Мастер:** {staff.Mention}\n• **Игрок:** {target.Mention}\n• **Предмет:** **{name}** (`x{amount}`)\n• **Описание:** {desc}");
            await channel.SendMessageAsync(components: comp);
        }
    }

    public async Task LogGiveItemAsync(ulong guildId, IUser sender, IUser target, string name, int amount)
    {
        var cfg = _settings.GetGuildConfig(guildId);
        var channel = GetChannel(cfg.Channels.RpLogs);
        if (channel is not null)
        {
            var comp = BuildLogComponent(
                cfg.MainColor,
                "🎒 Передача предмета (Give Item)",
                $"• **Отправитель:** {sender.Mention} ➡️ **Получатель:** {target.Mention}\n• **Предмет:** **{name}** (`x{amount}`)");
            await channel.SendMessageAsync(components: comp);
        }
    }

    public async Task LogRegistrationAsync(ulong guildId, IUser staff, IUser target, string name, string au)
    {
        var cfg = _settings.GetGuildConfig(guildId);
        var channel = GetChannel(cfg.Channels.CharacterLogs);
        if (channel is not null)
        {
            var comp = BuildLogComponent(
                new Color(0x57F287),
                "📝 Регистрация персонажа (Registration)",
                $"• **Проверил:** {staff.Mention}\n• **Игрок:** {target.Mention}\n• **Персонаж:** **{name}** из *{au}*");
            await channel.SendMessageAsync(components: comp);
        }
    }

    public async Task LogExitRpAsync(ulong guildId, string name, IUser staff, IUser target)
    {
        var cfg = _settings.GetGuildConfig(guildId);
        var channel = GetChannel(cfg.Channels.CharacterLogs);
        if (channel is not null)
        {
            var comp = BuildLogComponent(
                new Color(0xED4245),
                "🚪 Вывод персонажа из РП (Exit RP)",
                $"• **Инициатор:** {staff.Mention} ➡️ **Игрок:** {target.Mention}\n• **Персонаж:** **{name}**");
            await channel.SendMessageAsync(components: comp);
        }
    }

    public async Task LogTicketCreatedAsync(ulong guildId, TicketRecord ticket)
    {
        var cfg = _settings.GetGuildConfig(guildId);
        var channel = GetChannel(cfg.Channels.RpLogs) ?? GetChannel(cfg.Channels.ModerationLogs);
        if (channel is not null)
        {
            var comp = BuildLogComponent(
                cfg.MainColor,
                $"📩 Открыт Тикет #{ticket.Id}",
                $"• **Автор:** <@{ticket.CreatorId}> (`{ticket.CreatorId}`)\n• **Канал:** <#{ticket.ChannelId}>\n• **Тема:** {ticket.Topic}");
            await channel.SendMessageAsync(components: comp);
        }
    }

    public async Task LogTicketClosedAsync(ulong guildId, TicketRecord ticket, IUser closedBy, string resolution, string transcript)
    {
        var cfg = _settings.GetGuildConfig(guildId);
        var channel = GetChannel(cfg.Channels.RpLogs) ?? GetChannel(cfg.Channels.ModerationLogs);
        if (channel is null) return;

        string summaryBody =
            $"• **Автор:** <@{ticket.CreatorId}> (`{ticket.CreatorId}`)\n" +
            $"• **Ответственный Мастер:** {(ticket.ClaimedBy.HasValue ? $"<@{ticket.ClaimedBy.Value}>" : "`не назначен`")}\n" +
            $"• **Закрыл:** {closedBy.Mention}\n" +
            $"• **Тема:** {ticket.Topic}\n" +
            $"• **Итог / Причина закрытия:** {resolution}";

        if (string.IsNullOrWhiteSpace(transcript))
        {
            var comp = BuildLogComponent(new Color(0xED4245), $"🔒 Закрыт Тикет #{ticket.Id}", summaryBody);
            await channel.SendMessageAsync(components: comp);
            return;
        }

        string fileName = $"ticket_{ticket.Id}_transcript.txt";
        var container = new ContainerBuilder()
            .WithAccentColor(new Color(0xED4245))
            .WithTextDisplay($"## 🔒 Закрыт Тикет #{ticket.Id}")
            .WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
            .WithTextDisplay(summaryBody)
            .WithSeparator(SeparatorSpacingSize.Small, isDivider: true)
            .WithFile(new UnfurledMediaItemProperties($"attachment://{fileName}"));

        byte[] bytes = Encoding.UTF8.GetBytes(transcript);
        using var ms = new MemoryStream(bytes);
        await channel.SendFileAsync(ms, fileName, text: null, components: new ComponentBuilderV2().WithContainer(container).Build());
    }
}
