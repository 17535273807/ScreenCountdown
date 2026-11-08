using System.Threading;
using System.Windows;
using Prism.Ioc;
using Prism.Unity;
using ScreenCountdown.Services;
using ScreenCountdown.Services.Impl;
using ScreenCountdown.Views;

namespace ScreenCountdown;

/// <summary>
/// 应用入口:Prism 启动、服务注册、单实例保护、托盘初始化。
/// </summary>
public partial class App : PrismApplication
{
    /// <summary>
    /// 单实例互斥体。
    /// </summary>
    private static Mutex? _singleInstanceMutex;

    /// <summary>
    /// 托盘服务引用(退出时释放)。
    /// </summary>
    private ITrayService? _trayService;

    /// <summary>
    /// 创建主窗口(悬浮卡片)。
    /// </summary>
    /// <returns>主窗口实例</returns>
    protected override Window CreateShell() => Container.Resolve<CountdownOverlayView>();

    /// <summary>
    /// 注册服务与对话框。
    /// </summary>
    /// <param name="containerRegistry">容器注册器</param>
    protected override void RegisterTypes(IContainerRegistry containerRegistry)
    {
        // 各服务均为单例,保证状态全局共享
        containerRegistry.RegisterSingleton<ISettingsService, SettingsService>();
        containerRegistry.RegisterSingleton<ICountdownService, CountdownService>();
        containerRegistry.RegisterSingleton<IReminderService, ReminderService>();
        containerRegistry.RegisterSingleton<ILocalizationService, LocalizationService>();
        containerRegistry.RegisterSingleton<IAutoStartService, AutoStartService>();
        containerRegistry.RegisterSingleton<ITrayService, TrayService>();
    }

    /// <summary>
    /// 应用启动收尾:语言、托盘初始化、开机自启状态。
    /// </summary>
    protected override void OnInitialized()
    {
        base.OnInitialized();

        // 应用保存的语言设置
        var settings = Container.Resolve<ISettingsService>().Settings;
        Container.Resolve<ILocalizationService>().SetLanguage(settings.Language);

        // 初始化托盘并接驳其请求事件
        _trayService = Container.Resolve<ITrayService>();
        _trayService.Initialize(MainWindow);

        // 托盘请求 → 显示/隐藏悬浮窗
        _trayService.ToggleVisibilityRequested += (_, _) =>
        {
            // 可见则隐藏,否则恢复显示并置顶激活
            var win = MainWindow;
            if (win.IsVisible)
            {
                win.Hide();
            }
            else
            {
                win.Show();
                win.Activate();
            }
        };

        // 托盘请求 → 退出应用
        _trayService.ExitRequested += (_, _) => Shutdown();

        // 开机自启状态以注册表为准回写设置,保持一致
        var autoStart = Container.Resolve<IAutoStartService>();
        if (settings.AutoStart != autoStart.IsEnabled)
        {
            autoStart.SetEnabled(settings.AutoStart);
        }

        // 首次运行立即落盘配置(写 settings.json + 自启动注册表)
        var settingsService = Container.Resolve<ISettingsService>();
        if (settingsService.IsFirstRun)
        {
            settingsService.SaveNow();
            VoiceLog("首次运行,已写入默认配置");
        }
    }

    /// <summary>
    /// 写一行启动诊断日志(与语音日志同文件)。
    /// </summary>
    /// <param name="message">日志内容</param>
    private static void VoiceLog(string message)
    {
        try
        {
            // 时间戳 + 内容追加写入
            var line = $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}";
            var path = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ScreenCountdown",
                "voice.log");
            System.IO.File.AppendAllText(path, line);
        }
        catch (System.IO.IOException)
        {
            // 日志写失败不影响主流程
        }
    }

    /// <summary>
    /// 应用启动:单实例保护,重复启动直接退出。
    /// </summary>
    /// <param name="e">启动参数</param>
    protected override void OnStartup(StartupEventArgs e)
    {
        // 命名互斥体检测重复启动
        _singleInstanceMutex = new Mutex(true, @"Global\ScreenCountdown_SingleInstance", out var isNew);
        if (!isNew)
        {
            // 已有实例在运行,直接结束当前进程
            Shutdown();
            return;
        }

        base.OnStartup(e);
    }

    /// <summary>
    /// 应用退出:释放互斥体与托盘资源(容器未就绪时跳过,避免退出崩溃)。
    /// </summary>
    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            // 容器未初始化(如启动早期退出)则跳过资源清理
            if (Container is not null)
            {
                // 落盘保存并释放资源
                Container.Resolve<ISettingsService>().SaveNow();
                (_trayService as IDisposable)?.Dispose();
            }
        }
        catch (Exception)
        {
            // 退出清理失败不阻塞退出流程
        }
        finally
        {
            _singleInstanceMutex?.Dispose();
        }

        base.OnExit(e);
    }
}
