using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_WEBGL && !UNITY_EDITOR
using TTSDK;
#endif

// 广告平台枚举：只保留抖音小游戏（TopOn 聚合 / 微信小游戏已移除）
public enum AdPlatformType
{
    [InspectorName("抖音小游戏")]
    TickTok,
}


/// <summary>
/// 广告管理
/// </summary>
public class AdManager : MonoBehaviour
{
   // public GameObject aaa;

    private static AdManager instance;

    /// <summary>
    /// 全局唯一实例。
    /// 这里用属性而不是裸静态字段：初始场景 Loadscreen 是「additive 加载 Master → 再卸载自己」的流程，
    /// 一旦静态字段指向的物体被场景卸载销毁，属性会自动重新找一个，避免 Instance 悄悄变成 null。
    /// </summary>
    public static AdManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<AdManager>();
            }

            return instance;
        }
    }

    [Header("平台")]
    public AdPlatformType adPlatformType = AdPlatformType.TickTok;
    [Header("小游戏ID")]
    public string AppId;
    [Header("激励视频广告位")]
    public List<string> videoAdIdList = new();
    [Header("插屏广告位")]

    public List<string> interAdIdList = new();
    private IAdPlatform platFormIns = null;
    private float lastAdClickTime;

    [Header("插屏广告策略")]
    [Tooltip("进入下一关 / 重新开始后延迟多少秒尝试展示插屏广告")]
    public float interstitialDelay = 1.2f;
    [Tooltip("两次插屏广告尝试之间的最小间隔（秒）。抖音 SDK 本身要求两次展示间隔≥30 秒")]
    public float interstitialMinInterval = 40f;
    [Tooltip("广告模块启动后的保护时间（秒）。抖音 SDK 要求启动 15 秒内不能展示插屏")]
    public float interstitialStartupProtection = 15f;

    private float _startupTime;
    private float _lastInterstitialTryTime = -999f;
    private Coroutine _interstitialRoutine;
    private int _awakeFrame;
    private bool _ignoredInitialSceneLoad;

     void Awake()
    {
        if (instance != null && instance != this)
        {
            // 已经有一个实例了（通常是初始场景里的那个），本场景内的重复实例直接销毁，
            // 避免广告平台被初始化两次。
            // 先 enabled=false：Destroy 是延迟到帧末执行的，不禁用的话本帧 Start() 仍会跑，
            // 会把 TT.InitSDK 和广告平台再初始化一遍。
            enabled = false;
            Destroy(gameObject);
            return;
        }

        instance = this;

        // 关键：LoadscreenScene 用 LoadSceneAsync(1, Additive) 加载 Master，随后 UnloadSceneAsync(0)
        // 卸载初始场景。AdManager 如果留在初始场景里，会跟着一起被销毁，静态 Instance 变成
        // 「已销毁对象」（Unity 里 == null 为 true），点广告时就报「场景里没有 AdManager」。
        // 所以这里把它移到根节点并设为跨场景常驻。
        if (transform.parent != null)
        {
            transform.SetParent(null, true);
        }

        if (transform.root == transform)
        {
            DontDestroyOnLoad(gameObject);
            Debug.Log("[广告] AdManager 已设为跨场景常驻");
        }
        else
        {
            Debug.LogWarning("[广告] AdManager 不在根节点，无法跨场景常驻，切换场景后广告可能失效");
        }

        _startupTime = Time.realtimeSinceStartup;
        _awakeFrame = Time.frameCount;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this)
            instance = null;
    }

    private void Start()
    {
        // 抖音小游戏 SDK 初始化（WebGL 真机环境；编辑器下 TTSDK 为 mock，不需要初始化）
        InitTTSdk();

        if (this.AppId == "")
        {
            Debug.LogWarning("请填写APPID");
        }
        
        if (this.videoAdIdList == null || this.videoAdIdList.Count == 0)
        {
            Debug.LogWarning("视频广告位ID列表为空, 将使用默认广告位");
        }

        if (this.interAdIdList == null || this.interAdIdList.Count == 0)
        {
            Debug.LogWarning("插屏广告位ID列表为空, 将使用默认广告位");
        }

        // 只保留抖音小游戏平台（TTSDK / TikTokPlatform）
        platFormIns = new TikTokPlatform(this.AppId, this.GetRandVideoAdId(), this.GetRandScreenAdId());
        
        // 添加广告平台初始化检查
        if (this.platFormIns == null)
        {
            Debug.LogError($"未初始化广告平台：{this.adPlatformType}");
        }
        else
        {
            Debug.Log($"[广告] 平台已就绪：抖音小游戏，激励视频={this.GetRandVideoAdId()}，插屏={this.GetRandScreenAdId()}");
        }
        
        this.lastAdClickTime = Time.time;

        // 初始场景不会走 OnSceneLoaded 的切关逻辑，这里兜底把广告入口按钮置顶
        FixAdButtonLayers();
    }

    /// <summary>
    /// 把广告 / 侧边栏入口按钮移到所在 Canvas 的最上层，避免被全屏透明遮罩（如 Tutorial）抢走点击。
    /// </summary>
    private static void FixAdButtonLayers()
    {
        MoveToTop("jiliBtn");
        MoveToTop("cebianBtn");
    }

    private static void MoveToTop(string objectName)
    {
        GameObject go = GameObject.Find(objectName);
        if (go == null || go.transform.parent == null)
            return;

        if (go.transform.GetSiblingIndex() != go.transform.parent.childCount - 1)
        {
            go.transform.SetAsLastSibling();
            Debug.Log($"[广告] 已将 {objectName} 移到最上层，避免被全屏遮罩拦截点击");
        }
    }

    private void InitTTSdk()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            // OnTTContainerInitCallback 的签名是 void Invoke(int code, ContainerEnv env)
            TT.InitSDK((code, env) =>
            {
                if (code == 0)
                {
                    Debug.Log("[抖音SDK] 初始化完成");
                }
                else
                {
                    // 1 = SDK 版本不支持，2 = 引擎版本不支持
                    Debug.LogWarning($"[抖音SDK] 初始化失败，错误码 {code}");
                }
            });
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[抖音SDK] 初始化异常（不影响广告接口调用）：{e.Message}");
        }
#endif
    }


    /// <summary>
    /// 播放插屏广告
    /// </summary>
    public void ShowInterstitialAd()
    {
        _lastInterstitialTryTime = Time.realtimeSinceStartup;
#if UNITY_EDITOR
        Debug.Log("[广告] 编辑器环境模拟展示插屏广告");
#else
        if (this.platFormIns == null)
        {
            Debug.LogError("[广告] 广告平台实例未初始化，无法展示插屏广告");
            return;
        }
        Debug.Log("[广告] 展示插屏广告");
        this.platFormIns.ShowInterstitialAd(this.GetRandScreenAdId());
#endif
    }

    /// <summary>
    /// 关卡切换（通关后进入下一关 / 失败后重新开始）时，在合适时机展示插屏广告。
    /// 抖音 SDK 限制：启动 15 秒内不展示、两次展示间隔不少于 30 秒，这里由 AdManager 统一节流。
    /// </summary>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 每次加载场景后都把广告入口按钮重新置顶（场景重载后层级会恢复成 prefab 默认顺序）
        FixAdButtonLayers();

        // 忽略 AdManager 所在初始场景的加载事件，只在之后的切关 / 重载时展示
        if (!_ignoredInitialSceneLoad && Time.frameCount <= _awakeFrame)
        {
            _ignoredInitialSceneLoad = true;
            return;
        }

        if (mode != LoadSceneMode.Single)
            return;

        if (_interstitialRoutine != null)
            StopCoroutine(_interstitialRoutine);
        _interstitialRoutine = StartCoroutine(ShowInterstitialAfterDelay());
    }

    private IEnumerator ShowInterstitialAfterDelay()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, interstitialDelay));
        _interstitialRoutine = null;

        if (Time.realtimeSinceStartup - _startupTime < interstitialStartupProtection)
        {
            Debug.Log("[广告] 广告模块启动 15 秒内不展示插屏广告，本次跳过");
            yield break;
        }

        if (Time.realtimeSinceStartup - _lastInterstitialTryTime < interstitialMinInterval)
        {
            Debug.Log("[广告] 距离上次插屏广告间隔不足，本次跳过");
            yield break;
        }

        ShowInterstitialAd();
    }

    /// <summary>
    /// 跳转场景
    /// </summary>
    /// <param name="onSuccess">成功回调</param>
    /// <param name="onFail">失败回调</param>
    public void NavigateToScene(Action onSuccess = null, Action<string> onFail = null)
    {
        if (this.platFormIns == null)
        {
            Debug.LogError("广告平台实例未初始化，无法跳转场景");
            onFail?.Invoke("广告平台实例未初始化");
            return;
        }
        
        try
        {
            this.platFormIns.NavigateToScene(onSuccess, onFail);
        }
        catch (Exception e)
        {
            Debug.LogError($"跳转场景时发生异常：{e.Message}");
            onFail?.Invoke($"跳转场景时发生异常：{e.Message}");
        }
    }
    public void ShareGame(Action<bool> callBack = null)
    {
        this.platFormIns?.ShareGame(callBack);
    }

    /// <summary>
    /// 播放激励视频广告
    /// </summary>
    /// <param name="onSuccess">成功回调</param>
    /// <param name="onFail">失败回调</param>
    public void ShowRewardedVideoAd(Action onSuccess, Action<string> onFail)
    {
        if (!this.CheckTimeLimit())
        {
            onFail?.Invoke("广告点击过于频繁，请稍后再试");
            return;
        }
        
        if (this.platFormIns == null)
        {
            Debug.LogError("广告平台实例未初始化，无法显示广告");
            onFail?.Invoke("广告平台实例未初始化");
            return;
        }
        
        try
        {
            this.platFormIns.ShowRewardedVideoAd(this.GetRandVideoAdId(), onSuccess, onFail);
        }
        catch (Exception e)
        {
            Debug.LogError($"显示广告时发生异常：{e.Message}");
            onFail?.Invoke($"显示广告时发生异常：{e.Message}");
        }
    }


    // 随机取一个激励视频广告位ID
    private string GetRandVideoAdId()
    {
        if (this.videoAdIdList.Count == 0)
        {
            Debug.LogWarning("videoAdIdList is empty, using default ad id");
            return "f32bf9970ah83mq1kg"; // 默认广告ID，防止空字符串
        }
        int index = UnityEngine.Random.Range(0, this.videoAdIdList.Count);
        return this.videoAdIdList[index];
    }

    // 随机取一个插屏广告位ID
    private string GetRandScreenAdId()
    {
        if (this.interAdIdList.Count == 0)
        {
            Debug.LogWarning("interAdIdList is empty, using default ad id");
            return "dk217ga5e5b48uo4gh"; // 默认广告ID，防止空字符串
        }
        int index = UnityEngine.Random.Range(0, this.interAdIdList.Count);
        return this.interAdIdList[index];
    }

    // 限制 0.5 秒内广告只能触发一次
    private bool CheckTimeLimit()
    {
        if (Time.time - lastAdClickTime < 0.5f)
        {
            Debug.LogWarning("广告点击过于频繁，请稍后再试。");
            return false;
        }
        lastAdClickTime = Time.time;
        return true;
    }
}
