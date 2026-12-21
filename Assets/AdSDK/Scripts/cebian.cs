using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 侧边栏引导面板：点击 cebianPanel 中的 go 按钮跳转到抖音小游戏侧边栏。
/// </summary>
public class cebian : MonoBehaviour
{
    // 前往按钮
    public Button btn_Go;

    private void Awake()
    {
        if (btn_Go == null)
        {
            Transform goTransform = transform.Find("box/go");
            if (goTransform != null)
                btn_Go = goTransform.GetComponent<Button>();
        }

        if (btn_Go == null)
        {
            Debug.LogWarning("[侧边栏] cebianPanel 中未找到 go 按钮（btn_Go 未赋值）");
            return;
        }

        btn_Go.onClick.AddListener(NavigateToSideBar);
    }

    private void OnEnable()
    {
        // 激活时移到 Canvas 同级最后，确保侧边栏引导面板显示在所有 UI 之上
        transform.SetAsLastSibling();
    }

    /// <summary>
    /// 跳转到抖音小游戏侧边栏（通过 AdManager 统一走 TTSDK 的 NavigateToScene("sidebar")）。
    /// </summary>
    public void NavigateToSideBar()
    {
        Debug.Log("[侧边栏] 点击 go 按钮，跳转侧边栏");

        if (AdManager.Instance == null)
        {
            Debug.LogError("[侧边栏] AdManager 未初始化，无法跳转侧边栏");
            return;
        }

        AdManager.Instance.NavigateToScene(
            () => Debug.Log("[侧边栏] 跳转侧边栏成功"),
            errMsg => Debug.LogWarning($"[侧边栏] 跳转侧边栏失败: {errMsg}"));
    }
}
