using System.ComponentModel;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Md3.Avalonia.Controls;
using Md3.Avalonia.Motion;
using Xunit;

namespace Md3.Avalonia.HeadlessTests;

public sealed class MdAdaptiveSwitchTests
{
    [AvaloniaFact]
    public void Cupertino_Template_Has_Distinct_Track_And_Thumb_And_Uses_Theme_Colors()
    {
        var control = Create();
        MdMotion.SetScheme(control, MdMotionScheme.None);
        var window = Show(control);
        try
        {
            var track = Part(control, "PART_CupertinoTrack");
            var thumb = Part(control, "PART_CupertinoThumb");
            Assert.Equal(51, track.Bounds.Width);
            Assert.Equal(31, track.Bounds.Height);
            Assert.Equal(27, thumb.Bounds.Width);
            Assert.True(control.Bounds.Height >= 48);
            var offColor = Assert.IsAssignableFrom<ISolidColorBrush>(track.Background).Color;
            var off = thumb.TranslatePoint(new Point(thumb.Bounds.Width / 2, thumb.Bounds.Height / 2), window)!.Value;
            control.IsChecked = true;
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            var on = thumb.TranslatePoint(new Point(thumb.Bounds.Width / 2, thumb.Bounds.Height / 2), window)!.Value;
            var onColor = Assert.IsAssignableFrom<ISolidColorBrush>(track.Background).Color;
            Assert.True(on.X > off.X + 15);
            Assert.NotEqual(offColor, onColor);
            Assert.Empty(control.GetVisualDescendants().OfType<MdIcon>());
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Pointer_Keyboard_And_Toggle_Automation_Keep_TwoWay_Binding()
    {
        var model = new Model();
        var control = Create();
        control.Bind(MdAdaptiveSwitch.IsCheckedProperty, new Binding(nameof(Model.Value)) { Source = model, Mode = BindingMode.TwoWay });
        MdMotion.SetScheme(control, MdMotionScheme.None);
        var window = Show(control);
        try
        {
            var track = Part(control, "PART_CupertinoTrack");
            var point = track.TranslatePoint(new Point(track.Bounds.Width / 2, track.Bounds.Height / 2), window)!.Value;
            window.MouseMove(point, RawInputModifiers.None);
            window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
            window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.True(control.IsChecked);
            Assert.True(model.Value);
            Assert.True(control.Focus());
            window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            Dispatcher.UIThread.RunJobs();
            Assert.False(control.IsChecked);
            Assert.False(model.Value);
            var peer = ControlAutomationPeer.CreatePeerForElement(control);
            var toggle = Assert.IsAssignableFrom<IToggleProvider>(peer.GetProvider<IToggleProvider>());
            toggle.Toggle();
            Assert.True(control.IsChecked);
            Assert.True(model.Value);
            control.IsEnabled = false;
            window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            Assert.True(control.IsChecked);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Switching_Platform_Rebuilds_Template_Without_Losing_State_Or_Binding()
    {
        var model = new Model { Value = true };
        var control = Create();
        control.Bind(MdAdaptiveSwitch.IsCheckedProperty, new Binding(nameof(Model.Value)) { Source = model, Mode = BindingMode.TwoWay });
        var window = Show(control);
        try
        {
            Assert.NotNull(Part(control, "PART_CupertinoTrack"));
            control.Platform = MdAdaptivePlatform.Material;
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            Assert.NotNull(Part(control, "PART_Track"));
            Assert.DoesNotContain(control.GetVisualDescendants().OfType<Border>(), b => b.Name == "PART_CupertinoTrack");
            Assert.True(control.IsChecked);
            model.Value = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(control.IsChecked);
            control.Platform = MdAdaptivePlatform.Cupertino;
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            Assert.NotNull(Part(control, "PART_CupertinoTrack"));
            Assert.False(control.IsChecked);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Thumb_Respects_Rtl_And_Motion_Scheme_Changes()
    {
        var control = Create();
        control.FlowDirection = FlowDirection.RightToLeft;
        MdMotion.SetScheme(control, MdMotionScheme.None);
        var window = Show(control);
        try
        {
            var track = Part(control, "PART_CupertinoTrack");
            var thumb = Part(control, "PART_CupertinoThumb");
            var off = thumb.TranslatePoint(new Point(thumb.Bounds.Width / 2, thumb.Bounds.Height / 2), window)!.Value;
            control.IsChecked = true;
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            var on = thumb.TranslatePoint(new Point(thumb.Bounds.Width / 2, thumb.Bounds.Height / 2), window)!.Value;
            Assert.True(on.X < off.X - 15);
            Assert.Null(track.Transitions);
            Assert.Null(thumb.Transitions);
            MdMotion.SetScheme(control, MdMotionScheme.Standard);
            Assert.NotNull(track.Transitions);
            Assert.NotNull(thumb.Transitions);
            MdMotion.SetScheme(control, MdMotionScheme.Reduced);
            Assert.Null(thumb.Transitions);
            MdMotion.SetScheme(control, MdMotionScheme.None);
            Assert.Null(track.Transitions);
        }
        finally { window.Close(); }
    }

    private static MdAdaptiveSwitch Create() => new()
    {
        Platform = MdAdaptivePlatform.Cupertino,
        Content = "Wi-Fi",
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Top
    };
    private static Window Show(Control control)
    {
        var window = new Window { Width = 400, Height = 200, Content = control };
        window.Show();
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        return window;
    }
    private static Border Part(Control control, string name) =>
        Assert.Single(control.GetVisualDescendants().OfType<Border>(), border => border.Name == name);
    private sealed class Model : INotifyPropertyChanged
    {
        private bool _value;
        public bool Value { get => _value; set { _value = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value))); } }
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
