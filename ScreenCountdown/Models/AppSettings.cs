using System.ComponentModel;

namespace ScreenCountdown.Models;

/// <summary>
/// 应用设置模型:持久化到 %AppData%\ScreenCountdown\settings.json。
/// </summary>
public class AppSettings : INotifyPropertyChanged
{
    /// <summary>
    /// 倒计时总时长(秒),默认 20 分钟,范围 1 秒 ~ 24 小时。
    /// </summary>
    private int _durationSeconds = 20 * 60;

    /// <summary>
    /// 界面语言代码:"" 跟随系统 / "zh-CN" / "en-US"。
    /// </summary>
    private string _language = string.Empty;

    /// <summary>
    /// 是否开机自动启动(默认开启,首次运行即写注册表)。
    /// </summary>
    private bool _autoStart = true;

    /// <summary>
    /// 到点是否启用语音播报(默认关闭)。
    /// </summary>
    private bool _soundReminder;

    /// <summary>
    /// 悬浮窗上次关闭时的 X 坐标(double.NaN 表示未记录)。
    /// </summary>
    private double _windowX = double.NaN;

    /// <summary>
    /// 悬浮窗上次关闭时的 Y 坐标(double.NaN 表示未记录)。
    /// </summary>
    private double _windowY = double.NaN;

    /// <summary>
    /// 倒计时总时长(秒)。
    /// </summary>
    public int DurationSeconds
    {
        get => _durationSeconds;
        set => SetField(ref _durationSeconds, Math.Clamp(value, 1, 24 * 60 * 60));
    }

    /// <summary>
    /// 界面语言代码:"" 跟随系统 / "zh-CN" / "en-US"。
    /// </summary>
    public string Language
    {
        get => _language;
        set => SetField(ref _language, value ?? string.Empty);
    }

    /// <summary>
    /// 开机自动启动。
    /// </summary>
    public bool AutoStart
    {
        get => _autoStart;
        set => SetField(ref _autoStart, value);
    }

    /// <summary>
    /// 到点是否启用语音播报(默认关闭)。
    /// </summary>
    public bool SoundReminder
    {
        get => _soundReminder;
        set => SetField(ref _soundReminder, value);
    }

    /// <summary>
    /// 悬浮窗上次记录的 X 坐标。
    /// </summary>
    public double WindowX
    {
        get => _windowX;
        set => SetField(ref _windowX, value);
    }

    /// <summary>
    /// 悬浮窗上次记录的 Y 坐标。
    /// </summary>
    public double WindowY
    {
        get => _windowY;
        set => SetField(ref _windowY, value);
    }

    /// <summary>
    /// 属性变更通知事件:任一设置项变化时触发,供绑定刷新。
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// 属性变更时触发 PropertyChanged 事件。
    /// </summary>
    /// <typeparam name="T">属性值类型</typeparam>
    /// <param name="field">属性背后字段引用</param>
    /// <param name="value">新值</param>
    /// <param name="propertyName">属性名,自动获取</param>
    /// <returns>值是否发生了变化</returns>
    protected bool SetField<T>(ref T field, T value, [System.Runtime.CompilerServices.CallerMemberName] string? propertyName = null)
    {
        // 值未变化则不触发通知
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;

        // 通知 UI 绑定刷新
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}
