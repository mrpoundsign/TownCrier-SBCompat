using Streamer.bot.Common.Events;
using Towncrier.Plugin.V1;

namespace TownCrier.SBCompat.Runtime;

public interface IHostBridge
{
    void Log(LogLevel level, string message);
    void SendChat(SendChatRequest request);
    void Moderate(ModerateRequest request);
    bool TryGetVar(VarScope scope, string platform, string userId, string key, out ActionValue? value);
    void SetVar(VarScope scope, string platform, string userId, string key, ActionValue? value, bool delete);
    void Speak(SpeakRequest request);
    void OverlayBroadcast(string eventName, string jsonPayload);
    void EmitTrigger(string triggerId, ActionArgs args);
    void RunBotAction(string actionIdOrName, ActionArgs args, bool runImmediately);
    OBSResponse? ObsCall(OBSRequest request);
    double PlaySound(PlaySoundRequest request);
    GroupResponse? GroupOp(GroupRequest request);
    ListVarsResponse? ListVars(ListVarsRequest request);
    PlatformActionResponse? PlatformAction(PlatformActionRequest request);
    BotControlResponse? BotControl(BotControlRequest request);
}
