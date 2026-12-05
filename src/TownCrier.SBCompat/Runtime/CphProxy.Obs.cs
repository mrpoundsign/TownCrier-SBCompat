using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Towncrier.Plugin.V1;

namespace TownCrier.SBCompat.Runtime;

public sealed partial class CphProxy
{
    private OBSResponse? ObsCallRaw(string requestType, object? data, int connection = 0)
    {
        var json = data is null ? "{}" : JsonSerializer.Serialize(data);
        return _host.ObsCall(new OBSRequest
        {
            Operation = "raw",
            RequestType = requestType,
            RequestDataJson = json,
            Connection = connection,
        });
    }

    private OBSResponse? ObsCallStatus(string operation, int connection = 0)
        => _host.ObsCall(new OBSRequest
        {
            Operation = operation,
            Connection = connection,
        });

    private static JsonDocument? ParseObsJson(OBSResponse? resp)
    {
        if (resp is null || string.IsNullOrWhiteSpace(resp.ResponseDataJson))
        {
            return null;
        }
        try
        {
            return JsonDocument.Parse(resp.ResponseDataJson);
        }
        catch
        {
            return null;
        }
    }

    private static bool TryGetJsonBool(JsonElement el, string prop, out bool val)
    {
        if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var child))
        {
            if (child.ValueKind == JsonValueKind.True)
            {
                val = true;
                return true;
            }
            if (child.ValueKind == JsonValueKind.False)
            {
                val = false;
                return true;
            }
        }
        val = false;
        return false;
    }

    private static bool TryGetJsonInt(JsonElement el, string prop, out int val)
    {
        if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var child) && child.TryGetInt32(out val))
        {
            return true;
        }
        val = 0;
        return false;
    }

    private static string? TryGetJsonString(JsonElement el, string prop)
    {
        if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var child) && child.ValueKind == JsonValueKind.String)
        {
            return child.GetString();
        }
        return null;
    }

    private string ResolveObsSceneName(string? scene, int connection)
    {
        if (!string.IsNullOrWhiteSpace(scene))
        {
            return scene.Trim();
        }
        return ObsGetCurrentScene(connection);
    }

    private (string ContainerScene, int ItemId) ResolveObsSceneItem(string scene, string source, int connection)
    {
        var targetScene = ResolveObsSceneName(scene, connection);
        if (string.IsNullOrWhiteSpace(targetScene) || string.IsNullOrWhiteSpace(source))
        {
            return (string.Empty, 0);
        }

        using var idDoc = ParseObsJson(ObsCallRaw("GetSceneItemId", new { sceneName = targetScene, sourceName = source }, connection));
        if (idDoc is not null && TryGetJsonInt(idDoc.RootElement, "sceneItemId", out var directId) && directId > 0)
        {
            return (targetScene, directId);
        }

        using var listDoc = ParseObsJson(ObsCallRaw("GetSceneItemList", new { sceneName = targetScene }, connection));
        if (listDoc is not null &&
            listDoc.RootElement.TryGetProperty("sceneItems", out var itemsEl) &&
            itemsEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in itemsEl.EnumerateArray())
            {
                var name = TryGetJsonString(item, "sourceName");
                if (string.Equals(name, source, StringComparison.OrdinalIgnoreCase) &&
                    TryGetJsonInt(item, "sceneItemId", out var itemId) && itemId > 0)
                {
                    return (targetScene, itemId);
                }
                if (TryGetJsonBool(item, "isGroup", out var isGroup) && isGroup && !string.IsNullOrWhiteSpace(name))
                {
                    using var grpDoc = ParseObsJson(ObsCallRaw("GetGroupSceneItemList", new { sceneName = name }, connection));
                    if (grpDoc is not null &&
                        grpDoc.RootElement.TryGetProperty("sceneItems", out var grpItems) &&
                        grpItems.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var gItem in grpItems.EnumerateArray())
                        {
                            var gName = TryGetJsonString(gItem, "sourceName");
                            if (string.Equals(gName, source, StringComparison.OrdinalIgnoreCase) &&
                                TryGetJsonInt(gItem, "sceneItemId", out var gId) && gId > 0)
                            {
                                return (name, gId);
                            }
                        }
                    }
                }
            }
        }

        return (targetScene, 0);
    }

    private List<(string Name, int ItemId)> ListObsItemsInContainer(string requestType, string containerName, int connection)
    {
        var result = new List<(string, int)>();
        if (string.IsNullOrWhiteSpace(containerName))
        {
            return result;
        }
        using var doc = ParseObsJson(ObsCallRaw(requestType, new { sceneName = containerName }, connection));
        if (doc is null || !doc.RootElement.TryGetProperty("sceneItems", out var itemsEl) || itemsEl.ValueKind != JsonValueKind.Array)
        {
            return result;
        }
        foreach (var item in itemsEl.EnumerateArray())
        {
            var srcName = TryGetJsonString(item, "sourceName");
            if (!string.IsNullOrWhiteSpace(srcName) && TryGetJsonInt(item, "sceneItemId", out var id) && id > 0)
            {
                result.Add((srcName, id));
            }
        }
        return result;
    }

    public bool ObsIsConnected(int connection = 0)
        => ObsCallStatus("status", connection)?.Connected ?? false;

    public bool ObsConnect(int connection = 0)
        => ObsCallStatus("connect", connection)?.Connected ?? false;

    public void ObsDisconnect(int connection = 0)
        => ObsCallStatus("disconnect", connection);

    public int ObsGetConnectionByName(string name) => 0;

    public string ObsGetCurrentScene(int connection = 0)
    {
        var st = ObsCallStatus("status", connection);
        if (st is not null && !string.IsNullOrWhiteSpace(st.CurrentScene))
        {
            return st.CurrentScene;
        }
        using var doc = ParseObsJson(ObsCallRaw("GetCurrentProgramScene", null, connection));
        if (doc is null)
        {
            return string.Empty;
        }
        return TryGetJsonString(doc.RootElement, "currentProgramSceneName")
            ?? TryGetJsonString(doc.RootElement, "sceneName")
            ?? string.Empty;
    }

    public void ObsSetScene(string sceneName, int connection = 0)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            return;
        }
        ObsCallRaw("SetCurrentProgramScene", new { sceneName }, connection);
    }

    public bool ObsIsSourceVisible(string scene, string source, int connection = 0)
    {
        var (container, itemId) = ResolveObsSceneItem(scene, source, connection);
        if (itemId <= 0)
        {
            return false;
        }
        using var doc = ParseObsJson(ObsCallRaw("GetSceneItemEnabled", new { sceneName = container, sceneItemId = itemId }, connection));
        return doc is not null && TryGetJsonBool(doc.RootElement, "sceneItemEnabled", out var enabled) && enabled;
    }

    public void ObsSetSourceVisibility(string scene, string source, bool visible, int connection = 0)
        => ObsSetSourceVisibilityState(scene, source, visible ? 0 : 1, connection);

    public void ObsSetSourceVisibilityState(string scene, string source, int state, int connection = 0)
    {
        var (container, itemId) = ResolveObsSceneItem(scene, source, connection);
        if (itemId <= 0)
        {
            return;
        }
        bool desired;
        if (state == 0)
        {
            desired = true;
        }
        else if (state == 1)
        {
            desired = false;
        }
        else
        {
            using var doc = ParseObsJson(ObsCallRaw("GetSceneItemEnabled", new { sceneName = container, sceneItemId = itemId }, connection));
            var cur = doc is not null && TryGetJsonBool(doc.RootElement, "sceneItemEnabled", out var enabled) && enabled;
            desired = !cur;
        }
        ObsCallRaw("SetSceneItemEnabled", new { sceneName = container, sceneItemId = itemId, sceneItemEnabled = desired }, connection);
    }

    public void ObsShowSource(string scene, string source, int connection = 0)
        => ObsSetSourceVisibilityState(scene, source, 0, connection);

    public void ObsHideSource(string scene, string source, int connection = 0)
        => ObsSetSourceVisibilityState(scene, source, 1, connection);

    public string ObsGetSceneItemProperties(string scene, string source, int connection = 0)
    {
        var (container, itemId) = ResolveObsSceneItem(scene, source, connection);
        if (itemId <= 0)
        {
            return "{}";
        }
        return ObsCallRaw("GetSceneItemTransform", new { sceneName = container, sceneItemId = itemId }, connection)?.ResponseDataJson ?? "{}";
    }

    public void ObsHideSceneSources(string scene, int connection = 0)
    {
        var targetScene = ResolveObsSceneName(scene, connection);
        foreach (var (_, id) in ListObsItemsInContainer("GetSceneItemList", targetScene, connection))
        {
            ObsCallRaw("SetSceneItemEnabled", new { sceneName = targetScene, sceneItemId = id, sceneItemEnabled = false }, connection);
        }
    }

    public string ObsSetRandomSceneSourceVisible(string scene, int connection = 0)
    {
        var targetScene = ResolveObsSceneName(scene, connection);
        var items = ListObsItemsInContainer("GetSceneItemList", targetScene, connection);
        if (items.Count == 0)
        {
            return string.Empty;
        }
        var chosenIdx = Random.Shared.Next(items.Count);
        for (var i = 0; i < items.Count; i++)
        {
            ObsCallRaw("SetSceneItemEnabled", new { sceneName = targetScene, sceneItemId = items[i].ItemId, sceneItemEnabled = i == chosenIdx }, connection);
        }
        return items[chosenIdx].Name;
    }

    public List<string> ObsGetGroupSources(string scene, string groupName, int connection = 0)
        => ListObsItemsInContainer("GetGroupSceneItemList", groupName, connection).Select(x => x.Name).ToList();

    public void ObsHideGroupsSources(string scene, string groupName, int connection = 0)
    {
        foreach (var (_, id) in ListObsItemsInContainer("GetGroupSceneItemList", groupName, connection))
        {
            ObsCallRaw("SetSceneItemEnabled", new { sceneName = groupName, sceneItemId = id, sceneItemEnabled = false }, connection);
        }
    }

    public string ObsSetRandomGroupSourceVisible(string scene, string groupName, int connection = 0)
    {
        var items = ListObsItemsInContainer("GetGroupSceneItemList", groupName, connection);
        if (items.Count == 0)
        {
            return string.Empty;
        }
        var chosenIdx = Random.Shared.Next(items.Count);
        for (var i = 0; i < items.Count; i++)
        {
            ObsCallRaw("SetSceneItemEnabled", new { sceneName = groupName, sceneItemId = items[i].ItemId, sceneItemEnabled = i == chosenIdx }, connection);
        }
        return items[chosenIdx].Name;
    }

    private static string ResolveFilterTarget(string scene, string? source)
        => !string.IsNullOrWhiteSpace(source) ? source : scene;

    public bool ObsIsFilterEnabled(string scene, string filterName, int connection = 0)
        => ObsIsFilterEnabled(scene, string.Empty, filterName, connection);

    public bool ObsIsFilterEnabled(string scene, string source, string filterName, int connection = 0)
    {
        var target = ResolveFilterTarget(scene, source);
        if (string.IsNullOrWhiteSpace(target) || string.IsNullOrWhiteSpace(filterName))
        {
            return false;
        }
        using var doc = ParseObsJson(ObsCallRaw("GetSourceFilter", new { sourceName = target, filterName }, connection));
        return doc is not null && TryGetJsonBool(doc.RootElement, "filterEnabled", out var enabled) && enabled;
    }

    public void ObsSetFilterState(string scene, string filterName, int state, int connection = 0)
        => ObsSetFilterState(scene, string.Empty, filterName, state, connection);

    public void ObsSetFilterState(string scene, string source, string filterName, int state, int connection = 0)
    {
        var target = ResolveFilterTarget(scene, source);
        if (string.IsNullOrWhiteSpace(target) || string.IsNullOrWhiteSpace(filterName))
        {
            return;
        }
        bool desired;
        if (state == 0)
        {
            desired = true;
        }
        else if (state == 1)
        {
            desired = false;
        }
        else
        {
            desired = !ObsIsFilterEnabled(scene, source, filterName, connection);
        }
        ObsCallRaw("SetSourceFilterEnabled", new { sourceName = target, filterName, filterEnabled = desired }, connection);
    }

    public void ObsShowFilter(string scene, string filterName, int connection = 0)
        => ObsSetFilterState(scene, string.Empty, filterName, 0, connection);

    public void ObsShowFilter(string scene, string source, string filterName, int connection = 0)
        => ObsSetFilterState(scene, source, filterName, 0, connection);

    public void ObsHideFilter(string scene, string filterName, int connection = 0)
        => ObsSetFilterState(scene, string.Empty, filterName, 1, connection);

    public void ObsHideFilter(string scene, string source, string filterName, int connection = 0)
        => ObsSetFilterState(scene, source, filterName, 1, connection);

    public void ObsToggleFilter(string scene, string filterName, int connection = 0)
        => ObsSetFilterState(scene, string.Empty, filterName, 2, connection);

    public void ObsToggleFilter(string scene, string source, string filterName, int connection = 0)
        => ObsSetFilterState(scene, source, filterName, 2, connection);

    private List<string> ListObsFilterNames(string target, int connection)
    {
        var list = new List<string>();
        if (string.IsNullOrWhiteSpace(target))
        {
            return list;
        }
        using var doc = ParseObsJson(ObsCallRaw("GetSourceFilterList", new { sourceName = target }, connection));
        if (doc is null || !doc.RootElement.TryGetProperty("filters", out var arr) || arr.ValueKind != JsonValueKind.Array)
        {
            return list;
        }
        foreach (var item in arr.EnumerateArray())
        {
            var fname = TryGetJsonString(item, "filterName");
            if (!string.IsNullOrWhiteSpace(fname))
            {
                list.Add(fname);
            }
        }
        return list;
    }

    public void ObsHideScenesFilters(string scene, int connection = 0)
    {
        foreach (var fname in ListObsFilterNames(scene, connection))
        {
            ObsSetFilterState(scene, string.Empty, fname, 1, connection);
        }
    }

    public void ObsHideSourcesFilters(string scene, string source, int connection = 0)
    {
        var target = ResolveFilterTarget(scene, source);
        foreach (var fname in ListObsFilterNames(target, connection))
        {
            ObsSetFilterState(scene, source, fname, 1, connection);
        }
    }

    public void ObsSetRandomFilterState(string scene, int state, int connection = 0)
        => ObsSetRandomFilterState(scene, string.Empty, state, connection);

    public void ObsSetRandomFilterState(string scene, string source, int state, int connection = 0)
    {
        var target = ResolveFilterTarget(scene, source);
        var names = ListObsFilterNames(target, connection);
        if (names.Count == 0)
        {
            return;
        }
        var picked = names[Random.Shared.Next(names.Count)];
        ObsSetFilterState(scene, source, picked, state, connection);
    }

    public void ObsSetSourceMuteState(string scene, string source, int state, int connection = 0)
    {
        var inputName = ResolveFilterTarget(scene, source);
        if (string.IsNullOrWhiteSpace(inputName))
        {
            return;
        }
        if (state == 0)
        {
            ObsCallRaw("SetInputMute", new { inputName, inputMuted = true }, connection);
        }
        else if (state == 1)
        {
            ObsCallRaw("SetInputMute", new { inputName, inputMuted = false }, connection);
        }
        else
        {
            ObsCallRaw("ToggleInputMute", new { inputName }, connection);
        }
    }

    public void ObsSourceMute(string scene, string source, int connection = 0)
        => ObsSetSourceMuteState(scene, source, 0, connection);

    public void ObsSourceUnMute(string scene, string source, int connection = 0)
        => ObsSetSourceMuteState(scene, source, 1, connection);

    public void ObsSourceMuteToggle(string scene, string source, int connection = 0)
        => ObsSetSourceMuteState(scene, source, 2, connection);

    public void ObsSetMute(string inputName, bool muted, int connection = 0)
        => ObsCallRaw("SetInputMute", new { inputName, inputMuted = muted }, connection);

    public void ObsSetGdiText(string scene, string source, string text, int connection = 0)
        => ObsCallRaw("SetInputSettings", new
        {
            inputName = ResolveFilterTarget(scene, source),
            inputSettings = new { text = text ?? string.Empty },
            overlay = true,
        }, connection);

    public void ObsSetBrowserSource(string scene, string source, string url, int connection = 0)
        => ObsCallRaw("SetInputSettings", new
        {
            inputName = ResolveFilterTarget(scene, source),
            inputSettings = new { url = url ?? string.Empty },
            overlay = true,
        }, connection);

    public void ObsSetImageSourceFile(string scene, string source, string file, int connection = 0)
        => ObsCallRaw("SetInputSettings", new
        {
            inputName = ResolveFilterTarget(scene, source),
            inputSettings = new { file = file ?? string.Empty },
            overlay = true,
        }, connection);

    public void ObsSetMediaSourceFile(string scene, string source, string file, int connection = 0)
        => ObsCallRaw("SetInputSettings", new
        {
            inputName = ResolveFilterTarget(scene, source),
            inputSettings = new { local_file = file ?? string.Empty },
            overlay = true,
        }, connection);

    public void ObsSetColorSourceColor(string scene, string source, string hexColor, int connection = 0)
    {
        var color = ObsConvertColorHex(hexColor);
        ObsCallRaw("SetInputSettings", new
        {
            inputName = ResolveFilterTarget(scene, source),
            inputSettings = new { color },
            overlay = true,
        }, connection);
    }

    public void ObsSetColorSourceColor(string scene, string source, int a, int r, int g, int b, int connection = 0)
    {
        var color = ObsConvertRgb(a, r, g, b);
        ObsCallRaw("SetInputSettings", new
        {
            inputName = ResolveFilterTarget(scene, source),
            inputSettings = new { color },
            overlay = true,
        }, connection);
    }

    public void ObsSetColorSourceRandomColor(string scene, string source, int connection = 0)
        => ObsSetColorSourceColor(scene, source, 255, Random.Shared.Next(256), Random.Shared.Next(256), Random.Shared.Next(256), connection);

    public void ObsMediaPlay(string scene, string source, int connection = 0) => ObsSetMediaState(scene, source, 0, connection);
    public void ObsMediaPause(string scene, string source, int connection = 0) => ObsSetMediaState(scene, source, 1, connection);
    public void ObsMediaRestart(string scene, string source, int connection = 0) => ObsSetMediaState(scene, source, 2, connection);
    public void ObsMediaStop(string scene, string source, int connection = 0) => ObsSetMediaState(scene, source, 3, connection);
    public void ObsMediaNext(string scene, string source, int connection = 0) => ObsSetMediaState(scene, source, 4, connection);
    public void ObsMediaPrevious(string scene, string source, int connection = 0) => ObsSetMediaState(scene, source, 5, connection);

    public void ObsSetMediaState(string scene, string source, int state, int connection = 0)
    {
        var mediaAction = state switch
        {
            1 => "OBS_WEBSOCKET_MEDIA_INPUT_ACTION_PAUSE",
            2 => "OBS_WEBSOCKET_MEDIA_INPUT_ACTION_RESTART",
            3 => "OBS_WEBSOCKET_MEDIA_INPUT_ACTION_STOP",
            4 => "OBS_WEBSOCKET_MEDIA_INPUT_ACTION_NEXT",
            5 => "OBS_WEBSOCKET_MEDIA_INPUT_ACTION_PREVIOUS",
            _ => "OBS_WEBSOCKET_MEDIA_INPUT_ACTION_PLAY",
        };
        ObsCallRaw("TriggerMediaInputAction", new { inputName = ResolveFilterTarget(scene, source), mediaAction }, connection);
    }

    public bool ObsIsRecording(int connection = 0)
    {
        using var doc = ParseObsJson(ObsCallRaw("GetRecordStatus", null, connection));
        return doc is not null && TryGetJsonBool(doc.RootElement, "outputActive", out var active) && active;
    }

    public void ObsStartRecording(int connection = 0) => ObsCallRaw("StartRecord", null, connection);
    public void ObsStopRecording(int connection = 0) => ObsCallRaw("StopRecord", null, connection);
    public void ObsPauseRecording(int connection = 0) => ObsCallRaw("PauseRecord", null, connection);
    public void ObsResumeRecording(int connection = 0) => ObsCallRaw("ResumeRecord", null, connection);

    public bool ObsCreateRecordChapter(string chapterName, int connection = 0)
        => ObsCallRaw("CreateRecordChapter", new { chapterName = chapterName ?? string.Empty }, connection) is not null;

    public bool ObsIsStreaming(int connection = 0)
    {
        using var doc = ParseObsJson(ObsCallRaw("GetStreamStatus", null, connection));
        return doc is not null && TryGetJsonBool(doc.RootElement, "outputActive", out var active) && active;
    }

    public void ObsStartStreaming(int connection = 0) => ObsCallRaw("StartStream", null, connection);
    public void ObsStopStreaming(int connection = 0) => ObsCallRaw("StopStream", null, connection);

    public void ObsReplayBufferStart(int connection = 0) => ObsCallRaw("StartReplayBuffer", null, connection);
    public void ObsReplayBufferStop(int connection = 0) => ObsCallRaw("StopReplayBuffer", null, connection);
    public void ObsReplayBufferSave(int connection = 0) => ObsCallRaw("SaveReplayBuffer", null, connection);

    public void ObsSetReplayBufferState(int state, int connection = 0)
    {
        var reqType = state switch
        {
            0 => "StartReplayBuffer",
            1 => "StopReplayBuffer",
            _ => "ToggleReplayBuffer",
        };
        ObsCallRaw(reqType, null, connection);
    }

    public bool ObsTakeScreenshot(string source, string path, int quality = -1, int connection = 0)
    {
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(path))
        {
            return false;
        }
        var ext = Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(ext))
        {
            ext = "png";
        }
        var resp = ObsCallRaw("SaveSourceScreenshot", new
        {
            sourceName = source,
            imageFormat = ext,
            imageFilePath = path,
            imageCompressionQuality = quality,
        }, connection);
        return resp is not null;
    }

    public string ObsSendRaw(string requestType, string data, int connection = 0)
    {
        if (string.IsNullOrWhiteSpace(requestType))
        {
            return "{}";
        }
        var resp = _host.ObsCall(new OBSRequest
        {
            Operation = "raw",
            RequestType = requestType,
            RequestDataJson = string.IsNullOrWhiteSpace(data) ? "{}" : data,
            Connection = connection,
        });
        return resp is null || string.IsNullOrWhiteSpace(resp.ResponseDataJson) ? "{}" : resp.ResponseDataJson;
    }

    public string ObsSendBatchRaw(string data, bool haltOnFailure = false, int executionType = 0, int connection = 0)
    {
        if (string.IsNullOrWhiteSpace(data))
        {
            return "[]";
        }
        JsonNode? parsed;
        try
        {
            parsed = JsonNode.Parse(data);
        }
        catch
        {
            return "[]";
        }
        if (parsed is not JsonArray reqArray)
        {
            return "[]";
        }

        var results = new JsonArray();
        foreach (var entry in reqArray)
        {
            if (entry is not JsonObject reqObj)
            {
                continue;
            }
            var reqType = reqObj["requestType"]?.GetValue<string>() ?? string.Empty;
            var reqDataJson = reqObj["requestData"]?.ToJsonString() ?? "{}";
            if (string.IsNullOrWhiteSpace(reqType))
            {
                if (haltOnFailure)
                {
                    break;
                }
                continue;
            }
            var resp = _host.ObsCall(new OBSRequest
            {
                Operation = "raw",
                RequestType = reqType,
                RequestDataJson = reqDataJson,
                Connection = connection,
            });
            var ok = resp is not null;
            JsonNode? respNode = null;
            if (ok && !string.IsNullOrWhiteSpace(resp!.ResponseDataJson))
            {
                try
                {
                    respNode = JsonNode.Parse(resp.ResponseDataJson);
                }
                catch
                {
                    respNode = null;
                }
            }
            results.Add(new JsonObject
            {
                ["requestType"] = reqType,
                ["requestStatus"] = new JsonObject { ["result"] = ok },
                ["responseData"] = respNode,
            });
            if (!ok && haltOnFailure)
            {
                break;
            }
        }
        return results.ToJsonString();
    }
}
