using System.ComponentModel;
using System.Windows.Threading;
using ScreenCountdown.Views;

namespace ScreenCountdown.Services.Impl;

/// <summary>
/// 到点提醒服务实现:屏幕正中弹窗 + 悬浮窗闪烁,点击弹窗或超时 12 秒自动停止。
/// </summary>
public class ReminderService : IReminderService
{
    /// <summary>
    /// 自动停止定时器(超时保护,避免无人理会的持续提醒)。
    /// </summary>
    private readonly DispatcherTimer _autoStopTimer;

    /// <summary>
    /// 多语言服务(取弹窗文案)。
    /// </summary>
    private readonly ILocalizationService _loc;

    /// <summary>
    /// 当前提醒弹窗(存在即提醒中)。
    /// </summary>
    private ReminderWindow? _reminderWindow;

    /// <summary>
    /// 是否正在提醒中。
    /// </summary>
    private bool _isReminding;

    /// <summary>
    /// 是否正在提醒中(驱动悬浮窗闪烁动画)。
    /// </summary>
    public bool IsReminding => _isReminding;

    /// <summary>
    /// 属性变更通知事件:提醒状态变化时触发。
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// 构造:初始化自动停止定时器。
    /// </summary>
    /// <param name="loc">多语言服务</param>
    public ReminderService(ILocalizationService loc)
    {
        _loc = loc;

        // 自动停止定时器:12 秒后强制结束提醒
        _autoStopTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(12) };
        _autoStopTimer.Tick += (_, _) => StopReminder();
    }

    /// <summary>
    /// 开始提醒:置提醒标志(驱动闪烁),弹出屏幕正中提醒窗,并启动 12 秒超时保护。
    /// </summary>
    public void BeginReminder()
    {
        // 已在提醒中则不重复开始
        if (_isReminding)
        {
            return;
        }

        // 置提醒标志并启动提醒
        _isReminding = true;
        RaiseChanged();

        // 屏幕正中弹窗(UI 线程创建)
        ShowReminderWindow();

        // 启动超时保护
        _autoStopTimer.Stop();
        _autoStopTimer.Start();
    }

    /// <summary>
    /// 停止提醒:关闭提醒弹窗并复位提醒标志。
    /// </summary>
    public void StopReminder()
    {
        // 未在提醒中则跳过
        if (!_isReminding)
        {
            return;
        }

        // 停止所有提醒通道并复位标志
        _autoStopTimer.Stop();
        CloseReminderWindow();
        _isReminding = false;
        RaiseChanged();
    }

    /// <summary>
    /// 在屏幕正中显示提醒弹窗(若已存在则跳过)。
    /// </summary>
    private void ShowReminderWindow()
    {
        // 已有弹窗则跳过
        if (_reminderWindow is not null)
        {
            return;
        }

        // UI 线程创建弹窗,点击回调指向 StopReminder
        _reminderWindow = new ReminderWindow(
            _loc["ReminderDone"],
            _loc["ReminderClickToStop"],
            () => StopReminder());
        _reminderWindow.Closed += (_, _) => _reminderWindow = null;
        _reminderWindow.Show();
    }

    /// <summary>
    /// 关闭提醒弹窗(存在才关闭)。
    /// </summary>
    private void CloseReminderWindow()
    {
        // 弹窗可能已被用户点关
        if (_reminderWindow is null)
        {
            return;
        }

        // 关闭并清空引用(Closed 事件里也会置空,双保险)
        var win = _reminderWindow;
        _reminderWindow = null;
        win.Close();
    }

    /// <summary>
    /// 通知 IsReminding 属性变更。
    /// </summary>
    private void RaiseChanged() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsReminding)));
}
