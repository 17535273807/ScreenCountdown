using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Prism.Ioc;
using ScreenCountdown.Services;
using ScreenCountdown.ViewModels;

namespace ScreenCountdown.Views;

/// <summary>
/// 灵动岛胶囊悬浮窗:平时只显示时间数字(收起),鼠标悬停展开完整信息与操作。
/// 窗口尺寸固定为展开态大小,胶囊本体在窗口内伸缩(见 XAML);窗口外的透明区域不拦截鼠标。
/// 本类只保留窗口生命周期必需的逻辑(位置记忆与屏幕内校正、拖动、关闭隐藏到托盘)。
/// </summary>
public partial class CountdownOverlayView : Window
{
    // ---------- 尺寸常量(与 XAML 中胶囊样式的收起 / 展开尺寸保持一致) ----------

    /// <summary>
    /// 胶囊收起态宽度(仅时间数字)。
    /// </summary>
    private const double CollapsedWidth = 150;

    /// <summary>
    /// 胶囊收起态高度(仅时间数字)。
    /// </summary>
    private const double CollapsedHeight = 48;

    /// <summary>
    /// 胶囊展开态宽度(状态 / 时间 / 进度线 / 操作行),同时也是窗口宽度。
    /// </summary>
    private const double ExpandedWidth = 264;

    /// <summary>
    /// 胶囊展开态高度(状态 / 时间 / 操作行 / 进度线刚好填满),同时也是窗口高度。
    /// </summary>
    private const double ExpandedHeight = 104;

    /// <summary>
    /// 位置保存防抖定时器。
    /// </summary>
    private readonly DispatcherTimer _positionSaveTimer;

    /// <summary>
    /// 胶囊是否贴窗口底部(下方空间不足以展开时为 true:收起时贴底,向上展开)。
    /// </summary>
    private bool _anchorBottom;

    /// <summary>
    /// 构造:初始化防抖定时器与右键菜单(复用托盘菜单构建)。
    /// </summary>
    public CountdownOverlayView()
    {
        InitializeComponent();

        // 位置防抖保存定时器:拖动停止 300ms 后落盘
        _positionSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        _positionSaveTimer.Tick += (_, _) =>
        {
            // 停表并记录当前位置
            _positionSaveTimer.Stop();
            SavePosition();
        };

        // 右键菜单:复用托盘菜单构建(不含显隐项),语言切换后重建
        var tray = ContainerLocator.Container.Resolve<ITrayService>();
        ContextMenu = tray.CreateMenu(includeVisibilityToggle: false);
        ContainerLocator.Container.Resolve<ILocalizationService>().LanguageChanged += (_, _) =>
            ContextMenu = tray.CreateMenu(includeVisibilityToggle: false);
    }

    /// <summary>
    /// 句柄创建后恢复上次窗口位置。
    /// </summary>
    /// <param name="e">事件参数</param>
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        RestorePosition();
    }

    /// <summary>
    /// 恢复窗口位置:记忆的始终是"收起态胶囊"的左上角。
    /// 首次运行(或位置失效)时胶囊位于主屏正中,否则恢复上次位置;下方放不下展开内容时改为向上展开。
    /// </summary>
    private void RestorePosition()
    {
        var settings = ContainerLocator.Container.Resolve<ISettingsService>();
        var work = SystemParameters.WorkArea;

        // 取记忆的胶囊左上角
        var capLeft = settings.Settings.WindowX;
        var capTop = settings.Settings.WindowY;

        // 位置有效且在虚拟屏幕范围内才恢复
        var valid =
            !settings.IsFirstRun &&
            !double.IsNaN(capLeft) && !double.IsNaN(capTop) &&
            capLeft >= SystemParameters.VirtualScreenLeft - CollapsedWidth &&
            capLeft <= SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth &&
            capTop >= SystemParameters.VirtualScreenTop - CollapsedHeight &&
            capTop <= SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight;

        // 首次运行或位置失效(如拔掉扩展屏)→ 主工作区正中
        if (!valid)
        {
            capLeft = work.Left + (work.Width - CollapsedWidth) / 2;
            capTop = work.Top + (work.Height - CollapsedHeight) / 2;
        }

        PlaceWindow(capLeft, capTop);
    }

    /// <summary>
    /// 按给定的"收起态胶囊左上角"摆放窗口:水平居中对齐;
    /// 若胶囊下方放不下展开内容,则让胶囊贴窗口底部(向上展开)。
    /// </summary>
    /// <param name="capLeft">收起态胶囊左上角 X</param>
    /// <param name="capTop">收起态胶囊左上角 Y</param>
    private void PlaceWindow(double capLeft, double capTop)
    {
        // 下方放不下展开内容 → 胶囊贴窗口底部,展开时向上生长
        _anchorBottom = capTop + ExpandedHeight > SystemParameters.WorkArea.Bottom;
        Capsule.VerticalAlignment = _anchorBottom ? VerticalAlignment.Bottom : VerticalAlignment.Top;

        // 胶囊在窗口内水平居中;贴底时胶囊位于窗口下部
        Left = capLeft - (ExpandedWidth - CollapsedWidth) / 2;
        Top = _anchorBottom
            ? capTop - (ExpandedHeight - CollapsedHeight)
            : capTop;
    }

    /// <summary>
    /// 位置变化:重启防抖定时器,拖停后再保存。
    /// </summary>
    /// <param name="sender">事件源</param>
    /// <param name="e">事件参数</param>
    private void Window_LocationChanged(object sender, EventArgs e)
    {
        // 句柄未创建时(初始布局)不触发保存
        if (!IsLoaded)
        {
            return;
        }

        // 重启防抖计时
        _positionSaveTimer.Stop();
        _positionSaveTimer.Start();
    }

    /// <summary>
    /// 把当前位置(换算为收起态胶囊的左上角)写入设置并请求保存。
    /// </summary>
    private void SavePosition()
    {
        // 由窗口左上角换算出收起态胶囊的左上角
        var settings = ContainerLocator.Container.Resolve<ISettingsService>();
        settings.Settings.WindowX = Left + (ExpandedWidth - CollapsedWidth) / 2;
        settings.Settings.WindowY = Top + (_anchorBottom ? ExpandedHeight - CollapsedHeight : 0);
        settings.Save();
    }

    /// <summary>
    /// 拖动结束后把窗口限制在主工作区内(保证展开后的胶囊也完整可见)。
    /// </summary>
    private void KeepOnScreen()
    {
        var work = SystemParameters.WorkArea;

        // 超出工作区则拉回
        var left = Math.Clamp(Left, work.Left, work.Right - ExpandedWidth);
        var top = Math.Clamp(Top, work.Top, work.Bottom - ExpandedHeight);
        if (Math.Abs(left - Left) > 0.5 || Math.Abs(top - Top) > 0.5)
        {
            Left = left;
            Top = top;
        }
    }

    /// <summary>
    /// 左键按下:双击 = 暂停/继续;提醒中点击 = 停止提醒;否则拖动窗口(DragMove 只能在视图层调用)。
    /// </summary>
    /// <param name="sender">事件源</param>
    /// <param name="e">事件参数</param>
    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // 双击 → 暂停/继续切换(与拖动互斥)
        if (e.ClickCount == 2 && DataContext is CountdownOverlayViewModel vm)
        {
            vm.StartPauseCommand.Execute();
            return;
        }

        // 提醒闪烁中点击任意处 = 停止提醒并重置
        if (DataContext is CountdownOverlayViewModel { IsReminding: true } remindVm)
        {
            remindVm.StopReminderCommand.Execute();
            return;
        }

        // 拖动窗口(释放后经 LocationChanged 防抖保存位置)
        try
        {
            DragMove();
            KeepOnScreen();
        }
        catch (InvalidOperationException)
        {
            // 鼠标按键已释放等时序问题,忽略即可
        }
    }

    /// <summary>
    /// 关闭请求:默认隐藏到托盘(退出走托盘菜单)。
    /// </summary>
    /// <param name="sender">事件源</param>
    /// <param name="e">事件参数</param>
    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        // 应用整体退出流程中放行关闭
        if (Application.Current.Dispatcher.HasShutdownStarted)
        {
            return;
        }

        // 取消关闭并隐藏到托盘
        e.Cancel = true;
        Hide();
    }
}
