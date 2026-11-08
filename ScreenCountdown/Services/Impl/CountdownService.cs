using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Threading;

namespace ScreenCountdown.Services.Impl;

/// <summary>
/// 倒计时核心服务实现:DispatcherTimer 只做高频刷新,真实剩余时间以 Stopwatch 计算,确保不漂移。
/// </summary>
public class CountdownService : ICountdownService
{
    /// <summary>
    /// UI 刷新定时器(100ms 刷新一次剩余时间显示)。
    /// </summary>
    private readonly DispatcherTimer _timer;

    /// <summary>
    /// 真实经过时间测量,避免 DispatcherTimer 累积误差。
    /// </summary>
    private readonly Stopwatch _stopwatch = new();

    /// <summary>
    /// 当前设定的总时长(默认 20 分钟)。
    /// </summary>
    private TimeSpan _total = TimeSpan.FromMinutes(20);

    /// <summary>
    /// 剩余时间缓存。
    /// </summary>
    private TimeSpan _remaining = TimeSpan.FromMinutes(20);

    /// <summary>
    /// 运行状态缓存。
    /// </summary>
    private CountdownState _state = CountdownState.Idle;

    /// <summary>
    /// 倒数到 0 时触发的事件。
    /// </summary>
    public event EventHandler? Completed;

    /// <summary>
    /// 属性变更通知事件:剩余时间/进度/状态变化时触发。
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// 剩余时间。
    /// </summary>
    public TimeSpan TimeRemaining => _remaining;

    /// <summary>
    /// 剩余进度(1 → 0)。
    /// </summary>
    public double Progress => _total <= TimeSpan.Zero ? 1 : Math.Clamp(_remaining / _total, 0, 1);

    /// <summary>
    /// 当前运行状态。
    /// </summary>
    public CountdownState State => _state;

    /// <summary>
    /// 已设定的总时长。
    /// </summary>
    public TimeSpan TotalDuration => _total;

    /// <summary>
    /// 构造:初始化 100ms 刷新定时器(未启动)。
    /// </summary>
    public CountdownService()
    {
        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(100)
        };

        // 每个 tick 重新以 Stopwatch 校准剩余时间
        _timer.Tick += (_, _) => RefreshRemaining();
    }

    /// <summary>
    /// 设定倒计时总时长:更新总时长并把剩余时间重置为满值、回到 Idle 状态。
    /// </summary>
    /// <param name="duration">总时长(非正数按 1 分钟处理)</param>
    public void SetDuration(TimeSpan duration)
    {
        // 运行中不允许改时长
        if (_state == CountdownState.Running)
        {
            return;
        }

        // 更新总时长并把剩余时间设为满值
        _total = duration > TimeSpan.Zero ? duration : TimeSpan.FromMinutes(1);
        _stopwatch.Reset();
        _remaining = _total;
        _state = CountdownState.Idle;

        RaiseAll();
    }

    /// <summary>
    /// 从满时长开始倒计时。
    /// </summary>
    public void Start()
    {
        // 从满时长开始计时
        _stopwatch.Restart();
        _remaining = _total;
        _state = CountdownState.Running;
        _timer.Start();

        RaiseAll();
    }

    /// <summary>
    /// 暂停倒计时:以 Stopwatch 校准一次剩余时间后停止计时。
    /// </summary>
    public void Pause()
    {
        // 仅运行中可暂停
        if (_state != CountdownState.Running)
        {
            return;
        }

        // 先校准一次剩余时间再停表
        RefreshRemaining();
        _stopwatch.Stop();
        _state = CountdownState.Paused;
        _timer.Stop();

        RaiseAll();
    }

    /// <summary>
    /// 从暂停状态继续倒计时。
    /// </summary>
    public void Resume()
    {
        // 仅暂停状态可继续
        if (_state != CountdownState.Paused)
        {
            return;
        }

        _stopwatch.Start();
        _state = CountdownState.Running;
        _timer.Start();

        RaiseAll();
    }

    /// <summary>
    /// 重置倒计时:停止计时,剩余时间恢复为满值并回到 Idle 状态。
    /// </summary>
    public void Reset()
    {
        // 停止计时并把剩余时间恢复到满值
        _timer.Stop();
        _stopwatch.Reset();
        _remaining = _total;
        _state = CountdownState.Idle;

        RaiseAll();
    }

    /// <summary>
    /// 以 Stopwatch 的真实经过时间校准剩余时间,并处理到点完成。
    /// </summary>
    private void RefreshRemaining()
    {
        // 计算真实剩余时间,负数截断为 0
        var elapsed = _stopwatch.Elapsed;
        _remaining = _total - elapsed;
        if (_remaining < TimeSpan.Zero)
        {
            _remaining = TimeSpan.Zero;
        }

        // 通知剩余时间与进度变化
        Raise(nameof(TimeRemaining));
        Raise(nameof(Progress));

        // 倒数到 0:停止计时并进入结束状态
        if (_remaining != TimeSpan.Zero || _state != CountdownState.Running)
        {
            return;
        }

        _timer.Stop();
        _stopwatch.Stop();
        _state = CountdownState.Finished;
        Raise(nameof(State));
        Completed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// 批量通知所有可变属性。
    /// </summary>
    private void RaiseAll()
    {
        Raise(nameof(TimeRemaining));
        Raise(nameof(Progress));
        Raise(nameof(State));
    }

    /// <summary>
    /// 触发单个属性变更通知。
    /// </summary>
    /// <param name="name">属性名</param>
    private void Raise(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
