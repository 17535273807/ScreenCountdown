using System.ComponentModel;

namespace ScreenCountdown.Services;

/// <summary>
/// 倒计时运行状态。
/// </summary>
public enum CountdownState
{
    /// <summary>
    /// 未开始(显示完整时长)。
    /// </summary>
    Idle,

    /// <summary>
    /// 倒计时进行中。
    /// </summary>
    Running,

    /// <summary>
    /// 已暂停。
    /// </summary>
    Paused,

    /// <summary>
    /// 已倒数到 0。
    /// </summary>
    Finished
}

/// <summary>
/// 倒计时核心服务:基于 Stopwatch 真实时间校准,避免系统计时器漂移。
/// </summary>
public interface ICountdownService : INotifyPropertyChanged
{
    /// <summary>
    /// 剩余时间。
    /// </summary>
    TimeSpan TimeRemaining { get; }

    /// <summary>
    /// 剩余进度(1 → 0),驱动进度条。
    /// </summary>
    double Progress { get; }

    /// <summary>
    /// 当前运行状态。
    /// </summary>
    CountdownState State { get; }

    /// <summary>
    /// 已设定的总时长。
    /// </summary>
    TimeSpan TotalDuration { get; }

    /// <summary>
    /// 设定倒计时总时长(仅 Idle/Paused/Finished 状态下允许)。
    /// </summary>
    /// <param name="duration">总时长</param>
    void SetDuration(TimeSpan duration);

    /// <summary>
    /// 从头开始倒计时。
    /// </summary>
    void Start();

    /// <summary>
    /// 暂停。
    /// </summary>
    void Pause();

    /// <summary>
    /// 继续。
    /// </summary>
    void Resume();

    /// <summary>
    /// 重置到完整时长并回到 Idle 状态。
    /// </summary>
    void Reset();

    /// <summary>
    /// 倒数到 0 时触发。
    /// </summary>
    event EventHandler? Completed;
}
