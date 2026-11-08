using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Hardcodet.Wpf.TaskbarNotification;
using MaterialDesignThemes.Wpf;
using Prism.Ioc;

namespace ScreenCountdown.Services.Impl;

/// <summary>
/// 托盘常驻服务实现:基于 Hardcodet TaskbarIcon,图标由代码绘制(时钟造型),
/// 右键菜单带图标(显隐/语言/自启/退出);时长编辑在悬浮窗展开区完成。
/// </summary>
public class TrayService : ITrayService, IDisposable
{
    /// <summary>
    /// 容器(用于解析设置/自启等服务)。
    /// </summary>
    private readonly IContainerProvider _container;

    /// <summary>
    /// 托盘图标实例。
    /// </summary>
    private TaskbarIcon? _icon;

    /// <summary>
    /// 生成的图标对象(退出时释放)。
    /// </summary>
    private System.Drawing.Icon? _generatedIcon;

    /// <summary>
    /// 主悬浮窗引用。
    /// </summary>
    private Window? _mainWindow;

    // ---------- 请求事件 ----------

    /// <summary>
    /// 请求显示/隐藏悬浮窗事件(托盘左键或菜单"显示/隐藏"触发)。
    /// </summary>
    public event EventHandler? ToggleVisibilityRequested;

    /// <summary>
    /// 请求退出应用事件(菜单"退出"触发)。
    /// </summary>
    public event EventHandler? ExitRequested;

    /// <summary>
    /// 构造:记录容器。
    /// </summary>
    /// <param name="container">Prism 容器提供器</param>
    public TrayService(IContainerProvider container)
    {
        _container = container;
    }

    /// <summary>
    /// 初始化并显示托盘图标:生成时钟图标、挂接左键显隐与右键菜单,并随语言切换重建菜单。
    /// </summary>
    /// <param name="mainWindow">主悬浮窗(用于菜单归属与显隐)</param>
    public void Initialize(Window mainWindow)
    {
        _mainWindow = mainWindow;

        // 代码绘制时钟图标(无需外部 ico 资源)
        _generatedIcon = CreateClockIcon(32);

        // 创建托盘图标并挂接鼠标事件
        _icon = new TaskbarIcon
        {
            ToolTipText = _container.Resolve<ILocalizationService>()["AppName"],
            Icon = _generatedIcon
        };
        _icon.TrayLeftMouseUp += (_, _) => ToggleVisibilityRequested?.Invoke(this, EventArgs.Empty);

        // 构建右键菜单
        RebuildTrayMenu();

        // 语言切换后重建菜单文本
        _container.Resolve<ILocalizationService>().LanguageChanged += (_, _) => RebuildTrayMenu();
    }

    /// <summary>
    /// 构建右键菜单(托盘与悬浮窗共用):显隐/语言/自启/退出,均带图标,勾选状态按当前设置绘制。
    /// </summary>
    /// <param name="includeVisibilityToggle">是否包含"显示/隐藏"项(悬浮窗自身菜单不需要)</param>
    /// <returns>构建好的菜单</returns>
    public ContextMenu CreateMenu(bool includeVisibilityToggle = true)
    {
        var loc = _container.Resolve<ILocalizationService>();
        var settings = _container.Resolve<ISettingsService>().Settings;

        // 半透明深色菜单贴合毛玻璃风格;ThemeAssist 强制子菜单弹层也走深色(否则二级弹层是白底)
        var menu = new ContextMenu
        {
            Background = new SolidColorBrush(Color.FromArgb(240, 24, 26, 38)),
            Foreground = Brushes.White
        };
        ThemeAssist.SetTheme(menu, BaseTheme.Dark);

        // 显隐(悬浮窗自身菜单不含此项)
        if (includeVisibilityToggle)
        {
            menu.Items.Add(CreateItem(loc["MenuToggleVisibility"], PackIconKind.Eye, () =>
                ToggleVisibilityRequested?.Invoke(this, EventArgs.Empty)));
            menu.Items.Add(CreateSeparator());
        }

        // ============ 语言子菜单(单选) ============
        var languageMenu = CreateItem(loc["MenuLanguage"], PackIconKind.Translate, null);
        foreach (var (code, name) in new[]
                 {
                     (string.Empty, loc["LangSystem"]),
                     ("zh-CN", loc["LangChinese"]),
                     ("en-US", loc["LangEnglish"])
                 })
        {
            var langCode = code;
            var item = new MenuItem
            {
                Header = name,
                Foreground = Brushes.White,
                Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0)),
                IsCheckable = true,
                IsChecked = settings.Language == langCode
            };
            item.Click += (_, _) =>
            {
                // 先更新并持久化语言设置,再切语言(切语言会触发菜单重建,勾选才能反映新值)
                settings.Language = langCode;
                _container.Resolve<ISettingsService>().SaveNow();
                _container.Resolve<ILocalizationService>().SetLanguage(langCode);
            };
            languageMenu.Items.Add(item);
        }
        menu.Items.Add(languageMenu);

        // ============ 开机自启(勾选项) ============
        var autoStartItem = new MenuItem
        {
            Header = loc["MenuAutoStart"],
            Foreground = Brushes.White,
            Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0)),
            IsCheckable = true,
            IsChecked = settings.AutoStart
        };
        autoStartItem.Click += (_, _) =>
        {
            // 同步注册表并持久化
            var enabled = autoStartItem.IsChecked;
            _container.Resolve<IAutoStartService>().SetEnabled(enabled);
            settings.AutoStart = enabled;
            _container.Resolve<ISettingsService>().SaveNow();
        };
        menu.Items.Add(CreateIconItem(loc["MenuAutoStart"], PackIconKind.Power, autoStartItem));

        // ============ 语音播报(勾选项) ============
        var voiceReminderItem = new MenuItem
        {
            Header = loc["MenuVoiceReminder"],
            Foreground = Brushes.White,
            Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0)),
            IsCheckable = true,
            IsChecked = settings.SoundReminder
        };
        voiceReminderItem.Click += (_, _) =>
        {
            // 记录并持久化语音播报开关
            settings.SoundReminder = voiceReminderItem.IsChecked;
            _container.Resolve<ISettingsService>().SaveNow();
        };
        menu.Items.Add(CreateIconItem(loc["MenuVoiceReminder"], PackIconKind.RecordVoiceOver, voiceReminderItem));

        // 退出
        menu.Items.Add(CreateSeparator());
        menu.Items.Add(CreateItem(loc["MenuExit"], PackIconKind.ExitToApp,
            () => ExitRequested?.Invoke(this, EventArgs.Empty)));

        return menu;
    }

    /// <summary>
    /// 按当前语言重建托盘右键菜单。
    /// </summary>
    private void RebuildTrayMenu()
    {
        // 托盘未初始化时跳过
        if (_icon is null)
        {
            return;
        }

        _icon.ContextMenu = CreateMenu();
    }

    /// <inheritdoc />
    public void SetTooltip(string tooltip)
    {
        // 托盘未初始化时跳过
        if (_icon is null)
        {
            return;
        }

        // 更新悬浮提示文本
        _icon.ToolTipText = tooltip;
    }

    // ---------- 菜单项构建辅助 ----------

    /// <summary>
    /// 创建菜单分隔线(半透明白)。
    /// </summary>
    /// <returns>分隔线</returns>
    private static Separator CreateSeparator() => new()
    {
        Background = new SolidColorBrush(Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF))
    };

    /// <summary>
    /// 创建带图标的菜单项。
    /// </summary>
    /// <param name="header">菜单文本</param>
    /// <param name="kind">图标类型</param>
    /// <param name="onClick">点击回调(可空,用于纯父级菜单)</param>
    /// <returns>菜单项</returns>
    private static MenuItem CreateItem(string header, PackIconKind kind, Action? onClick)
    {
        var item = new MenuItem
        {
            Header = header,
            Foreground = Brushes.White,
            Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0))
        };
        item.Icon = CreateIcon(kind);

        // 有回调才挂点击事件(父级子菜单不挂)
        if (onClick is not null)
        {
            item.Click += (_, _) => onClick();
        }

        return item;
    }

    /// <summary>
    /// 给已有菜单项(如勾选项)补图标并返回。
    /// </summary>
    /// <param name="header">菜单文本</param>
    /// <param name="kind">图标类型</param>
    /// <param name="item">已配置好的菜单项</param>
    /// <returns>同一菜单项</returns>
    private static MenuItem CreateIconItem(string header, PackIconKind kind, MenuItem item)
    {
        item.Header = header;
        item.Icon = CreateIcon(kind);
        return item;
    }

    /// <summary>
    /// 创建 16×16 菜单图标(浅色,贴合深色菜单)。
    /// </summary>
    /// <param name="kind">图标类型</param>
    /// <returns>图标元素</returns>
    private static PackIcon CreateIcon(PackIconKind kind) => new()
    {
        Kind = kind,
        Width = 16,
        Height = 16,
        Foreground = new SolidColorBrush(Color.FromRgb(0xB8, 0xC0, 0xD8))
    };

    /// <summary>
    /// 用 DrawingVisual 绘制一枚圆形时钟图标并包装为 ICO 格式。
    /// </summary>
    /// <param name="size">图标边长(像素)</param>
    /// <returns>生成的图标对象</returns>
    private static System.Drawing.Icon CreateClockIcon(int size)
    {
        // 用 DrawingVisual 绘制:渐变圆盘 + 指针
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            var center = size / 2.0;

            // 底盘:蓝紫渐变填充圆
            var brush = new LinearGradientBrush(
                Color.FromRgb(0x7C, 0x4D, 0xFF),
                Color.FromRgb(0x18, 0xC8, 0xFF),
                new Point(0, 0),
                new Point(1, 1));
            dc.DrawEllipse(brush, new Pen(new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)), size * 0.05), new Point(center, center), center * 0.86, center * 0.86);

            // 分针与时针:白色圆头线条
            var pen = new Pen(Brushes.White, size * 0.08) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            dc.DrawLine(pen, new Point(center, center), new Point(center, center * 0.45));
            dc.DrawLine(pen, new Point(center, center), new Point(center * 1.4, center));
        }

        // 渲染为 PNG 位图数据
        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));

        // PNG 数据打包进 ICO 容器(Vista+ 支持压缩图标)
        byte[] pngData;
        using (var pngStream = new MemoryStream())
        {
            encoder.Save(pngStream);
            pngData = pngStream.ToArray();
        }

        using var icoStream = new MemoryStream();
        using var writer = new BinaryWriter(icoStream);

        // ICONDIR:类型 1 = 图标,数量 1
        writer.Write((short)0);
        writer.Write((short)1);
        writer.Write((short)1);

        // ICONDIRENTRY:宽高、色板 0、保留 0、位平面 1、位深 32
        writer.Write((byte)size);
        writer.Write((byte)size);
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write((short)1);
        writer.Write((short)32);

        // PNG 数据长度与偏移(紧跟目录头 22 字节)
        writer.Write(pngData.Length);
        writer.Write(22);
        writer.Write(pngData);

        // 从内存流构造 Icon
        icoStream.Position = 0;
        return new System.Drawing.Icon(icoStream);
    }

    /// <summary>
    /// 释放托盘图标与生成的 Icon 对象(应用退出时调用)。
    /// </summary>
    public void Dispose()
    {
        // 释放托盘图标与生成的 Icon 对象
        _icon?.Dispose();
        _generatedIcon?.Dispose();
    }
}
