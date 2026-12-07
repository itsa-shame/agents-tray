using AgentsTray.WinUI.Components.Tips.Models;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace AgentsTray.WinUI.Components.Tips;

public sealed partial class SessionTipView : UserControl
{
    public static readonly DependencyProperty TipProperty = DependencyProperty.Register(
        nameof(Tip), typeof(SessionTip), typeof(SessionTipView), new PropertyMetadata(SessionTip.Empty));

    public SessionTipView()
    {
        InitializeComponent();
    }

    public SessionTip Tip
    {
        get => (SessionTip)GetValue(TipProperty);
        set => SetValue(TipProperty, value);
    }
}
