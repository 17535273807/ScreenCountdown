namespace ScreenCountdown.Services;

/// <summary>
/// 开机自启服务:通过 HKCU\Software\Microsoft\Windows\CurrentVersion\Run 注册表项实现。
/// </summary>
public interface IAutoStartService
{
    /// <summary>
    /// 当前是否已启用开机自启。
    /// </summary>
    bool IsEnabled { get; }

    /// <summary>
    /// 启用或禁用开机自启。
    /// </summary>
    /// <param name="enabled">true 写入注册表,false 移除注册表项</param>
    void SetEnabled(bool enabled);
}
