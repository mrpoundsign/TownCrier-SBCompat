namespace Streamer.bot.Common.Events
{
    public enum EventSource
    {
        None = 0,
        Twitch = 1,
        YouTube = 2,
        Kick = 3,
        TikTok = 4,
        Obs = 5,
        Command = 6,
        General = 7,
        WebsocketServer = 8,
        WebsocketClient = 9,
        TimedAction = 10,
        Custom = 11
    }

    public enum EventType
    {
        None = 0,
        CommandTriggered = 1,
        TwitchChatMessage = 2,
        TwitchFollow = 3,
        TwitchSub = 4,
        TwitchReSub = 5,
        TwitchGiftSub = 6,
        TwitchCheer = 7,
        TwitchRaid = 8,
        TwitchRewardRedemption = 9,
        YouTubeMessage = 10,
        YouTubeSuperChat = 11,
        YouTubeNewSponsor = 12,
        KickChatMessage = 13,
        KickFollow = 14,
        KickSubscription = 15,
        TimedAction = 16,
        Custom = 17,
        Test = 18
    }
}

namespace Streamer.bot.Plugin.Interface.Enums
{
    public enum Platform
    {
        None = 0,
        Twitch = 1,
        YouTube = 2,
        Kick = 3,
        TikTok = 4
    }
}
