using Discord.Interactions;
using Discord.WebSocket;

namespace AlphaBot.EventHandlers;

public sealed class InteractionCreatedHandler(
    DiscordSocketClient client,
    InteractionService interactions,
    IServiceProvider services)
{
    public void Register()
    {
        client.InteractionCreated += OnInteractionCreatedAsync;
    }

    private async Task OnInteractionCreatedAsync(SocketInteraction interaction)
    {
        var ctx = new SocketInteractionContext(client, interaction);
        await interactions.ExecuteCommandAsync(ctx, services);
    }
}
