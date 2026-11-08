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
    /// 设置服务(读取语音播报开关)。
    /// </summary>
    private readonly ISettingsService _settingsService;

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
    /// <param name="settingsService">设置服务</param>
    public ReminderService(ILocalizationService loc, ISettingsService settingsService)
    {
        _loc = loc;
        _settingsService = settingsService;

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

        // TTS 语音播报(后台线程,失败静默)
        SpeakAnnouncement();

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
    /// 用 TTS 播报提醒文案:优先 WinRT"Natural"自然语音,失败静默(无声卡/无引擎不崩溃)。
    /// </summary>
    private void SpeakAnnouncement()
    {
        // 后台线程播报,避免阻塞 UI;开关关闭则直接跳过
        if (!_settingsService.Settings.SoundReminder)
        {
            return;
        }

        Task.Run(async () =>
        {
            try
            {
                // 建合成器并挑选声音
                using var synth = new Windows.Media.SpeechSynthesis.SpeechSynthesizer();
                var lang = System.Globalization.CultureInfo.CurrentUICulture.Name;

                // 优先:当前语言的 Natural 自然语音 → 当前语言任意语音 → 系统默认
                var voices = Windows.Media.SpeechSynthesis.SpeechSynthesizer.AllVoices;
                var voice = voices.FirstOrDefault(v =>
                                v.Language.StartsWith(lang, StringComparison.OrdinalIgnoreCase) &&
                                v.Description.Contains("Natural", StringComparison.OrdinalIgnoreCase))
                            ?? voices.FirstOrDefault(v =>
                                v.Language.StartsWith(lang, StringComparison.OrdinalIgnoreCase))
                            ?? voices.FirstOrDefault();
                if (voice is not null)
                {
                    synth.Voice = voice;
                }

                // 语速稍放慢,听感更从容
                synth.Options.SpeakingRate = 0.9;

                // 合成音频流并交给 WinRT 播放器播放
                using var ttsStream = await synth.SynthesizeTextToStreamAsync(_loc["ReminderDone"]);
                var player = new Windows.Media.Playback.MediaPlayer
                {
                    Source = Windows.Media.Core.MediaSource.CreateFromStream(ttsStream, "audio/wav")
                };

                // 等待播放结束再释放播放器
                var finished = new TaskCompletionSource();
                player.MediaEnded += (_, _) => finished.TrySetResult();
                player.MediaFailed += (_, _) => finished.TrySetResult();
                player.Play();
                await finished.Task;
                player.Dispose();
            }
            catch (Exception)
            {
                // 无声卡 / 无 TTS 引擎等场景静默忽略
            }
        });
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
