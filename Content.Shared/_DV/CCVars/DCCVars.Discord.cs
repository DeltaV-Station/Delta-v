using Robust.Shared.Configuration;

namespace Content.Shared._DV.CCVars;

public sealed partial class DCCVars
{
    /*
     * Discord URLs
     * Every outgoing Discord URL is built from these, so a proxy container (or anything else speaking the Discord
     * webhook API) can sit between the server and Discord. Trailing slashes are ignored.
     */

    /// <summary>
    ///     Base URL for the Discord webhook API, used by <c>DiscordWebhook</c> to create, edit and delete messages.
    ///     Requests are sent to <c>{this}/{webhook id}/{webhook token}</c>.
    ///     Set this to a proxy's webhook endpoint to route the round end, news, vote and watchlist webhooks through it.
    /// </summary>
    public static readonly CVarDef<string> DiscordWebhookApiUrl =
        CVarDef.Create("discord.webhook_api_url", "https://discord.com/api/v10/webhooks", CVar.SERVERONLY);

    /// <summary>
    ///     Base URL for message jump links put into ahelp and chelp embeds.
    ///     Links look like <c>{this}/{guild id}/{channel id}/{message id}</c>.
    ///     These are opened by people reading the embeds, so this should point at the Discord client, not a proxy.
    /// </summary>
    public static readonly CVarDef<string> DiscordChannelLinkUrl =
        CVarDef.Create("discord.channel_link_url", "https://discord.com/channels", CVar.SERVERONLY);

    /// <summary>
    ///     Hostname the Discord bot (<c>DiscordLink</c>) opens its gateway websocket to. Read once when the bot connects.
    ///     NetCord adds the scheme itself (<c>wss://{this}/?v=...</c>), so this is a host (optionally with <c>:port</c>), not a URL.
    /// </summary>
    public static readonly CVarDef<string> DiscordGatewayHostname =
        CVarDef.Create("discord.gateway_hostname", "gateway.discord.gg", CVar.SERVERONLY);

    /// <summary>
    ///     Hostname the Discord bot (<c>DiscordLink</c>) sends REST API requests to. Read once when the bot connects.
    ///     NetCord adds the scheme and API path itself (<c>https://{this}/api/v10/...</c>), so this is a host
    ///     (optionally with <c>:port</c>), not a URL.
    /// </summary>
    public static readonly CVarDef<string> DiscordRestHostname =
        CVarDef.Create("discord.rest_hostname", "discord.com", CVar.SERVERONLY);
}
