using AlphaBot.Configuration;
using Discord;
using Discord.WebSocket;
using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace AlphaBot.Services;

/// <summary>
/// Мультисерверный генератор баннеров с отрисовкой шрифтом Alphatermination.ttf и наложением mask.png.
/// </summary>
public sealed class BannerService
{
    private readonly DiscordSocketClient _client;
    private readonly SettingsManager _settings;
    private readonly HttpClient _httpClient = new();

    public BannerService(DiscordSocketClient client, SettingsManager settings)
    {
        _client = client;
        _settings = settings;
    }

    private static string ResolveResourcePath(string fileName)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Resources", fileName);
        if (File.Exists(path)) return path;

        return Path.Combine(Directory.GetCurrentDirectory(), "Resources", fileName);
    }

    public async Task UpdateAllGuildBannersAsync(CancellationToken ct = default)
    {
        foreach (var guild in _client.Guilds)
        {
            if (ct.IsCancellationRequested) break;
            try
            {
                await UpdateGuildBannerAsync(guild, ct);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[BannerService] Ошибка обновления баннера для сервера {guild.Id}: {ex.Message}");
            }
        }
    }

    public async Task UpdateGuildBannerAsync(SocketGuild guild, CancellationToken ct = default)
    {
        var guildCfg = _settings.GetGuildConfig(guild.Id);
        ulong generalChannelId = guildCfg.Channels.General;
        if (generalChannelId == 0 || guild.GetTextChannel(generalChannelId) is not SocketTextChannel generalChannel)
            return;

        // Проверяем, поддерживает ли сервер установку баннера (уровень буста >= 2)
        if (!guild.Features.HasFeature(GuildFeature.Banner))
            return;

        int usersCount = guild.MemberCount;
        int voiceUsers = guild.VoiceChannels.Sum(v => v.ConnectedUsers.Count);

        var oneHourAgo = DateTimeOffset.UtcNow.AddHours(-1);
        var messages = await generalChannel.GetMessagesAsync(limit: 500).FlattenAsync();
        var recentAuthorIds = messages
            .Where(m => m.Timestamp >= oneHourAgo && !m.Author.IsBot)
            .Select(m => m.Author.Id)
            .ToList();

        if (recentAuthorIds.Count == 0) return;

        ulong bestUserId = recentAuthorIds
            .GroupBy(id => id)
            .OrderByDescending(g => g.Count())
            .First().Key;

        var bestUser = _client.GetUser(bestUserId);
        if (bestUser is null) return;

        string bannerPath = ResolveResourcePath("banner.png");
        string fontPath = ResolveResourcePath("Alphatermination.ttf");
        string maskPath = ResolveResourcePath("mask.png");

        if (!File.Exists(bannerPath) || !File.Exists(fontPath))
            return;

        bool isPremium = guildCfg.IsPremium(bestUser.Id);
        string username = bestUser.Username;

        string avatarUrl = bestUser.GetDisplayAvatarUrl(ImageFormat.Png, 256);
        byte[] avatarBytes = await _httpClient.GetByteArrayAsync(avatarUrl, ct);

        byte[] outputBytes = await Task.Run(() =>
        {
            var fontCollection = new FontCollection();
            FontFamily family = fontCollection.Add(fontPath);
            Font statsFont = family.CreateFont(150f);

            float userFontSize = Math.Max(1f, MathF.Round(250f - username.Length * 7.4f));
            Font userFont = family.CreateFont(userFontSize);

            var whiteColor = SixLabors.ImageSharp.Color.FromRgb(255, 255, 255);
            var textColor = isPremium
                ? SixLabors.ImageSharp.Color.FromRgb(255, 224, 46)
                : whiteColor;

            using var bannerImg = SixLabors.ImageSharp.Image.Load<Rgba32>(bannerPath);
            using var avatarImg = SixLabors.ImageSharp.Image.Load<Rgba32>(avatarBytes);
            avatarImg.Mutate(ctx => ctx.Resize(250, 250));

            if (File.Exists(maskPath))
            {
                using var maskImg = SixLabors.ImageSharp.Image.Load<Rgba32>(maskPath);
                maskImg.Mutate(ctx => ctx.Resize(250, 250));
                ApplyAlphaMask(avatarImg, maskImg);
            }

            bannerImg.Mutate(ctx =>
            {
                ctx.DrawText(usersCount.ToString(), statsFont, whiteColor, new PointF(225f, 425f));

                float voiceX = voiceUsers < 10 ? 225f : 195f;
                ctx.DrawText(voiceUsers.ToString(), statsFont, whiteColor, new PointF(voiceX, 585f));

                ctx.DrawText(username, userFont, textColor, new PointF(350f, 950f + username.Length * 4f));
                ctx.DrawImage(avatarImg, new Point(60, 950), 1f);
            });

            using var ms = new MemoryStream();
            bannerImg.Save(ms, new PngEncoder());
            return ms.ToArray();
        }, ct);

        using var bannerStream = new MemoryStream(outputBytes);
        await guild.ModifyAsync(props => props.Banner = new Discord.Image(bannerStream));
    }

    private static void ApplyAlphaMask(Image<Rgba32> avatar, Image<Rgba32> mask)
    {
        bool useAlphaChannel = false;
        mask.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < accessor.Height; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (int x = 0; x < row.Length; x++)
                {
                    if (row[x].A < 255)
                    {
                        useAlphaChannel = true;
                        return;
                    }
                }
            }
        });

        avatar.ProcessPixelRows(mask, (avatarAcc, maskAcc) =>
        {
            for (int y = 0; y < avatarAcc.Height; y++)
            {
                var avatarRow = avatarAcc.GetRowSpan(y);
                var maskRow = maskAcc.GetRowSpan(y);
                for (int x = 0; x < avatarRow.Length; x++)
                {
                    byte maskVal = useAlphaChannel ? maskRow[x].A : maskRow[x].R;
                    avatarRow[x].A = (byte)((avatarRow[x].A * maskVal) / 255);
                }
            }
        });
    }
}
