using System.IO;
using System.Text.Json;
using System.Windows.Threading;
using ScreenCountdown.Models;

namespace ScreenCountdown.Services.Impl;

/// <summary>
/// 设置持久化服务实现:JSON 存储于 %AppData%\ScreenCountdown\settings.json,带 500ms 防抖。
/// </summary>
public class SettingsService : ISettingsService
{
    /// <summary>
    /// 防抖写盘定时器。
    /// </summary>
    private readonly DispatcherTimer _debounceTimer;

    /// <summary>
    /// 是否为首次运行(加载时配置文件不存在)。
    /// </summary>
    public bool IsFirstRun { get; }

    /// <summary>
    /// JSON 序列化选项:缩进美化,便于人工排查;允许 NaN 字面量(未记录的窗口坐标)。
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals
    };

    /// <summary>
    /// 设置文件完整路径。
    /// </summary>
    private static string SettingsFilePath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ScreenCountdown",
            "settings.json");

    /// <summary>
    /// 当前设置实例。
    /// </summary>
    public AppSettings Settings { get; }

    /// <summary>
    /// 构造:加载已有设置并初始化防抖定时器。
    /// </summary>
    public SettingsService()
    {
        // 加载持久化的设置(不存在则用默认值,并标记首次运行)
        var (loaded, exists) = Load();
        Settings = loaded;
        IsFirstRun = !exists;

        // 防抖定时器:500ms 内无新保存请求才真正写盘
        _debounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _debounceTimer.Tick += (_, _) =>
        {
            // 停表并落盘
            _debounceTimer.Stop();
            SaveNow();
        };
    }

    /// <summary>
    /// 请求防抖保存:重启 500ms 防抖计时,合并短时间内的多次修改后再落盘。
    /// </summary>
    public void Save()
    {
        // 重启防抖计时,合并短时间内的多次修改
        _debounceTimer.Stop();
        _debounceTimer.Start();
    }

    /// <summary>
    /// 立即落盘保存:跳过防抖,直接把当前设置序列化为 JSON 写入文件。
    /// </summary>
    public void SaveNow()
    {
        try
        {
            // 确保目录存在后写入 JSON
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsFilePath)!);
            File.WriteAllText(SettingsFilePath, JsonSerializer.Serialize(Settings, JsonOptions));
        }
        catch (IOException)
        {
            // 写盘失败(占用/权限)时静默忽略,下次保存再尝试
        }
        catch (System.Text.Json.JsonException)
        {
            // 序列化异常(异常数据)时静默忽略,下次保存再尝试
        }
    }

    /// <summary>
    /// 从磁盘加载设置;文件不存在或损坏时返回默认设置。
    /// </summary>
    /// <returns>加载到的设置对象,以及配置文件是否存在</returns>
    private static (AppSettings Settings, bool Exists) Load()
    {
        // 文件存在才尝试反序列化
        if (File.Exists(SettingsFilePath))
        {
            try
            {
                var json = File.ReadAllText(SettingsFilePath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json);
                if (loaded is not null)
                {
                    return (loaded, true);
                }
            }
            catch (IOException)
            {
                // 读取失败时退回默认设置
            }
            catch (System.Text.Json.JsonException)
            {
                // JSON 损坏时退回默认设置
            }
        }

        // 默认设置(文件不存在 = 首次运行)
        return (new AppSettings(), false);
    }
}
