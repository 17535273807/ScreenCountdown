using Microsoft.Win32;

namespace ScreenCountdown.Services.Impl;

/// <summary>
/// 开机自启服务实现:在当前用户注册表 Run 键写入/移除本程序路径。
/// </summary>
public class AutoStartService : IAutoStartService
{
    /// <summary>
    /// 注册表 Run 键完整路径。
    /// </summary>
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>
    /// 注册表值名称。
    /// </summary>
    private const string ValueName = "ScreenCountdown";

    /// <summary>
    /// 当前是否已启用开机自启:检查注册表 Run 键下是否存在本程序值。
    /// </summary>
    public bool IsEnabled
    {
        get
        {
            // 读取 Run 键下是否存在本程序值
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            return key?.GetValue(ValueName) is not null;
        }
    }

    /// <summary>
    /// 启用或禁用开机自启:启用时在当前用户 Run 键写入本程序路径,禁用时移除该值。
    /// </summary>
    /// <param name="enabled">true 写入注册表,false 移除注册表项</param>
    public void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);

        // 启用:写入带引号的程序路径,禁用:删除该值
        if (enabled)
        {
            key.SetValue(ValueName, $"\"{Environment.ProcessPath}\"");
        }
        else if (key.GetValue(ValueName) is not null)
        {
            key.DeleteValue(ValueName);
        }
    }
}
