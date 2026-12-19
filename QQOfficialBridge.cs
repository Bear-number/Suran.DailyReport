using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using Alife.Foundation;
using Alife.Framework;

namespace Suran.DailyReport;

/// <summary>
/// 反射调用宿主里已加载的 Suran.QQ（QQ 接入 / 官方机器人插件）：发群文本、发群图片、读通讯录与消息缓存。
/// 不声明对 Suran.QQ 的依赖；插件没装或没启用时返回 null，调用方退回 OneBot 协议端。
/// </summary>
static class QQOfficialBridge
{
    const string ModuleTypeName = "Suran.QQ.QQModule";

    static Type? moduleType;
    static PropertyInfo? configurationProperty;
    static PropertyInfo? dataFolderProperty;
    static MethodInfo? sendTextMethod;
    static MethodInfo? sendMediaMethod;
    static bool probed;

    public sealed record OfficialMessage(string MessageId, string SenderId, string SenderName, string Text, DateTime Time);

    /// <summary>当前角色已加载的 Suran.QQ.QQModule 实例；没装或没启用返回 null。</summary>
    public static object? FindModule(ChatActivity activity)
    {
        if (activity == null)
        {
            return null;
        }
        try
        {
            if (!probed)
            {
                moduleType = Type.GetType(ModuleTypeName + ", Suran.QQ", throwOnError: false);
                if (moduleType == null)
                {
                    foreach (object instance in activity.Container.Instances)
                    {
                        Type type = instance.GetType();
                        if (type.FullName == ModuleTypeName)
                        {
                            moduleType = type;
                            break;
                        }
                    }
                }
                if (moduleType != null)
                {
                    configurationProperty = moduleType.GetProperty("Configuration", BindingFlags.Public | BindingFlags.Instance);
                    sendTextMethod = moduleType.GetMethod("QQSendText", BindingFlags.Public | BindingFlags.Instance);
                    sendMediaMethod = moduleType.GetMethod("QQSendMedia", BindingFlags.Public | BindingFlags.Instance);
                    Type? configType = configurationProperty?.PropertyType;
                    dataFolderProperty = configType?.GetProperty("DataFolder", BindingFlags.Public | BindingFlags.Instance);
                }
                probed = true;
            }
            if (moduleType == null || sendTextMethod == null || sendMediaMethod == null)
            {
                return null;
            }
            foreach (object instance in activity.Container.Instances)
            {
                if (moduleType.IsInstanceOfType(instance))
                {
                    return instance;
                }
            }
        }
        catch (Exception)
        {
            // 反射失败一律当作没有官方机器人插件，调用方走 OneBot
        }
        return null;
    }

    public static async Task SendTextAsync(object module, string groupOpenId, string text)
    {
        try
        {
            Task task = (Task)sendTextMethod!.Invoke(module, new object?[]
            {
                groupOpenId, text, "group", "", "", "", "", "", "", false
            })!;
            await task;
        }
        catch (TargetInvocationException invocationError) when (invocationError.InnerException != null)
        {
            throw invocationError.InnerException;
        }
    }

    public static async Task SendImageAsync(object module, string groupOpenId, string imagePath)
    {
        try
        {
            Task task = (Task)sendMediaMethod!.Invoke(module, new object?[]
            {
                groupOpenId, "image", imagePath, "", "group"
            })!;
            await task;
        }
        catch (TargetInvocationException invocationError) when (invocationError.InnerException != null)
        {
            throw invocationError.InnerException;
        }
    }

    /// <summary>Suran.QQ 的数据目录（默认 Storage/QQOfficial），下面有 identities.json 与 messages/。</summary>
    public static string DataFolderPath(object module)
    {
        object? config = configurationProperty?.GetValue(module);
        string folder = dataFolderProperty?.GetValue(config) as string ?? "";
        return Path.Combine(AlifePath.StorageFolderPath, folder.Trim().Length > 0 ? folder.Trim() : "QQOfficial");
    }

    /// <summary>通讯录里已知的群：group_openid → 群名。</summary>
    public static Dictionary<string, string> ReadGroups(object module)
    {
        Dictionary<string, string> groups = new(StringComparer.OrdinalIgnoreCase);
        try
        {
            string path = Path.Combine(DataFolderPath(module), "identities.json");
            if (!File.Exists(path))
            {
                return groups;
            }
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            if (document.RootElement.TryGetProperty("groups", out JsonElement items) == false
                || items.ValueKind != JsonValueKind.Array)
            {
                return groups;
            }
            foreach (JsonElement item in items.EnumerateArray())
            {
                string openid = item.TryGetProperty("group_openid", out JsonElement openidElement)
                    && openidElement.ValueKind == JsonValueKind.String ? openidElement.GetString() ?? "" : "";
                string name = item.TryGetProperty("name", out JsonElement nameElement)
                    && nameElement.ValueKind == JsonValueKind.String ? nameElement.GetString() ?? "" : "";
                if (openid.Length > 0)
                {
                    groups[openid] = name.Length > 0 ? name : openid;
                }
            }
        }
        catch (Exception)
        {
            // 通讯录读坏了按空处理，调用方退回 openid
        }
        return groups;
    }

    public static string ReadGroupName(object module, string groupOpenId)
    {
        Dictionary<string, string> groups = ReadGroups(module);
        return groups.TryGetValue(groupOpenId, out string name) ? name : "";
    }

    /// <summary>读 Suran.QQ 落盘的某群最近 24 小时收到的消息（按时间从旧到新）。</summary>
    public static List<OfficialMessage> ReadMessages(object module, string groupOpenId)
    {
        List<OfficialMessage> result = new();
        string safe = new(groupOpenId.Where(char.IsAsciiLetterOrDigit).ToArray());
        string path = Path.Combine(DataFolderPath(module), "messages", "group_" + safe + ".jsonl");
        Dictionary<string, OfficialMessage> byId = new(StringComparer.Ordinal);
        foreach (string file in new[] { path + ".1", path })
        {
            if (!File.Exists(file))
            {
                continue;
            }
            try
            {
                foreach (string line in File.ReadLines(file))
                {
                    if (line.Length == 0)
                    {
                        continue;
                    }
                    try
                    {
                        using JsonDocument document = JsonDocument.Parse(line);
                        JsonElement item = document.RootElement;
                        string text = Text(item, "Text");
                        if (text.Length == 0)
                        {
                            continue;
                        }
                        string messageId = Text(item, "MessageId");
                        string senderId = Text(item, "SenderId");
                        string senderName = Text(item, "SenderName");
                        if (DateTime.TryParse(Text(item, "Time"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime time) == false)
                        {
                            continue;
                        }
                        if ((DateTime.Now - time).TotalHours > 24)
                        {
                            continue;
                        }
                        string key = messageId.Length > 0
                            ? messageId
                            : senderId + "_" + time.ToString("o", CultureInfo.InvariantCulture) + "_" + text.Length;
                        byId[key] = new OfficialMessage(messageId, senderId, senderName, text, time);
                    }
                    catch (JsonException)
                    {
                        // 单行解析不了就跳过
                    }
                }
            }
            catch (IOException)
            {
                // 文件正在轮转时读不到就跳过
            }
        }
        result = byId.Values.OrderBy(message => message.Time).ToList();
        return result;
    }

    /// <summary>把 openid 之类没有数字 id 的标识折成稳定的正整数，供只认 long 的统计/头像映射当键。</summary>
    public static long StableId(string openId)
    {
        ulong hash = 14695981039346656037UL;
        foreach (char ch in openId ?? "")
        {
            hash ^= ch;
            hash *= 1099511628211UL;
        }
        long value = (long)(hash & 0x7FFFFFFFFFFFFFFFUL);
        return value == 0 ? 1 : value;
    }

    static string Text(JsonElement item, string name)
    {
        if (item.ValueKind != JsonValueKind.Object || item.TryGetProperty(name, out JsonElement value) == false)
        {
            return "";
        }
        return value.ValueKind == JsonValueKind.String ? (value.GetString() ?? "").Trim() : "";
    }
}
