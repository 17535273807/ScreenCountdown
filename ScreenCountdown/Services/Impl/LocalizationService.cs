using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace ScreenCountdown.Services.Impl;

/// <summary>
/// 多语言服务实现:ResourceManager 直接读取嵌入的 Strings 资源(默认中文 + en-US 卫星)。
/// </summary>
public class LocalizationService : ILocalizationService
{
    /// <summary>
    /// 资源管理器(指向嵌入资源基名)。
    /// </summary>
    private static readonly ResourceManager Resource =
        new("ScreenCountdown.Assets.Strings", typeof(LocalizationService).Assembly);

    /// <summary>
    /// 当前语言设置。
    /// </summary>
    private string _currentLanguage = string.Empty;

    /// <summary>
    /// 当前语言设置:"" 跟随系统 / "zh-CN" / "en-US"。
    /// </summary>
    public string CurrentLanguage => _currentLanguage;

    /// <summary>
    /// 语言切换完成事件(供托盘菜单、悬浮窗右键菜单等非绑定场景重建文本)。
    /// </summary>
    public event EventHandler? LanguageChanged;

    /// <summary>
    /// 属性变更通知事件:语言切换时以空属性名通知全部绑定刷新。
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// 按键取本地化字符串。
    /// </summary>
    /// <param name="key">资源键</param>
    /// <returns>本地化字符串</returns>
    public string this[string key]
    {
        get
        {
            // 按当前 UI 文化取值,键缺失时返回键名便于排查
            var value = Resource.GetString(key, CultureInfo.CurrentUICulture);
            return value ?? key;
        }
    }

    /// <summary>
    /// 切换界面语言:应用 UI 文化,记录用户选择,并通知绑定与订阅方整体刷新。
    /// </summary>
    /// <param name="languageCode">语言代码:""/"zh-CN"/"en-US"</param>
    public void SetLanguage(string languageCode)
    {
        // 解析目标文化:空 = 跟随系统(中文系统用中文,其余用英文)
        var cultureName = string.IsNullOrEmpty(languageCode)
            ? DetermineSystemLanguage()
            : languageCode;

        // 应用文化并记录用户选择
        CultureInfo.CurrentUICulture = new CultureInfo(cultureName);
        _currentLanguage = languageCode;

        // 通知绑定与订阅方整体刷新
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// 依据系统语言推断默认语言代码。
    /// </summary>
    /// <returns>"zh-CN" 或 "en-US"</returns>
    private static string DetermineSystemLanguage()
    {
        // 中文系系统回落中文,其余一律英文
        var name = CultureInfo.InstalledUICulture.Name;
        return name.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? "zh-CN" : "en-US";
    }
}
