using System.Collections.Generic;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using TTSDK;
#endif

/// <summary>
/// 抖音小游戏自定义分析数据上报封装（替代已移除的 AppMetrica / Facebook / AppsFlyer）。
/// 使用前需在抖音小游戏管理后台「数据分析 - 事件分析」创建同名事件与字段。
/// </summary>
public static class DouyinAnalytics
{
    public static void ReportEvent(string eventName, Dictionary<string, object> data)
    {
        if (string.IsNullOrEmpty(eventName))
            return;

#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            var param = new Dictionary<string, object>();
            if (data != null)
            {
                foreach (var kv in data)
                    param[kv.Key] = kv.Value;
            }
            TT.ReportAnalytics<object>(eventName, param);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[抖音分析] 上报事件「{eventName}」失败：{e.Message}");
        }
#else
        // 编辑器 / 非抖音小游戏平台：只打日志，不调用抖音接口
        Debug.Log($"[抖音分析] 事件 {eventName}（{data?.Count ?? 0} 个字段，编辑器/非抖音平台仅本地日志）");
#endif
    }
}
