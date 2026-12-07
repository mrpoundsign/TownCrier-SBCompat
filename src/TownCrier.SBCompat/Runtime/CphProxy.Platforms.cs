using System.Globalization;
using Newtonsoft.Json.Linq;
using Streamer.bot.Plugin.Interface;
using Streamer.bot.Plugin.Interface.Model;
using Towncrier.Plugin.V1;
using Twitch.Common.Models.Api;

namespace TownCrier.SBCompat.Runtime;

public sealed partial class CphProxy
{
    public TwitchUserInfo? TwitchGetBroadcaster()
    {
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "broadcaster_cached",
        });
        if (resp is null || !resp.UserExists)
        {
            return null;
        }
        return new TwitchUserInfo
        {
            UserId = resp.ResolvedId,
            UserLogin = resp.ResolvedUser,
            UserName = string.IsNullOrWhiteSpace(resp.ResolvedDisplay) ? resp.ResolvedUser : resp.ResolvedDisplay,
        };
    }

    public TwitchUserInfo? TwitchGetBot()
    {
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "bot_info",
        });
        if (resp is null || !resp.UserExists)
        {
            return null;
        }
        return new TwitchUserInfo
        {
            UserId = resp.ResolvedId,
            UserLogin = resp.ResolvedUser,
            UserName = string.IsNullOrWhiteSpace(resp.ResolvedDisplay) ? resp.ResolvedUser : resp.ResolvedDisplay,
        };
    }

    public string TwitchOAuthToken => GetTwitchCredentialField("token");
    public string TwitchClientId => GetTwitchCredentialField("clientId");

    private string GetTwitchCredentialField(string field)
    {
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "oauth_credentials",
        });
        if (resp is null || string.IsNullOrWhiteSpace(resp.JsonResult))
        {
            return string.Empty;
        }
        try
        {
            var obj = JObject.Parse(resp.JsonResult);
            return (string?)obj[field] ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    public TwitchUserInfo? TwitchGetUserInfoByLogin(string userLogin)
        => FetchTwitchBasicUser("lookup_user", userLogin);

    public TwitchUserInfo? TwitchGetUserInfoById(string userId)
        => FetchTwitchBasicUser("lookup_user_by_id", userId);

    private TwitchUserInfo? FetchTwitchBasicUser(string op, string target)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            return null;
        }
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = op,
            Target = target.Trim(),
        });
        if (resp is null || !resp.UserExists)
        {
            return null;
        }
        return new TwitchUserInfo
        {
            UserId = resp.ResolvedId,
            UserLogin = resp.ResolvedUser,
            UserName = string.IsNullOrWhiteSpace(resp.ResolvedDisplay) ? resp.ResolvedUser : resp.ResolvedDisplay,
        };
    }

    public TwitchUserInfoEx? TwitchGetExtendedUserInfoByLogin(string userLogin)
        => FetchTwitchExtendedUser("lookup_user", userLogin);

    public TwitchUserInfoEx? TwitchGetExtendedUserInfoById(string userId)
        => FetchTwitchExtendedUser("lookup_user_by_id", userId);

    private TwitchUserInfoEx? FetchTwitchExtendedUser(string op, string target)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            return null;
        }
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = op,
            Target = target.Trim(),
        });
        if (resp is null || !resp.UserExists)
        {
            return null;
        }
        DateTime createdAt = DateTime.MinValue;
        double accountAge = 0;
        if (!string.IsNullOrWhiteSpace(resp.CreatedAt) &&
            DateTimeOffset.TryParse(resp.CreatedAt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dto))
        {
            createdAt = dto.UtcDateTime;
            accountAge = Math.Max(0, (DateTime.UtcNow - createdAt).TotalDays);
        }
        var bType = resp.BroadcasterType ?? string.Empty;
        return new TwitchUserInfoEx
        {
            UserId = resp.ResolvedId,
            UserLogin = resp.ResolvedUser,
            UserName = string.IsNullOrWhiteSpace(resp.ResolvedDisplay) ? resp.ResolvedUser : resp.ResolvedDisplay,
            Description = resp.Description,
            ProfileImageUrl = resp.ProfileImageUrl,
            IsPartner = string.Equals(bType, "partner", StringComparison.OrdinalIgnoreCase),
            IsAffiliate = string.Equals(bType, "affiliate", StringComparison.OrdinalIgnoreCase),
            CreatedAt = createdAt,
            AccountAge = accountAge,
            Game = resp.Category,
            GameId = resp.CategoryId,
            ChannelTitle = resp.StreamTitle,
            Tags = resp.Tags.ToList(),
        };
    }

    public void TwitchReplyToMessage(string message, string replyId, bool useBot = true, bool fallback = true)
    {
        if (string.IsNullOrEmpty(message))
        {
            return;
        }
        _host.SendChat(new SendChatRequest
        {
            Platform = "twitch",
            Channel = _ctx.Channel,
            Text = message,
            ReplyToMessageId = replyId ?? string.Empty,
            SendAs = useBot ? "bot" : "broadcaster",
        });
    }

    public bool TwitchUnbanUser(string userName, bool bot = false)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return false;
        }
        _host.Moderate(new ModerateRequest
        {
            Platform = "twitch",
            Action = "unban",
            UserName = userName,
        });
        return true;
    }

    public bool TwitchClearChatMessages(bool bot = true)
        => _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "clear_chat",
            SendAs = bot ? "bot" : "broadcaster",
        }) is not null;

    public bool TwitchSendShoutoutByLogin(string userLogin)
    {
        if (string.IsNullOrWhiteSpace(userLogin))
        {
            return false;
        }
        return _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "shoutout",
            Target = userLogin.Trim(),
        }) is not null;
    }

    public bool TwitchSendShoutoutById(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }
        return _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "shoutout",
            Mode = "by_id",
            Target = userId.Trim(),
        }) is not null;
    }

    public bool TwitchStartRaidByName(string userName)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return false;
        }
        return _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "raid",
            Target = userName.Trim(),
        }) is not null;
    }

    public bool TwitchStartRaidById(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }
        return _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "raid",
            Mode = "by_id",
            Target = userId.Trim(),
        }) is not null;
    }

    public bool TwitchCancelRaid()
        => _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "raid",
            Mode = "cancel",
        }) is not null;

    public bool TwitchRunCommercial(int duration)
        => _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "commercial",
            Duration = duration,
        }) is not null;

    public bool TwitchShieldModeOn()
        => _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "shield_mode",
            Mode = "on",
        }) is not null;

    public bool TwitchShieldModeOff()
        => _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "shield_mode",
            Mode = "off",
        }) is not null;

    public void TwitchSlowMode(bool enabled = true, int duration = 0)
        => _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "chat_mode",
            Mode = enabled ? "slow_on" : "slow_off",
            Duration = duration,
        });

    public void TwitchEmoteOnly(bool enabled = true)
        => _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "chat_mode",
            Mode = enabled ? "emote_on" : "emote_off",
        });

    public void TwitchFollowMode(bool enabled = true, int duration = 0)
        => _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "chat_mode",
            Mode = enabled ? "follower_on" : "follower_off",
            Duration = duration,
        });

    public void TwitchSubscriberOnly(bool enabled = true)
        => _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "chat_mode",
            Mode = enabled ? "subscriber_on" : "subscriber_off",
        });

    public bool SetChannelTitle(string title)
        => _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "update_channel_info",
            Text = title ?? string.Empty,
        }) is not null;

    public GameInfo? SetChannelGame(string game)
    {
        if (string.IsNullOrWhiteSpace(game))
        {
            return null;
        }
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "update_channel_info",
            Category = game.Trim(),
        });
        if (resp is null)
        {
            return null;
        }
        return new GameInfo
        {
            Id = resp.CategoryId,
            Name = string.IsNullOrWhiteSpace(resp.Category) ? game.Trim() : resp.Category,
        };
    }

    public bool SetChannelGameById(string gameId)
    {
        if (string.IsNullOrWhiteSpace(gameId))
        {
            return false;
        }
        return _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "update_channel_info",
            Mode = "game_id",
            Category = gameId.Trim(),
        }) is not null;
    }

    public bool TwitchSetChannelTags(List<string> tags)
    {
        var req = new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "update_channel_info",
        };
        if (tags is not null)
        {
            foreach (var t in tags)
            {
                if (!string.IsNullOrWhiteSpace(t))
                {
                    req.Tags.Add(t.Trim());
                }
            }
        }
        return _host.PlatformAction(req) is not null;
    }

    public bool TwitchAddChannelTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
        {
            return false;
        }
        return _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "add_channel_tag",
            Text = tag.Trim(),
        }) is not null;
    }

    public bool TwitchRemoveChannelTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
        {
            return false;
        }
        return _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "remove_channel_tag",
            Text = tag.Trim(),
        }) is not null;
    }

    public bool TwitchAddBlockedTerm(string term)
    {
        if (string.IsNullOrWhiteSpace(term))
        {
            return false;
        }
        return _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "add_blocked_term",
            Text = term.Trim(),
        }) is not null;
    }

    public ClipData? CreateClip(string? title = null, int duration = 30)
    {
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "create_clip",
            Text = title ?? string.Empty,
            Duration = duration,
        });
        if (resp is null || string.IsNullOrWhiteSpace(resp.ClipUrl))
        {
            return null;
        }
        return new ClipData
        {
            Url = resp.ClipUrl,
            Title = title ?? string.Empty,
            Duration = duration,
            CreatedAt = DateTime.UtcNow,
        };
    }

    public StreamMarker? CreateStreamMarker(string description)
    {
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "stream_marker",
            Text = description ?? string.Empty,
        });
        if (resp is null)
        {
            return null;
        }
        return new StreamMarker
        {
            Description = description ?? string.Empty,
            CreatedAt = DateTime.UtcNow,
        };
    }

    public List<TwitchReward> TwitchGetRewards()
    {
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "list_rewards",
        });
        if (resp is null)
        {
            return [];
        }
        var outList = new List<TwitchReward>(resp.Rewards.Count);
        foreach (var r in resp.Rewards)
        {
            outList.Add(new TwitchReward
            {
                Id = r.Id,
                Title = r.Title,
                Prompt = r.Prompt,
                Cost = r.Cost,
                InputRequired = r.InputRequired,
                BackgroundColor = r.BackgroundColor,
                Paused = r.Paused,
                Enabled = r.Enabled,
            });
        }
        return outList;
    }

    public void EnableReward(string rewardId) => ToggleRewardState(rewardId, "enable");
    public void DisableReward(string rewardId) => ToggleRewardState(rewardId, "disable");
    public void PauseReward(string rewardId) => ToggleRewardState(rewardId, "pause");
    public void UnPauseReward(string rewardId) => ToggleRewardState(rewardId, "unpause");

    public void TwitchRewardGroupEnable(string groupName) => ToggleRewardGroupState(groupName, "enable");
    public void TwitchRewardGroupDisable(string groupName) => ToggleRewardGroupState(groupName, "disable");
    public void TwitchRewardGroupPause(string groupName) => ToggleRewardGroupState(groupName, "pause");
    public void TwitchRewardGroupUnPause(string groupName) => ToggleRewardGroupState(groupName, "unpause");

    private void ToggleRewardGroupState(string groupName, string mode)
    {
        if (string.IsNullOrWhiteSpace(groupName))
        {
            return;
        }
        _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "toggle_reward_group",
            Target = groupName.Trim(),
            Mode = mode,
        });
    }

    public List<TwitchRewardCounter> TwitchGetRewardUserCounters(string rewardId, bool persisted = true)
    {
        if (string.IsNullOrWhiteSpace(rewardId))
        {
            return [];
        }
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "reward_user_counters",
            RewardId = rewardId.Trim(),
        });
        if (resp is null || string.IsNullOrWhiteSpace(resp.JsonResult))
        {
            return [];
        }
        try
        {
            var arr = JArray.Parse(resp.JsonResult);
            var outList = new List<TwitchRewardCounter>(arr.Count);
            foreach (var item in arr)
            {
                var unix = item.Value<long?>("last_redeemed") ?? 0;
                outList.Add(new TwitchRewardCounter
                {
                    UserId = item.Value<string>("user_id") ?? string.Empty,
                    UserLogin = item.Value<string>("user_login") ?? string.Empty,
                    UserName = item.Value<string>("user_name") ?? string.Empty,
                    Count = item.Value<int?>("count") ?? 0,
                    LastRedeemed = unix > 0 ? DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime : DateTime.MinValue,
                });
            }
            return outList;
        }
        catch
        {
            return [];
        }
    }

    private void ToggleRewardState(string rewardId, string mode)
    {
        if (string.IsNullOrWhiteSpace(rewardId))
        {
            return;
        }
        _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "toggle_reward",
            RewardId = rewardId.Trim(),
            Mode = mode,
        });
    }

    public bool TwitchRedemptionFulfill(string rewardId, string redemptionId)
        => UpdateTwitchRedemption(rewardId, redemptionId, "FULFILLED");

    public bool TwitchRedemptionCancel(string rewardId, string redemptionId)
        => UpdateTwitchRedemption(rewardId, redemptionId, "CANCELED");

    private bool UpdateTwitchRedemption(string rewardId, string redemptionId, string status)
    {
        if (string.IsNullOrWhiteSpace(rewardId) || string.IsNullOrWhiteSpace(redemptionId))
        {
            return false;
        }
        return _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "redemption_status",
            RewardId = rewardId.Trim(),
            RedemptionId = redemptionId.Trim(),
            Mode = status,
        }) is not null;
    }

    public bool TwitchPollCreate(string title, List<string> choices, int duration, int channelPointsPerVote = 0)
    {
        if (string.IsNullOrWhiteSpace(title) || choices is null || choices.Count < 2)
        {
            return false;
        }
        var req = new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "create_poll",
            Text = title.Trim(),
            Duration = duration,
            Cost = channelPointsPerVote,
        };
        foreach (var ch in choices)
        {
            if (!string.IsNullOrWhiteSpace(ch))
            {
                req.Choices.Add(ch.Trim());
            }
        }
        return _host.PlatformAction(req) is not null;
    }

    public void TwitchPollArchive(string pollId) => EndTwitchPoll(pollId, "ARCHIVED");
    public void TwitchPollTerminate(string pollId) => EndTwitchPoll(pollId, "TERMINATED");

    private void EndTwitchPoll(string pollId, string status)
    {
        if (string.IsNullOrWhiteSpace(pollId))
        {
            return;
        }
        _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "end_poll",
            ExtraId = pollId.Trim(),
            Mode = status,
        });
    }

    public string TwitchPredictionCreate(string title, string firstOption, string secondOption, int duration)
        => TwitchPredictionCreate(title, new List<string> { firstOption, secondOption }, duration);

    public string TwitchPredictionCreate(string title, List<string> options, int duration)
    {
        if (string.IsNullOrWhiteSpace(title) || options is null || options.Count < 2)
        {
            return string.Empty;
        }
        var req = new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "create_prediction",
            Text = title.Trim(),
            Duration = duration,
        };
        foreach (var opt in options)
        {
            if (!string.IsNullOrWhiteSpace(opt))
            {
                req.Choices.Add(opt.Trim());
            }
        }
        var resp = _host.PlatformAction(req);
        return resp?.ResolvedId ?? string.Empty;
    }

    public void TwitchPredictionCancel(string predictionId) => EndTwitchPrediction(predictionId, "CANCELED", null);
    public void TwitchPredictionLock(string predictionId) => EndTwitchPrediction(predictionId, "LOCKED", null);
    public void TwitchPredictionResolve(string predictionId, string winningId) => EndTwitchPrediction(predictionId, "RESOLVED", winningId);

    private void EndTwitchPrediction(string predictionId, string status, string? winningId)
    {
        if (string.IsNullOrWhiteSpace(predictionId))
        {
            return;
        }
        _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "end_prediction",
            ExtraId = predictionId.Trim(),
            Mode = status,
            Prompt = winningId?.Trim() ?? string.Empty,
        });
    }

    public bool SendWhisper(string userName, string message, bool bot = true)
    {
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(message))
        {
            return false;
        }
        return _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "whisper",
            Target = userName.Trim(),
            Text = message,
            SendAs = bot ? "auto" : "broadcaster",
        }) is not null;
    }

    public bool TwitchWarnUser(string userName, string reason)
    {
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(reason))
        {
            return false;
        }
        return _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "warn_user",
            Target = userName.Trim(),
            Description = reason,
        }) is not null;
    }

    public bool TwitchApproveAutoHeldMessage(string heldMessageId) => ResolveTwitchAutoHeldMessage(heldMessageId, "ALLOW");
    public bool TwitchDenyAutoHeldMessage(string heldMessageId) => ResolveTwitchAutoHeldMessage(heldMessageId, "DENY");

    private bool ResolveTwitchAutoHeldMessage(string heldMessageId, string action)
    {
        if (string.IsNullOrWhiteSpace(heldMessageId))
        {
            return false;
        }
        return _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "automod_resolve",
            Target = heldMessageId.Trim(),
            Mode = action,
        }) is not null;
    }

    public bool TwitchAddModerator(string userName) => MutateTwitchRole("add_moderator", userName);
    public bool TwitchRemoveModerator(string userName) => MutateTwitchRole("remove_moderator", userName);
    public bool TwitchAddVip(string userName) => MutateTwitchRole("add_vip", userName);
    public bool TwitchRemoveVip(string userName) => MutateTwitchRole("remove_vip", userName);

    private bool MutateTwitchRole(string operation, string userName)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return false;
        }
        return _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = operation,
            Target = userName.Trim(),
        }) is not null;
    }

    public List<TwitchUserInfo> TwitchGetVips()
    {
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "list_vips",
        });
        if (resp is null || string.IsNullOrWhiteSpace(resp.JsonResult))
        {
            return [];
        }
        try
        {
            var arr = JArray.Parse(resp.JsonResult);
            var list = new List<TwitchUserInfo>(arr.Count);
            foreach (var item in arr)
            {
                list.Add(new TwitchUserInfo
                {
                    UserId = item.Value<string>("ID") ?? item.Value<string>("id") ?? string.Empty,
                    UserLogin = item.Value<string>("Login") ?? item.Value<string>("login") ?? string.Empty,
                    UserName = item.Value<string>("DisplayName") ?? item.Value<string>("display_name") ?? string.Empty,
                });
            }
            return list;
        }
        catch
        {
            return [];
        }
    }

    public List<ClipData> GetAllClips(bool? isFeatured = null) => QueryClips(string.Empty, string.Empty, null, null, 0, isFeatured);
    public List<ClipData> GetClips(int count, bool? isFeatured = null) => QueryClips(string.Empty, string.Empty, null, null, count, isFeatured);

    public List<ClipData> GetClipsForUser(string username, bool? isFeatured = null)
        => QueryClips("user", username, null, null, 0, isFeatured);
    public List<ClipData> GetClipsForUser(string userName, int count, bool? isFeatured = null)
        => QueryClips("user", userName, null, null, count, isFeatured);
    public List<ClipData> GetClipsForUser(string username, DateTime start, DateTime end, bool? isFeatured = null)
        => QueryClips("user", username, start, end, 0, isFeatured);
    public List<ClipData> GetClipsForUser(string username, DateTime start, DateTime end, int count, bool? isFeatured = null)
        => QueryClips("user", username, start, end, count, isFeatured);
    public List<ClipData> GetClipsForUser(string username, TimeSpan duration, bool? isFeatured = null)
        => QueryClips("user", username, DateTime.UtcNow - duration, DateTime.UtcNow, 0, isFeatured);
    public List<ClipData> GetClipsForUser(string username, TimeSpan duration, int count, bool? isFeatured = null)
        => QueryClips("user", username, DateTime.UtcNow - duration, DateTime.UtcNow, count, isFeatured);

    public List<ClipData> GetClipsForUserById(string userId, bool? isFeatured = null)
        => QueryClips("user_id", userId, null, null, 0, isFeatured);
    public List<ClipData> GetClipsForUserById(string userId, int count, bool? isFeatured = null)
        => QueryClips("user_id", userId, null, null, count, isFeatured);
    public List<ClipData> GetClipsForUserById(string userId, DateTime start, DateTime end, bool? isFeatured = null)
        => QueryClips("user_id", userId, start, end, 0, isFeatured);
    public List<ClipData> GetClipsForUserById(string userId, DateTime start, DateTime end, int count, bool? isFeatured = null)
        => QueryClips("user_id", userId, start, end, count, isFeatured);
    public List<ClipData> GetClipsForUserById(string userId, TimeSpan duration, bool? isFeatured = null)
        => QueryClips("user_id", userId, DateTime.UtcNow - duration, DateTime.UtcNow, 0, isFeatured);
    public List<ClipData> GetClipsForUserById(string userId, TimeSpan duration, int count, bool? isFeatured = null)
        => QueryClips("user_id", userId, DateTime.UtcNow - duration, DateTime.UtcNow, count, isFeatured);

    public List<ClipData> GetClipsForGame(int gameId, bool? isFeatured = null)
        => QueryClips("game", gameId.ToString(CultureInfo.InvariantCulture), null, null, 0, isFeatured);
    public List<ClipData> GetClipsForGame(int gameId, int count, bool? isFeatured = null)
        => QueryClips("game", gameId.ToString(CultureInfo.InvariantCulture), null, null, count, isFeatured);
    public List<ClipData> GetClipsForGame(int gameId, DateTime start, DateTime end, bool? isFeatured = null)
        => QueryClips("game", gameId.ToString(CultureInfo.InvariantCulture), start, end, 0, isFeatured);
    public List<ClipData> GetClipsForGame(int gameId, DateTime start, DateTime end, int count, bool? isFeatured = null)
        => QueryClips("game", gameId.ToString(CultureInfo.InvariantCulture), start, end, count, isFeatured);
    public List<ClipData> GetClipsForGame(int gameId, TimeSpan duration, bool? isFeatured = null)
        => QueryClips("game", gameId.ToString(CultureInfo.InvariantCulture), DateTime.UtcNow - duration, DateTime.UtcNow, 0, isFeatured);
    public List<ClipData> GetClipsForGame(int gameId, TimeSpan duration, int count, bool? isFeatured = null)
        => QueryClips("game", gameId.ToString(CultureInfo.InvariantCulture), DateTime.UtcNow - duration, DateTime.UtcNow, count, isFeatured);

    private List<ClipData> QueryClips(string mode, string target, DateTime? start, DateTime? end, int count, bool? isFeatured)
    {
        var req = new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "get_clips",
            Mode = mode ?? string.Empty,
            Target = target?.Trim() ?? string.Empty,
            Description = start.HasValue ? start.Value.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture) : string.Empty,
            Color = end.HasValue ? end.Value.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture) : string.Empty,
            Cost = count > 0 ? count : 0,
            ExtraId = isFeatured.HasValue ? (isFeatured.Value ? "featured_true" : "featured_false") : string.Empty,
        };
        var resp = _host.PlatformAction(req);
        if (resp is null || string.IsNullOrWhiteSpace(resp.JsonResult))
        {
            return [];
        }
        try
        {
            var arr = JArray.Parse(resp.JsonResult);
            var outList = new List<ClipData>(arr.Count);
            foreach (var item in arr)
            {
                _ = int.TryParse(item.Value<string>("creator_id"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var creatorId);
                _ = DateTime.TryParse(item.Value<string>("created_at"), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var createdAt);
                outList.Add(new ClipData
                {
                    Id = item.Value<string>("id") ?? string.Empty,
                    Url = item.Value<string>("url") ?? string.Empty,
                    EmbedUrl = item.Value<string>("embed_url") ?? string.Empty,
                    BroadcasterId = item.Value<string>("broadcaster_id") ?? string.Empty,
                    BroadcasterName = item.Value<string>("broadcaster_name") ?? string.Empty,
                    CreatorId = creatorId,
                    CreatorName = item.Value<string>("creator_name") ?? string.Empty,
                    VideoId = item.Value<string>("video_id") ?? string.Empty,
                    GameId = item.Value<string>("game_id") ?? string.Empty,
                    Language = item.Value<string>("language") ?? string.Empty,
                    Title = item.Value<string>("title") ?? string.Empty,
                    ViewCount = item.Value<int?>("view_count") ?? 0,
                    CreatedAt = createdAt,
                    ThumbnailUrl = item.Value<string>("thumbnail_url") ?? string.Empty,
                    Duration = item.Value<float?>("duration") ?? 0f,
                    IsFeatured = item.Value<bool?>("is_featured") ?? false,
                });
            }
            return outList;
        }
        catch
        {
            return [];
        }
    }

    public bool UpdateReward(string rewardId, string? title = null, string? prompt = null, int? cost = null, string? backgroundColor = null)
    {
        if (string.IsNullOrWhiteSpace(rewardId))
        {
            return false;
        }
        return _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "update_reward",
            Mode = "all",
            RewardId = rewardId.Trim(),
            Text = title ?? string.Empty,
            Prompt = prompt ?? string.Empty,
            Cost = cost ?? 0,
            Color = backgroundColor ?? string.Empty,
        }) is not null;
    }

    public bool UpdateRewardTitle(string rewardId, string title)
        => UpdateRewardField(rewardId, "title", text: title);

    public bool UpdateRewardPrompt(string rewardId, string prompt)
        => UpdateRewardField(rewardId, "prompt", prompt: prompt);

    public bool UpdateRewardBackgroundColor(string rewardId, string backgroundColor)
        => UpdateRewardField(rewardId, "color", color: backgroundColor);

    public void UpdateRewardCost(string rewardId, int cost, bool additive = false)
        => UpdateRewardField(rewardId, "cost", cost: cost, additive: additive);

    public void UpdateRewardCooldown(string rewardId, long cooldown, bool additive = false)
        => UpdateRewardField(rewardId, "cooldown", cost: (int)Math.Clamp(cooldown, int.MinValue, int.MaxValue), additive: additive);

    public void UpdateRewardMaxPerStream(string rewardId, long redeems, bool additive = false)
        => UpdateRewardField(rewardId, "max_per_stream", cost: (int)Math.Clamp(redeems, int.MinValue, int.MaxValue), additive: additive);

    public void UpdateRewardMaxPerUserPerStream(string rewardId, long redeems, bool additive = false)
        => UpdateRewardField(rewardId, "max_per_user_per_stream", cost: (int)Math.Clamp(redeems, int.MinValue, int.MaxValue), additive: additive);

    private bool UpdateRewardField(string rewardId, string mode, string? text = null, string? prompt = null, int cost = 0, string? color = null, bool additive = false)
    {
        if (string.IsNullOrWhiteSpace(rewardId))
        {
            return false;
        }
        return _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "twitch",
            Operation = "update_reward",
            Mode = mode,
            RewardId = rewardId.Trim(),
            Text = text ?? string.Empty,
            Prompt = prompt ?? string.Empty,
            Cost = cost,
            Color = color ?? string.Empty,
            Additive = additive,
        }) is not null;
    }

    public YouTubeUserInfo? YouTubeGetBroadcaster()
    {
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "youtube",
            Operation = "broadcaster_cached",
        });
        if (resp is null || !resp.UserExists)
        {
            return null;
        }
        return new YouTubeUserInfo
        {
            UserId = resp.ResolvedId,
            UserLogin = resp.ResolvedUser,
            UserName = string.IsNullOrWhiteSpace(resp.ResolvedDisplay) ? resp.ResolvedUser : resp.ResolvedDisplay,
        };
    }

    public YouTubeUserInfo? YouTubeGetBot()
    {
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "youtube",
            Operation = "bot_info",
        });
        if (resp is null || !resp.UserExists)
        {
            return null;
        }
        return new YouTubeUserInfo
        {
            UserId = resp.ResolvedId,
            UserLogin = resp.ResolvedUser,
            UserName = string.IsNullOrWhiteSpace(resp.ResolvedDisplay) ? resp.ResolvedUser : resp.ResolvedDisplay,
        };
    }

    public List<YouTubeBroadcastInfo> YouTubeGetMonitoredBroadcasts()
    {
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "youtube",
            Operation = "monitored_broadcasts",
        });
        var result = new List<YouTubeBroadcastInfo>();
        if (resp is null || string.IsNullOrWhiteSpace(resp.JsonResult))
        {
            return result;
        }
        try
        {
            var arr = JArray.Parse(resp.JsonResult);
            foreach (var item in arr)
            {
                if (item is not JObject obj)
                {
                    continue;
                }
                result.Add(new YouTubeBroadcastInfo
                {
                    MonitoredAt = DateTime.UtcNow,
                    Id = (string?)obj["id"] ?? string.Empty,
                    ChannelId = (string?)obj["channelId"] ?? string.Empty,
                    LiveChatId = (string?)obj["liveChatId"] ?? string.Empty,
                    Title = (string?)obj["title"] ?? string.Empty,
                    Status = (string?)obj["status"] ?? "live",
                });
            }
        }
        catch
        {
            // Ignore malformed JSON responses from host.
        }
        return result;
    }

    public bool YouTubeSetTitle(string title, string? broadcastId = null)
        => _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "youtube",
            Operation = "update_broadcast",
            Target = broadcastId ?? string.Empty,
            Text = title ?? string.Empty,
        }) is not null;

    public bool YouTubeSetDescription(string description, string? broadcastId = null)
        => _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "youtube",
            Operation = "update_broadcast",
            Target = broadcastId ?? string.Empty,
            Description = description ?? string.Empty,
        }) is not null;

    public bool YouTubeTimeoutUserById(string userId, int duration, string? broadcastId = null)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }
        _host.Moderate(new ModerateRequest
        {
            Platform = "youtube",
            Action = "timeout",
            UserId = userId,
            DurationSeconds = Math.Max(1, duration),
        });
        return true;
    }

    public bool YouTubeTimeoutUserByName(string userName, int duration, string? broadcastId = null)
        => YouTubeTimeoutUserById(userName, duration, broadcastId);

    public bool YouTubeBanUserById(string userId, string? broadcastId = null)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }
        _host.Moderate(new ModerateRequest
        {
            Platform = "youtube",
            Action = "ban",
            UserId = userId,
        });
        return true;
    }

    public bool YouTubeBanUserByName(string userName, string? broadcastId = null)
        => YouTubeBanUserById(userName, broadcastId);

    public KickUserInfo? KickGetBroadcaster()
    {
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "kick",
            Operation = "broadcaster_cached",
        });
        if (resp is null || !resp.UserExists)
        {
            return null;
        }
        return new KickUserInfo
        {
            UserId = resp.ResolvedId,
            UserLogin = resp.ResolvedUser,
            UserName = string.IsNullOrWhiteSpace(resp.ResolvedDisplay) ? resp.ResolvedUser : resp.ResolvedDisplay,
        };
    }

    public KickUserInfo? KickGetBot()
    {
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "kick",
            Operation = "bot_info",
        });
        if (resp is null || !resp.UserExists)
        {
            return null;
        }
        return new KickUserInfo
        {
            UserId = resp.ResolvedId,
            UserLogin = resp.ResolvedUser,
            UserName = string.IsNullOrWhiteSpace(resp.ResolvedDisplay) ? resp.ResolvedUser : resp.ResolvedDisplay,
        };
    }

    public void KickReplyToMessage(string message, string replyId, bool useBot = true, bool fallback = true)
    {
        if (string.IsNullOrEmpty(message))
        {
            return;
        }
        _host.SendChat(new SendChatRequest
        {
            Platform = "kick",
            Channel = _ctx.Channel,
            Text = message,
            ReplyToMessageId = replyId ?? string.Empty,
            SendAs = useBot ? "bot" : "broadcaster",
        });
    }

    public bool KickSetTitle(string title)
        => _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "kick",
            Operation = "update_channel_info",
            Text = title ?? string.Empty,
        }) is not null;

    public KickCategory? KickSetCategory(string categoryName)
    {
        if (string.IsNullOrWhiteSpace(categoryName))
        {
            return null;
        }
        var resp = _host.PlatformAction(new PlatformActionRequest
        {
            Platform = "kick",
            Operation = "update_channel_info",
            Category = categoryName.Trim(),
        });
        if (resp is null)
        {
            return null;
        }
        int.TryParse(resp.CategoryId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var catId);
        return new KickCategory
        {
            Id = catId,
            Name = string.IsNullOrWhiteSpace(resp.Category) ? categoryName.Trim() : resp.Category,
        };
    }

    public bool KickTimeoutUser(string username, int duration, string? reason = null, bool bot = false)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            return false;
        }
        _host.Moderate(new ModerateRequest
        {
            Platform = "kick",
            Action = "timeout",
            UserName = username,
            DurationSeconds = Math.Max(1, duration),
            Reason = reason ?? string.Empty,
        });
        return true;
    }

    public bool KickBanUser(string userName, string? reason = null, bool bot = false)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return false;
        }
        _host.Moderate(new ModerateRequest
        {
            Platform = "kick",
            Action = "ban",
            UserName = userName,
            Reason = reason ?? string.Empty,
        });
        return true;
    }

    public bool KickUnbanUser(string userName, bool bot = false)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return false;
        }
        _host.Moderate(new ModerateRequest
        {
            Platform = "kick",
            Action = "unban",
            UserName = userName,
        });
        return true;
    }

    public bool KickDeleteChatMessage(string messageId)
    {
        if (string.IsNullOrWhiteSpace(messageId))
        {
            return false;
        }
        _host.Moderate(new ModerateRequest
        {
            Platform = "kick",
            Action = "delete",
            MessageId = messageId,
        });
        return true;
    }
}
