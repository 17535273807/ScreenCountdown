using ScreenCountdown.Models;

namespace ScreenCountdown.Services;

/// <summary>
/// 设置持久化服务:负责加载、防抖保存、落盘应用设置。
/// </summary>
public interface ISettingsService
{
    /// <summary>
    /// 当前设置实例(单例对象,全程复用,便于绑定)。
    /// </summary>
    AppSettings Settings { get; }

    /// <summary>
    /// 是否为首次运行(启动时配置文件不存在)。
    /// </summary>
    bool IsFirstRun { get; }

    /// <summary>
    /// 立即落盘保存(跳过防抖)。
    /// </summary>
    void SaveNow();

    /// <summary>
    /// 请求防抖保存(500ms 内无后续修改才真正写文件)。
    /// </summary>
    void Save();
}
