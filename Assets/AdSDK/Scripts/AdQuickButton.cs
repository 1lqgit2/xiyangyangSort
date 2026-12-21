using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 广告 / 侧边栏入口按钮的启动修正：
/// 1) 把按钮移到所在 Canvas 的最上层，避免被全屏透明教程遮罩（Tutorial）等 UI 抢走点击；
/// 2) 激励按钮额外用代码兜底绑定打开 AdConfirm 弹窗，不依赖场景里的持久化 OnClick。
/// </summary>
[DisallowMultipleComponent]
public class AdQuickButton : MonoBehaviour
{
    public enum EntryAction
    {
        JiliConfirm = 0,
        CebianPanel = 1,
    }

    [SerializeField] private EntryAction action = EntryAction.JiliConfirm;

    private void Awake()
    {
        // 保证按钮在 Canvas 同级中位于最后（最上层），不会被全屏透明遮罩拦截点击
        if (transform.parent != null)
            transform.SetAsLastSibling();

        if (action != EntryAction.JiliConfirm)
            return;

        Button button = GetComponent<Button>();
        if (button == null)
            return;

        // 兜底：即使场景里的持久化 OnClick 失效，点击也能打开激励视频确认弹窗
        button.onClick.AddListener(OnJiliClick);
        Debug.Log($"[广告] 已为 {name} 绑定激励视频点击事件（当前层级 {transform.GetSiblingIndex()}/{transform.parent.childCount - 1}）");
    }

    private void OnJiliClick()
    {
        Debug.Log("[广告] 点击 jiliBtn，打开 AdConfirm 弹窗");
        AdConfirm.Show(null);
    }
}
