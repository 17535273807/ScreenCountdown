using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Prism.Ioc;
using ScreenCountdown.Services;
using ScreenCountdown.ViewModels;

namespace ScreenCountdown.Views;

/// <summary>
/// 灵动岛胶囊悬浮窗:本类只保留窗口生命周期必需的少量逻辑
/// (拖动、位置记忆、关闭隐藏到托盘),其余交互均由 XAML 触发器 + VM 驱动。
/// </summary>
public partial class CountdownOverlayView : Window
{
    /// <summary>
    /// 位置保存防抖定时器。
    /// </summary>
    private readonly DispatcherTimer _positionSaveTimer;

    /// <summary>
    /// 构造:初始化防抖定时器与右键菜单(复用托盘菜单构建,语言切换后重建)。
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
    /// 恢复窗口位置:首次运行(或未记录过位置)显示在主屏正中,否则恢复上次位置(校验在屏幕内)。
    /// </summary>
    private void RestorePosition()
    {
        var settings = ContainerLocator.Container.Resolve<ISettingsService>();

        // 首次运行或位置未记录 → 主工作区正中
        if (settings.IsFirstRun || double.IsNaN(settings.Settings.WindowX))
        {
            Left = SystemParameters.WorkArea.Left + (SystemParameters.WorkArea.Width - Width) / 2;
            Top = SystemParameters.WorkArea.Top + (SystemParameters.WorkArea.Height - Height) / 2;
            return;
        }

        // 位置有效且在虚拟屏幕范围内才恢复
        var virtualLeft = SystemParameters.VirtualScreenLeft;
        var virtualTop = SystemParameters.VirtualScreenTop;
        var withinScreen =
            settings.Settings.WindowX >= virtualLeft - Width &&
            settings.Settings.WindowX <= virtualLeft + SystemParameters.VirtualScreenWidth &&
            settings.Settings.WindowY >= virtualTop - Height &&
            settings.Settings.WindowY <= virtualTop + SystemParameters.VirtualScreenHeight;

        if (withinScreen)
        {
            // 恢复记忆位置
            Left = settings.Settings.WindowX;
            Top = settings.Settings.WindowY;
        }
        else
        {
            // 位置失效(如拔掉扩展屏)→ 主工作区正中
            Left = SystemParameters.WorkArea.Left + (SystemParameters.WorkArea.Width - Width) / 2;
            Top = SystemParameters.WorkArea.Top + (SystemParameters.WorkArea.Height - Height) / 2;
        }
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
    /// 把当前位置写入设置并请求保存。
    /// </summary>
    private void SavePosition()
    {
        // 记录位置并防抖落盘
        var settings = ContainerLocator.Container.Resolve<ISettingsService>();
        settings.Settings.WindowX = Left;
        settings.Settings.WindowY = Top;
        settings.Save();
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
