using System.Windows;
using System.Windows.Controls;

namespace ScreenCountdown.Services;

/// <summary>
/// 托盘常驻服务:托盘图标、左键显隐悬浮窗、右键菜单(显隐/时长/语言/自启/退出)。
/// 右键菜单同时供悬浮窗右键复用(设置功能并入菜单,不再有独立设置窗口)。
/// </summary>
public interface ITrayService
{
    /// <summary>
    /// 初始化并显示托盘图标。
    /// </summary>
    /// <param name="mainWindow">主悬浮窗(用于菜单归属与显隐)</param>
    void Initialize(Window mainWindow);

    /// <summary>
    /// 构建右键菜单(托盘与悬浮窗共用;语言/设置变更后重新调用即刷新)。
    /// </summary>
    /// <param name="includeVisibilityToggle">是否包含"显示/隐藏"项(悬浮窗自身菜单不需要)</param>
    /// <returns>构建好的菜单</returns>
    ContextMenu CreateMenu(bool includeVisibilityToggle = true);

    /// <summary>
    /// 更新托盘图标的悬浮提示文本(如展示语音监听状态)。
    /// </summary>
    /// <param name="tooltip">提示文本</param>
    void SetTooltip(string tooltip);

    /// <summary>
    /// 请求显示/隐藏悬浮窗。
    /// </summary>
    event EventHandler? ToggleVisibilityRequested;

    /// <summary>
    /// 请求退出应用。
    /// </summary>
    event EventHandler? ExitRequested;
}
