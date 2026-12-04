using AlphaBot.Services;
using Discord.WebSocket;

namespace AlphaBot.EventHandlers;

public sealed class OnForumPostHandler(
    DiscordSocketClient client,
    ForumApplicationService forumAppService)
{
    public void Register()
    {
        client.ThreadCreated += OnThreadCreatedAsync;
    }

    private async Task OnThreadCreatedAsync(SocketThreadChannel thread)
    {
        try
        {
            await forumAppService.HandleNewForumPostCreatedAsync(thread);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[OnForumPostHandler] Ошибка инициализации ветки анкеты {thread.Id}: {ex.Message}");
        }
    }
}
