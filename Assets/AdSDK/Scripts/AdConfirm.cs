using System;
using D2D.Databases;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 抖音激励视频广告弹窗：点击“确认”观看激励视频，完整看完后发放对应奖励（默认金币 +100）。
/// 也可以调用 <see cref="Show"/> 传入自定义回调 / 金币数量复用该弹窗。
/// </summary>
public class AdConfirm : MonoBehaviour
{
    private static AdConfirm instance;

    [SerializeField] private Button btnClose;
    [SerializeField] private Button btnConfirm;

    [Tooltip("完整观看激励视频后发放的金币数量，0 表示只执行回调、不发金币")]
    [SerializeField] private int rewardCoins = 100;

    private Action onCompleted;
    private bool _initialized;
    private float _lastRequestTime = -10f;

    /// <summary>
    /// 显示激励视频确认弹窗。
    /// </summary>
    /// <param name="callBack">完整观看广告后的额外回调（可为空）。</param>
    /// <param name="coins">本次奖励的金币数量；不传则使用 Inspector 上配置的 rewardCoins。</param>
    public static void Show(Action callBack, int? coins = null)
    {
        if (instance == null)
        {
            instance = FindObjectOfType<AdConfirm>(true);
        }

        if (instance == null)
        {
            // 加载 AdConfirm 预制体
            GameObject prefab = Resources.Load<GameObject>("AdConfirm");
            if (prefab == null)
            {
                Debug.LogError("AdConfirm 预制体未找到，请确保其位于 Resources 文件夹中。");
                return;
            }

            // 实例化 AdConfirm
            GameObject adConfirmInstance = Instantiate(prefab);
            instance = adConfirmInstance.GetComponent<AdConfirm>();

            if (instance == null)
            {
                Debug.LogError("AdConfirm 脚本未附加到预制体上，请检查预制体设置。");
                Destroy(adConfirmInstance);
                return;
            }
        }

        instance.Init();
        if (coins.HasValue)
            instance.rewardCoins = coins.Value;
        instance.onCompleted = callBack;
        instance.gameObject.SetActive(true);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        Init();
    }

    private void OnEnable()
    {
        // 该面板是 Canvas_Main 下的子画布，激活时移到同级最后，确保显示 / 可点击优先级在所有 UI 之上
        transform.SetAsLastSibling();
    }

    private void Init()
    {
        if (_initialized)
            return;
        _initialized = true;

        btnClose?.onClick.AddListener(this.OnClose);
        btnConfirm?.onClick.AddListener(this.OnConfirm);
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void OnClose()
    {
        this.gameObject.SetActive(false);
    }

    void OnConfirm()
    {
        // 防止广告还没返回时重复点击，重复发奖
        if (Time.unscaledTime - _lastRequestTime < 1f)
            return;
        _lastRequestTime = Time.unscaledTime;

#if UNITY_EDITOR
        // 编辑器里没有真实广告，直接按“完整观看”模拟发奖，方便测试
        this.OnAdWatched();
#else
        if (AdManager.Instance == null)
        {
            Debug.LogError("[广告] 场景里没有 AdManager，无法播放广告");
            OnAdError("广告服务未初始化");
            return;
        }
        AdManager.Instance.ShowRewardedVideoAd(OnAdWatched, OnAdError);
#endif
    }

    private void OnAdWatched()
    {
        Debug.Log("广告观看完成");
        GrantCoinsReward();

        Action callback = onCompleted;
        onCompleted = null;
        callback?.Invoke();
        OnClose();
    }

    /// <summary>
    /// 发放激励视频对应的金币奖励：写入 GameProgressionDatabase.Money（自动保存并刷新金币栏 UI）。
    /// </summary>
    private void GrantCoinsReward()
    {
        if (rewardCoins <= 0)
            return;

        GameProgressionDatabase db = FindObjectOfType<GameProgressionDatabase>();
        if (db == null)
        {
            Debug.LogWarning($"[广告] 未找到 GameProgressionDatabase，无法发放金币奖励 {rewardCoins}");
            return;
        }

        db.Money.Value += rewardCoins;
        Debug.Log($"[广告] 激励视频奖励已发放：金币 +{rewardCoins}，当前金币 {Mathf.RoundToInt(db.Money.Value)}");
    }

    private void OnAdError(string errorMessage)
    {
        Debug.LogError($"广告播放失败: {errorMessage}");
        // 加载 AdError 预制体
        GameObject adErrorPrefab = Resources.Load<GameObject>("AdError");
        if (adErrorPrefab != null)
        {
            // 实例化 AdError
            GameObject adErrorInstance = Instantiate(adErrorPrefab, transform.position, Quaternion.identity);
            // 1 秒后销毁实例
            Destroy(adErrorInstance, 1.5f);
        }
        else
        {
            Debug.LogError("AdError 预制体未找到，请确保其位于 Resources 文件夹中。");
        }
    }
}
