using System;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Alife.Framework;

namespace Suran.DailyReport;

/// <summary>
/// 反射调用宿主里已加载的 Suran.QChat，共用它的连接发动作；没装/没启用就返回 null，调用方退回自己的独立连接。
/// 只按类型名在当前角色的实例里找，不加载 Suran.QChat 程序集、不缓存 Type，重载 QChat 不会连带卸载本插件。
/// </summary>
static class SharedQChatBridge
{
    const string QChatTypeName = "Suran.QChat.QChatService";

    /// <summary>已探测到的共享客户端；null 表示没有可用的 Suran.QChat 连接。</summary>
    public static object? FindClient(ChatActivity activity)
    {
        if (activity == null)
            return null;

        try
        {
            foreach (object instance in activity.Container.Instances)
            {
                if (instance.GetType().FullName != QChatTypeName)
                    continue;
                return instance.GetType().GetProperty("PrimaryClient", BindingFlags.Public | BindingFlags.Instance)
                    ?.GetValue(instance);
            }
        }
        catch (Exception)
        {
            // 反射失败一律当作没有共享连接，调用方照旧用独立连接
        }
        return null;
    }

    /// <summary>用共享连接发动作，返回原始响应 JSON；失败抛异常由调用方处理或退回独立连接。</summary>
    public static async Task<string> CallRawAsync(object client, string action, JsonObject parameters)
    {
        MethodInfo? callRawMethod = client.GetType().GetMethod("CallActionRawAsync", BindingFlags.Public | BindingFlags.Instance);
        if (callRawMethod == null)
            throw new InvalidOperationException("Suran.QChat 的 CallActionRawAsync 不可用");
        object? task = callRawMethod.Invoke(client, new object?[] { action, parameters.DeepClone() });
        if (task is not Task<string> stringTask)
            throw new InvalidOperationException("Suran.QChat 的动作调用返回类型不匹配");
        return await stringTask;
    }
}
