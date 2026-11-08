using System.ComponentModel;
using System.Windows.Media;
using System.Windows.Threading;
using MaterialDesignThemes.Wpf;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Services.Dialogs;
using ScreenCountdown.Models;
using ScreenCountdown.Services;

namespace ScreenCountdown.ViewModels;

/// <summary>
/// 悬浮卡片视图模型:倒计时状态呈现、开始/暂停/重置、设置入口、到点提醒闪烁标志。
/// </summary>
public class CountdownOverlayViewModel : BindableBase
{
    /// <summary>
    /// 倒计时核心服务。
    /// </summary>
    private readonly ICountdownService _countdown;

    /// <summary>
    /// 到点提醒服务。
    /// </summary>
    private readonly IReminderService _reminder;

    /// <summary>
    /// 设置服务。
    /// </summary>
    private readonly ISettingsService _settingsService;

    /// <summary>
    /// 多语言服务。
    /// </summary>
    private readonly ILocalizationService _loc;

    /// <summary>
    /// 是否正在提醒闪烁。
    /// </summary>
    private bool _isReminding;

    /// <summary>
    /// 是否处于悬停展开状态(驱动高度动画与操作行显隐)。
    /// </summary>
    private bool _isExpanded;
    /// <summary>
    /// 当前应用设置(供绑定毛玻璃透明度等)。
    /// </summary>
    public AppSettings Settings => _settingsService.Settings;

    /// <summary>
    /// 多语言服务(供 XAML 索引器绑定 Loc["Key"])。
    /// </summary>
    public ILocalizationService Loc => _loc;

    /// <summary>
    /// 是否正在提醒闪烁。
    /// </summary>
    public bool IsReminding
    {
        get => _isReminding;
        private set => SetProperty(ref _isReminding, value);
    }

    /// <summary>
    /// 是否处于悬停展开状态。
    /// </summary>
    public bool IsExpanded
    {
        get => _isExpanded;
        private set => SetProperty(ref _isExpanded, value);
    }

    /// <summary>
    /// 鼠标悬停展开命令(Interaction 触发器调用)。
    /// </summary>
    public DelegateCommand ExpandCommand { get; }

    /// <summary>
    /// 鼠标离开收起命令(Interaction 触发器调用)。
    /// </summary>
    public DelegateCommand CollapseCommand { get; }

    /// <summary>
    /// 开始/暂停按钮的图标(运行中显示暂停,其余显示播放)。
    /// </summary>
    public PackIconKind StartPauseIconKind =>
        _countdown.State == CountdownState.Running ? PackIconKind.Pause : PackIconKind.Play;

    /// <summary>
    /// 大字号时间文本(自动小时位)。
    /// </summary>
    public string TimeText => FormatTime(_countdown.TimeRemaining);

    /// <summary>
    /// 剩余进度(1 → 0),驱动进度条。
    /// </summary>
    public double Progress => _countdown.Progress;

    /// <summary>
    /// 当前状态小字(就绪/倒计时中/已暂停/已结束)。
    /// </summary>
    public string StateText => _countdown.State switch
    {
        CountdownState.Running => _loc["TipRunning"],
        CountdownState.Paused => _loc["TipPaused"],
        CountdownState.Finished => _loc["TipFinished"],
        _ => _loc["TipIdle"]
    };

    /// <summary>
    /// 状态指示圆点颜色:运行青色 / 暂停黄色 / 结束红色 / 就绪灰色。
    /// </summary>
    public Brush StateColor => _countdown.State switch
    {
        CountdownState.Running => new SolidColorBrush(Color.FromRgb(0x18, 0xC8, 0xFF)),
        CountdownState.Paused => new SolidColorBrush(Color.FromRgb(0xFF, 0xD1, 0x66)),
        CountdownState.Finished => new SolidColorBrush(Color.FromRgb(0xFF, 0x52, 0x52)),
        _ => new SolidColorBrush(Color.FromArgb(0x59, 0xFF, 0xFF, 0xFF))
    };

    /// <summary>
    /// 开始/暂停/继续 一体化按钮命令。
    /// </summary>
    public DelegateCommand StartPauseCommand { get; }

    /// <summary>
    /// 重置命令。
    /// </summary>
    public DelegateCommand ResetCommand { get; }

    /// <summary>
    /// 点击卡片停止提醒命令(点击闪烁卡片任意处即静音)。
    /// </summary>
    public DelegateCommand StopReminderCommand { get; }

    /// <summary>
    /// 编辑中的时(0~23),改动即时应用并持久化。
    /// </summary>
    public int Hours
    {
        get => (int)_countdown.TotalDuration.TotalHours;
        set => ApplyDuration(_countdown.TotalDuration - TimeSpan.FromHours(Hours) + TimeSpan.FromHours(Math.Clamp(value, 0, 23)));
    }

    /// <summary>
    /// 编辑中的分(0~59),改动即时应用并持久化。
    /// </summary>
    public int Minutes
    {
        get => _countdown.TotalDuration.Minutes;
        set => ApplyDuration(_countdown.TotalDuration - TimeSpan.FromMinutes(Minutes) + TimeSpan.FromMinutes(Math.Clamp(value, 0, 59)));
    }

    /// <summary>
    /// 编辑中的秒(0~59),改动即时应用并持久化。
    /// </summary>
    public int Seconds
    {
        get => _countdown.TotalDuration.Seconds;
        set => ApplyDuration(_countdown.TotalDuration - TimeSpan.FromSeconds(Seconds) + TimeSpan.FromSeconds(Math.Clamp(value, 0, 59)));
    }

    /// <summary>
    /// 应用新时长:运行中先暂停,再设置并持久化,刷新三个编辑字段。
    /// </summary>
    /// <param name="duration">新时长</param>
    private void ApplyDuration(TimeSpan duration)
    {
        // 服务不允许运行中改时长,先暂停
        if (_countdown.State == CountdownState.Running)
        {
            _countdown.Pause();
        }

        // 总时长至少 1 秒,应用并持久化
        duration = duration < TimeSpan.FromSeconds(1) ? TimeSpan.FromSeconds(1) : duration;
        _countdown.SetDuration(duration);
        _settingsService.Settings.DurationSeconds = (int)duration.TotalSeconds;
        _settingsService.SaveNow();

        // 刷新时/分/秒编辑框
        RaisePropertyChanged(nameof(Hours));
        RaisePropertyChanged(nameof(Minutes));
        RaisePropertyChanged(nameof(Seconds));
    }

    /// <summary>
    /// 构造:解析服务并挂接事件。
    /// </summary>
    /// <param name="countdown">倒计时服务</param>
    /// <param name="reminder">提醒服务</param>
    /// <param name="settingsService">设置服务</param>
    /// <param name="loc">多语言服务</param>
    public CountdownOverlayViewModel(
        ICountdownService countdown,
        IReminderService reminder,
        ISettingsService settingsService,
        ILocalizationService loc)
    {
        _countdown = countdown;
        _reminder = reminder;
        _settingsService = settingsService;
        _loc = loc;

        // 初始化命令
        StartPauseCommand = new DelegateCommand(ToggleStartPause);
        ResetCommand = new DelegateCommand(() => _countdown.Reset());
        StopReminderCommand = new DelegateCommand(_reminder.StopReminder);
        ExpandCommand = new DelegateCommand(() => IsExpanded = true);
        CollapseCommand = new DelegateCommand(() => IsExpanded = false);

        // 倒计时属性变化 → 刷新时间/进度/状态文本
        _countdown.PropertyChanged += OnCountdownPropertyChanged;

        // 倒计时到点 → 触发提醒(弹窗+闪烁)
        _countdown.Completed += (_, _) => _reminder.BeginReminder();

        // 提醒状态变化 → 同步闪烁标志
        _reminder.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(IReminderService.IsReminding))
            {
                IsReminding = _reminder.IsReminding;
            }
        };

        // 语言切换 → 整体刷新本地化文本
        _loc.LanguageChanged += (_, _) =>
        {
            RaisePropertyChanged(nameof(Loc));
            RaisePropertyChanged(nameof(StateText));
        };

        // 初始化时长为设置中的配置
        _countdown.SetDuration(TimeSpan.FromSeconds(_settingsService.Settings.DurationSeconds));
    }

    /// <summary>
    /// 开始/暂停按钮逻辑:按当前状态决定动作。
    /// </summary>
    private void ToggleStartPause()
    {
        // 提醒闪烁中点击视为静音 + 重置
        if (IsReminding)
        {
            _reminder.StopReminder();
            _countdown.Reset();
            return;
        }

        switch (_countdown.State)
        {
            // 未开始或已暂停 → 从当前剩余继续
            case CountdownState.Idle or CountdownState.Paused:
                if (_countdown.State == CountdownState.Idle)
                {
                    _countdown.Start();
                }
                else
                {
                    _countdown.Resume();
                }
                break;

            // 运行中 → 暂停
            case CountdownState.Running:
                _countdown.Pause();
                break;

            // 已结束 → 重置回就绪
            case CountdownState.Finished:
                _countdown.Reset();
                break;
        }
    }

    /// <summary>
    /// 倒计时属性变化回调:刷新绑定文本与进度。
    /// </summary>
    /// <param name="sender">事件源</param>
    /// <param name="e">事件参数</param>
    private void OnCountdownPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // 剩余时间变化 → 刷新时间文本
        if (e.PropertyName == nameof(ICountdownService.TimeRemaining))
        {
            RaisePropertyChanged(nameof(TimeText));
        }
        // 进度变化 → 刷新进度条
        else if (e.PropertyName == nameof(ICountdownService.Progress))
        {
            RaisePropertyChanged(nameof(Progress));
        }
        // 状态变化 → 刷新状态小字、圆点颜色与按钮图标
        else if (e.PropertyName == nameof(ICountdownService.State))
        {
            RaisePropertyChanged(nameof(StateText));
            RaisePropertyChanged(nameof(StateColor));
            RaisePropertyChanged(nameof(StartPauseIconKind));
        }
    }

    /// <summary>
    /// 格式化剩余时间为显示文本:≥1 小时显示 H:mm:ss,否则 mm:ss。
    /// </summary>
    /// <param name="time">剩余时间</param>
    /// <returns>显示文本</returns>
    private static string FormatTime(TimeSpan time) =>
        time.Hours > 0
            ? $"{time.Hours}:{time.Minutes:D2}:{time.Seconds:D2}"
            : $"{time.Minutes:D2}:{time.Seconds:D2}";
}
