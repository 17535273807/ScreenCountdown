using System.ComponentModel;

namespace ScreenCountdown.Services;

/// <summary>
/// 到点提醒服务:声音提示 + 悬浮窗闪烁标志(闪烁动画由视图层根据 IsReminding 播放)。
/// </summary>
public interface IReminderService : INotifyPropertyChanged
{
    /// <summary>
    /// 是否正在提醒中。
    /// </summary>
    bool IsReminding { get; }

    /// <summary>
    /// 开始提醒(播放提示音,置 IsReminding 供视图闪烁)。
    /// </summary>
    void BeginReminder();

    /// <summary>
    /// 停止提醒(用户点击悬浮窗或托盘时调用)。
    /// </summary>
    void StopReminder();
}
