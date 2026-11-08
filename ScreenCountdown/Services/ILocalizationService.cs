using System.ComponentModel;

namespace ScreenCountdown.Services;

/// <summary>
/// 多语言服务:基于 resx 资源,支持运行时切换并通知界面刷新。
/// 键值通过索引器 this["KeyName"] 获取,配合 INPC 实现绑定刷新。
/// </summary>
public interface ILocalizationService : INotifyPropertyChanged
{
    /// <summary>
    /// 按键取本地化字符串。
    /// </summary>
    /// <param name="key">资源键</param>
    /// <returns>本地化字符串;键不存在时返回键名本身</returns>
    string this[string key] { get; }

    /// <summary>
    /// 当前语言设置:"" 跟随系统 / "zh-CN" / "en-US"。
    /// </summary>
    string CurrentLanguage { get; }

    /// <summary>
    /// 切换界面语言。
    /// </summary>
    /// <param name="languageCode">语言代码:""/"zh-CN"/"en-US"</param>
    void SetLanguage(string languageCode);

    /// <summary>
    /// 语言切换完成事件(供托盘菜单等非绑定场景重建文本)。
    /// </summary>
    event EventHandler? LanguageChanged;
}
