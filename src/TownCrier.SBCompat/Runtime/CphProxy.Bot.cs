using Streamer.bot.Plugin.Interface.Enums;
using Streamer.bot.Plugin.Interface.Model;
using Towncrier.Plugin.V1;

namespace TownCrier.SBCompat.Runtime;

public sealed partial class CphProxy
{
    public bool AddGroup(string groupName)
        => _host.GroupOp(new GroupRequest { Operation = "add_group", GroupName = groupName ?? string.Empty })?.Result ?? false;

    public bool DeleteGroup(string groupName)
        => _host.GroupOp(new GroupRequest { Operation = "delete_group", GroupName = groupName ?? string.Empty })?.Result ?? false;

    public bool GroupExists(string groupName)
        => _host.GroupOp(new GroupRequest { Operation = "exists", GroupName = groupName ?? string.Empty })?.Result ?? false;

    public List<string> GetGroups()
        => _host.GroupOp(new GroupRequest { Operation = "list_groups" })?.Groups.ToList() ?? [];

    public bool ClearUsersFromGroup(string groupName)
        => _host.GroupOp(new GroupRequest { Operation = "clear_group", GroupName = groupName ?? string.Empty })?.Result ?? false;

    public bool AddUserToGroup(string userName, Platform platform, string groupName)
        => _host.GroupOp(new GroupRequest
        {
            Operation = "add_user",
            GroupName = groupName ?? string.Empty,
            Platform = PlatformToString(platform),
            UserName = userName ?? string.Empty,
        })?.Result ?? false;

    public bool AddUserIdToGroup(string userId, Platform platform, string groupName)
        => _host.GroupOp(new GroupRequest
        {
            Operation = "add_user",
            GroupName = groupName ?? string.Empty,
            Platform = PlatformToString(platform),
            UserId = userId ?? string.Empty,
        })?.Result ?? false;

    public bool RemoveUserFromGroup(string userName, Platform platform, string groupName)
        => _host.GroupOp(new GroupRequest
        {
            Operation = "remove_user",
            GroupName = groupName ?? string.Empty,
            Platform = PlatformToString(platform),
            UserName = userName ?? string.Empty,
        })?.Result ?? false;

    public bool RemoveUserIdFromGroup(string userId, Platform platform, string groupName)
        => _host.GroupOp(new GroupRequest
        {
            Operation = "remove_user",
            GroupName = groupName ?? string.Empty,
            Platform = PlatformToString(platform),
            UserId = userId ?? string.Empty,
        })?.Result ?? false;

    public bool UserInGroup(string userName, Platform platform, string groupName)
        => _host.GroupOp(new GroupRequest
        {
            Operation = "in_group",
            GroupName = groupName ?? string.Empty,
            Platform = PlatformToString(platform),
            UserName = userName ?? string.Empty,
        })?.Result ?? false;

    public bool UserIdInGroup(string userId, Platform platform, string groupName)
        => _host.GroupOp(new GroupRequest
        {
            Operation = "in_group",
            GroupName = groupName ?? string.Empty,
            Platform = PlatformToString(platform),
            UserId = userId ?? string.Empty,
        })?.Result ?? false;

    public List<GroupUser> UsersInGroup(string groupName)
    {
        var resp = _host.GroupOp(new GroupRequest
        {
            Operation = "list_members",
            GroupName = groupName ?? string.Empty,
        });
        if (resp is null)
        {
            return [];
        }
        var outList = new List<GroupUser>(resp.Members.Count);
        foreach (var m in resp.Members)
        {
            var disp = string.IsNullOrWhiteSpace(m.UserName) ? m.UserId : m.UserName;
            outList.Add(new GroupUser
            {
                Id = m.UserId,
                Type = m.Platform,
                Login = m.UserName,
                Username = disp,
            });
        }
        return outList;
    }

    public bool ActionExists(string actionName)
        => _host.BotControl(new BotControlRequest { Operation = "action_exists", Target = actionName ?? string.Empty })?.Result ?? false;

    public void EnableAction(string actionName)
        => _host.BotControl(new BotControlRequest { Operation = "set_action_enabled", Target = actionName ?? string.Empty, Enabled = true });

    public void DisableAction(string actionName)
        => _host.BotControl(new BotControlRequest { Operation = "set_action_enabled", Target = actionName ?? string.Empty, Enabled = false });

    public void EnableActionById(string actionId) => EnableAction(actionId);
    public void DisableActionById(string actionId) => DisableAction(actionId);

    public List<ActionData> GetActions()
    {
        var resp = _host.BotControl(new BotControlRequest { Operation = "list_actions" });
        if (resp is null)
        {
            return [];
        }
        var outList = new List<ActionData>(resp.Actions.Count);
        foreach (var a in resp.Actions)
        {
            _ = Guid.TryParse(a.Id, out var aid);
            _ = Guid.TryParse(a.QueueId, out var qid);
            outList.Add(new ActionData
            {
                Id = aid,
                Name = a.Name,
                Enabled = a.Enabled,
                Group = a.Group,
                Queue = string.IsNullOrWhiteSpace(a.QueueId) ? "default" : a.QueueId,
                QueueId = qid,
            });
        }
        return outList;
    }

    public void EnableCommand(string id)
        => _host.BotControl(new BotControlRequest { Operation = "set_command_enabled", Target = id ?? string.Empty, Enabled = true });

    public void DisableCommand(string id)
        => _host.BotControl(new BotControlRequest { Operation = "set_command_enabled", Target = id ?? string.Empty, Enabled = false });

    public List<CommandData> GetCommands()
    {
        var resp = _host.BotControl(new BotControlRequest { Operation = "list_commands" });
        if (resp is null)
        {
            return [];
        }
        var outList = new List<CommandData>(resp.Commands.Count);
        foreach (var c in resp.Commands)
        {
            _ = Guid.TryParse(c.Id, out var cid);
            var isRegex = string.Equals(c.MatchMode, "regex", StringComparison.OrdinalIgnoreCase);
            outList.Add(new CommandData
            {
                Id = cid,
                Name = c.Name,
                Enabled = c.Enabled,
                Group = c.Group,
                Mode = isRegex ? 2 : 0,
                Commands = isRegex ? [] : c.Triggers.ToList(),
                RegexCommand = isRegex ? (c.Triggers.FirstOrDefault() ?? string.Empty) : string.Empty,
                CaseSensitive = c.CaseSensitive,
            });
        }
        return outList;
    }

    public void CommandResetGlobalCooldown(string id)
        => _host.BotControl(new BotControlRequest { Operation = "command_reset_global_cooldown", Target = id ?? string.Empty });

    public void CommandRemoveGlobalCooldown(string id)
        => CommandResetGlobalCooldown(id);

    public void CommandAddToGlobalCooldown(string id, int seconds)
        => _host.BotControl(new BotControlRequest { Operation = "command_add_global_cooldown", Target = id ?? string.Empty, Value = seconds });

    public void CommandResetUserCooldown(string id, string userId, Platform platform)
        => _host.BotControl(new BotControlRequest
        {
            Operation = "command_reset_user_cooldown",
            Target = id ?? string.Empty,
            Platform = PlatformToString(platform),
            UserId = userId ?? string.Empty,
        });

    public void CommandRemoveUserCooldown(string id, string userId, Platform platform)
        => CommandResetUserCooldown(id, userId, platform);

    public void CommandAddToUserCooldown(string id, string userId, Platform platform, int seconds)
        => _host.BotControl(new BotControlRequest
        {
            Operation = "command_add_user_cooldown",
            Target = id ?? string.Empty,
            Platform = PlatformToString(platform),
            UserId = userId ?? string.Empty,
            Value = seconds,
        });

    public void CommandResetAllUserCooldowns(string id)
        => _host.BotControl(new BotControlRequest { Operation = "command_reset_all_user_cooldowns", Target = id ?? string.Empty });

    public void CommandRemoveAllUserCooldowns(string id)
        => CommandResetAllUserCooldowns(id);

    public void CommandSetGlobalCooldownDuration(string id, int seconds)
        => _host.BotControl(new BotControlRequest { Operation = "command_set_global_cooldown_duration", Target = id ?? string.Empty, Value = seconds });

    public void CommandSetUserCooldownDuration(string id, int seconds)
        => _host.BotControl(new BotControlRequest { Operation = "command_set_user_cooldown_duration", Target = id ?? string.Empty, Value = seconds });

    public void EnableTimer(string timerName)
        => _host.BotControl(new BotControlRequest { Operation = "set_timer_enabled", Target = timerName ?? string.Empty, Enabled = true });

    public void DisableTimer(string timerName)
        => _host.BotControl(new BotControlRequest { Operation = "set_timer_enabled", Target = timerName ?? string.Empty, Enabled = false });

    public void EnableTimerById(string timerId) => EnableTimer(timerId);
    public void DisableTimerById(string timerId) => DisableTimer(timerId);

    public bool GetTimerState(string timerId)
        => _host.BotControl(new BotControlRequest { Operation = "get_timer_state", Target = timerId ?? string.Empty })?.Result ?? false;

    public void SetTimerInterval(string timerId, int interval)
        => _host.BotControl(new BotControlRequest { Operation = "set_timer_interval", Target = timerId ?? string.Empty, Value = interval });

    public void PauseActionQueue(string name)
        => _host.BotControl(new BotControlRequest { Operation = "pause_queue", Target = name ?? string.Empty });

    public void ResumeActionQueue(string name, bool clear = false)
        => _host.BotControl(new BotControlRequest { Operation = "resume_queue", Target = name ?? string.Empty, Clear = clear });

    public void PauseAllActionQueues()
        => _host.BotControl(new BotControlRequest { Operation = "pause_all_queues" });

    public void ResumeAllActionQueues(bool clear = false)
        => _host.BotControl(new BotControlRequest { Operation = "resume_all_queues", Clear = clear });
}
