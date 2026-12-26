using System.ComponentModel;
using System.Globalization;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Md3.Avalonia.Controls;
using Md3.Avalonia.Localization;
using Md3.Avalonia.Motion;
using Xunit;

namespace Md3.Avalonia.HeadlessTests;

public sealed class MdAdaptiveProgressTests
{
    [AvaloniaFact]
    public void Cupertino_Activity_Replaces_Ring_Only_In_Indeterminate_Mode()
    {
        var model = new Model { Value = 42 };
        var control = Create();
        control.Bind(MdAdaptiveProgressIndicator.ValueProperty, new Binding(nameof(Model.Value)) { Source = model, Mode = BindingMode.TwoWay });
        var window = Show(control);
        try
        {
            var activity = Assert.Single(control.GetVisualDescendants().OfType<MdCupertinoActivityIndicator>());
            Assert.Equal(36, activity.Bounds.Width);
            Assert.Equal(36, activity.Bounds.Height);
            Assert.NotNull(activity.StrokeBrush);
            Assert.Empty(control.GetVisualDescendants().OfType<MdCircularProgressIndicator>());
            control.IsIndeterminate = false;
            Refresh(window);
            Assert.False(activity.IsAnimationRunning);
            Assert.Empty(control.GetVisualDescendants().OfType<MdCupertinoActivityIndicator>());
            var ring = Assert.Single(control.GetVisualDescendants().OfType<MdCircularProgressIndicator>());
            Assert.False(ring.IsIndeterminate);
            Assert.Equal(42, ring.Value);
            model.Value = 70;
            Refresh(window);
            Assert.Equal(70, ring.Value);
            control.Platform = MdAdaptivePlatform.Material;
            control.IsIndeterminate = true;
            Refresh(window);
            Assert.True(Assert.Single(control.GetVisualDescendants().OfType<MdCircularProgressIndicator>()).IsIndeterminate);
            control.Platform = MdAdaptivePlatform.Cupertino;
            Refresh(window);
            Assert.Single(control.GetVisualDescendants().OfType<MdCupertinoActivityIndicator>());
            Assert.Equal(70, control.Value);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Motion_Visibility_And_Detach_Stop_And_Resume_Activity()
    {
        var control = Create();
        var container = new Border { Child = control };
        MdMotion.SetScheme(container, MdMotionScheme.Standard);
        var window = Show(container);
        try
        {
            var activity = Assert.Single(control.GetVisualDescendants().OfType<MdCupertinoActivityIndicator>());
            Assert.True(activity.IsAnimationRunning);
            var phase = activity.Phase;
            activity.Advance(TimeSpan.FromMilliseconds(200));
            Assert.NotEqual(phase, activity.Phase);
            container.IsVisible = false;
            Assert.False(activity.IsAnimationRunning);
            container.IsVisible = true;
            Assert.True(activity.IsAnimationRunning);
            MdMotion.SetScheme(container, MdMotionScheme.Reduced);
            Assert.False(activity.IsAnimationRunning);
            phase = activity.Phase;
            activity.Advance(TimeSpan.FromSeconds(1));
            Assert.Equal(phase, activity.Phase);
            MdMotion.SetScheme(container, MdMotionScheme.None);
            Assert.False(activity.IsAnimationRunning);
            MdMotion.SetScheme(container, MdMotionScheme.Expressive);
            Assert.True(activity.IsAnimationRunning);
            container.Child = null;
            Assert.False(activity.IsAnimationRunning);
            container.Child = control;
            Refresh(window);
            Assert.True(Assert.Single(control.GetVisualDescendants().OfType<MdCupertinoActivityIndicator>()).IsAnimationRunning);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void Automation_Exposes_One_Progress_Node_Without_A_Fake_Indeterminate_Value()
    {
        var control = Create();
        var window = Show(control);
        try
        {
            var peer = ControlAutomationPeer.CreatePeerForElement(control);
            Assert.Equal(AutomationControlType.ProgressBar, peer.GetAutomationControlType());
            Assert.Null(peer.GetProvider<IRangeValueProvider>());
            Assert.Empty(peer.GetChildren());
            MdLocalization.SetCulture(control, CultureInfo.GetCultureInfo("zh-CN"));
            Assert.Equal("加载中", peer.GetItemStatus());
            control.IsIndeterminate = false;
            var range = Assert.IsAssignableFrom<IRangeValueProvider>(peer.GetProvider<IRangeValueProvider>());
            Assert.True(range.IsReadOnly);
            control.Value = 65;
            Assert.Equal(65, range.Value);
            control.Minimum = 20;
            control.Maximum = 40;
            Refresh(window);
            Assert.Equal(40, range.Value);
            Assert.Equal(40, Assert.Single(control.GetVisualDescendants().OfType<MdCircularProgressIndicator>()).Value);
            Assert.Throws<InvalidOperationException>(() => range.SetValue(20));
            control.IsIndeterminate = true;
            Assert.Null(peer.GetProvider<IRangeValueProvider>());
        }
        finally { window.Close(); }
    }

    private static MdAdaptiveProgressIndicator Create() => new()
    {
        Platform = MdAdaptivePlatform.Cupertino, IsIndeterminate = true, Size = 36,
        HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top
    };
    private static Window Show(Control content)
    {
        var window = new Window { Width = 400, Height = 200, Content = content };
        window.Show();
        Refresh(window);
        return window;
    }
    private static void Refresh(Window window) { window.UpdateLayout(); Dispatcher.UIThread.RunJobs(); }
    private sealed class Model : INotifyPropertyChanged
    {
        private double _value;
        public double Value { get => _value; set { _value = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value))); } }
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}
