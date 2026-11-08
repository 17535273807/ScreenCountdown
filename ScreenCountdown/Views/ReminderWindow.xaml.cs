using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace ScreenCountdown.Views;

/// <summary>
/// 到点提醒弹窗:屏幕正中央全屏遮罩 + 居中卡片,点击任意位置停止提醒。
/// </summary>
public partial class ReminderWindow : Window
{
    /// <summary>
    /// 用户点击后的回调(由 ReminderService 注入,用于停止提醒)。
    /// </summary>
    private readonly Action? _onStop;

    /// <summary>
    /// 构造:填入本地化文案并挂接停止回调。
    /// </summary>
    /// <param name="title">提醒标题(如"时间到!")</param>
    /// <param name="hint">提示语(如"点击任意位置停止提醒")</param>
    /// <param name="onStop">停止提醒回调</param>
    public ReminderWindow(string title, string hint, Action onStop)
    {
        InitializeComponent();
        TitleText.Text = title;
        HintText.Text = hint;
        _onStop = onStop;

        // 置于全屏正中央(多显示器时居主屏)
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = SystemParameters.WorkArea.Left
               + (SystemParameters.WorkArea.Width - Width) / 2;
        Top = SystemParameters.WorkArea.Top
              + (SystemParameters.WorkArea.Height - Height) / 2;
    }

    /// <summary>
    /// 点击任意位置:触发停止提醒并关闭弹窗。
    /// </summary>
    /// <param name="sender">事件源</param>
    /// <param name="e">事件参数</param>
    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // 先执行业务回调再关闭窗口
        _onStop?.Invoke();
        Close();
    }
}
