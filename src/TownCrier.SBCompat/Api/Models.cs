namespace Streamer.bot.Plugin.Interface
{
    public class GameInfo
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string BoxArtUrl { get; set; } = string.Empty;
    }

    public class TwitchReward
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Group { get; set; } = string.Empty;
        public string Prompt { get; set; } = string.Empty;
        public int Cost { get; set; }
        public bool InputRequired { get; set; }
        public string BackgroundColor { get; set; } = string.Empty;
        public bool Paused { get; set; }
        public bool Enabled { get; set; }
        public bool IsOurs { get; set; }
    }
}

namespace Streamer.bot.Plugin.Interface.Model
{
    public class BaseUserInfo
    {
        public string UserName { get; set; } = string.Empty;
        public string UserLogin { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public DateTime LastActive { get; set; }
        public DateTime PreviousActive { get; set; }
    }

    public class TwitchUserInfo : BaseUserInfo
    {
        public bool IsSubscribed { get; set; }
        public string SubscriptionTier { get; set; } = string.Empty;
        public bool IsModerator { get; set; }
        public bool IsVip { get; set; }
    }

    public class TwitchUserInfoEx : TwitchUserInfo
    {
        public string Description { get; set; } = string.Empty;
        public string ProfileImageUrl { get; set; } = string.Empty;
        public string UserType { get; set; } = string.Empty;
        public bool IsPartner { get; set; }
        public bool IsAffiliate { get; set; }
        public bool IsFollowing { get; set; }
        public DateTime CreatedAt { get; set; }
        public double AccountAge { get; set; }
        public string Game { get; set; } = string.Empty;
        public string GameId { get; set; } = string.Empty;
        public string ChannelTitle { get; set; } = string.Empty;
        public List<string> Tags { get; set; } = [];
    }

    public class YouTubeUserInfo : BaseUserInfo
    {
    }

    public class YouTubeBroadcastInfo
    {
        public DateTime MonitoredAt { get; set; }
        public string Id { get; set; } = string.Empty;
        public string ChannelId { get; set; } = string.Empty;
        public string LiveChatId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string CategoryId { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public List<string> Tags { get; set; } = [];
        public string DefaultLanguage { get; set; } = string.Empty;
        public string DefaultAudioLanguage { get; set; } = string.Empty;
        public string Privacy { get; set; } = string.Empty;
        public DateTime PublishedAt { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class KickUserInfo : BaseUserInfo
    {
    }

    public class KickCategory
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Thumbnail { get; set; } = string.Empty;
    }

    public class ActionData
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool Enabled { get; set; }
        public string Group { get; set; } = string.Empty;
        public string Queue { get; set; } = string.Empty;
        public Guid QueueId { get; set; }
    }

    public class CommandData
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool Enabled { get; set; }
        public string Group { get; set; } = string.Empty;
        public int Mode { get; set; }
        public List<string> Commands { get; set; } = [];
        public string RegexCommand { get; set; } = string.Empty;
        public bool CaseSensitive { get; set; }
        public List<string> Sources { get; set; } = [];
    }

    public class CommandCounter
    {
        public string UserId { get; set; } = string.Empty;
        public string UserLogin { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Platform { get; set; } = string.Empty;
        public int Count { get; set; }
        public int Source { get; set; }
        public DateTime LastUsed { get; set; }
    }

    public class GlobalVariableValue
    {
        public string VariableName { get; set; } = string.Empty;
        public object? Value { get; set; }
        public DateTime LastWrite { get; set; }
    }

    public class UserVariableValue<T>
    {
        public string UserId { get; set; } = string.Empty;
        public string UserLogin { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string UserType { get; set; } = string.Empty;
        public string VariableName { get; set; } = string.Empty;
        public T? Value { get; set; }
        public DateTime LastWrite { get; set; }
    }

    public class GroupUser
    {
        public string Id { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Login { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
    }

    public class TwitchRewardCounter
    {
        public string UserId { get; set; } = string.Empty;
        public string UserLogin { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public int Count { get; set; }
        public DateTime LastRedeemed { get; set; }
    }

    public class PinnedMessageData
    {
        public TwitchUserInfo? Sender { get; set; }
        public TwitchUserInfo? PinnedBy { get; set; }
        public string MessageId { get; set; } = string.Empty;
        public List<object> Fragments { get; set; } = [];
        public DateTime? StartsAt { get; set; }
        public DateTime? EndsAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class QuoteData
    {
        public DateTime Timestamp { get; set; }
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string User { get; set; } = string.Empty;
        public string Platform { get; set; } = string.Empty;
        public string GameName { get; set; } = string.Empty;
        public string Quote { get; set; } = string.Empty;
    }
}

namespace Twitch.Common.Models.Api
{
    public class ClipData
    {
        public string Id { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string EmbedUrl { get; set; } = string.Empty;
        public string BroadcasterId { get; set; } = string.Empty;
        public string BroadcasterName { get; set; } = string.Empty;
        public int CreatorId { get; set; }
        public string CreatorName { get; set; } = string.Empty;
        public string VideoId { get; set; } = string.Empty;
        public string GameId { get; set; } = string.Empty;
        public string Language { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int ViewCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public string ThumbnailUrl { get; set; } = string.Empty;
        public float Duration { get; set; }
        public bool IsFeatured { get; set; }
    }

    public class StreamMarker
    {
        public string Id { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string Description { get; set; } = string.Empty;
        public int Position { get; set; }
    }
}
