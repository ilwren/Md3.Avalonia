using System.Reflection;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Md3.Avalonia.Controls;
using Xunit;

namespace Md3.Avalonia.HeadlessTests;

public sealed class MdTextBoxTouchTests
{
    private const string LongLine = "Avalonia Material Design 3 long text navigation and editing with a stable caret. ";
    private static long s_timestamp = 10_000;
    private static long s_pointerId;

    [AvaloniaFact]
    public void Touch_Tap_Places_Caret_And_Material_Selection_Handle_Is_Available()
    {
        using var host = Show(new MdTextBox { Width = 220, Text = string.Concat(Enumerable.Repeat(LongLine, 5)) });
        host.Box.Focus();
        Dispatcher.UIThread.RunJobs();

        var point = GlyphPoint(host, 8, 0.2);
        Touch(host.Window, point, point);

        Assert.Equal(8, host.Box.CaretIndex);
        Assert.Equal(8, host.Presenter.CaretIndex);
        Assert.Equal(host.Box.CaretIndex, host.Box.SelectionStart);
        Assert.Equal(host.Box.CaretIndex, host.Box.SelectionEnd);

        var handle = host.Window.GetVisualDescendants().OfType<TextSelectionHandle>()
            .FirstOrDefault(control => control.IsEffectivelyVisible);
        Assert.NotNull(handle);
        Assert.Contains(handle.GetVisualDescendants().OfType<Border>(),
            control => control.Name == "PART_Indicator" && control.Bounds.Width > 0);
    }

    [AvaloniaFact]
    public void Touch_Hold_Selects_A_Word_And_Opens_The_Localized_Editing_Menu()
    {
        using var host = Show(new MdTextBox { Width = 300, Text = string.Concat(Enumerable.Repeat(LongLine, 3)) });
        host.Box.Focus();
        Dispatcher.UIThread.RunJobs();
        var menu = host.Box.ContextMenu!;
        var holdingObserved = false;
        host.Box.AddHandler(InputElement.HoldingEvent, (_, _) => holdingObserved = true,
            RoutingStrategies.Bubble, handledEventsToo: true);
        Assert.False(menu.IsOpen);

        var point = GlyphPoint(host, 12, 0.2);
        Touch(host.Window, point, point, () =>
        {
            var deadline = DateTime.UtcNow.AddSeconds(2);
            while (!menu.IsOpen && DateTime.UtcNow < deadline)
            {
                Thread.Sleep(20);
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
                // RunJobs only promotes elapsed timers after executing a queued operation.
                Dispatcher.UIThread.Post(static () => { }, DispatcherPriority.Background);
                Dispatcher.UIThread.RunJobs();
            }
            var visibleHandles = host.Window.GetVisualDescendants().OfType<TextSelectionHandle>()
                .Count(control => control.IsEffectivelyVisible);
            Assert.True(menu.IsOpen,
                $"holding a word must open the Material editing menu on the first hold; holding={holdingObserved}, selection=[{host.Box.SelectionStart},{host.Box.SelectionEnd}], visible handles={visibleHandles}");
        });

        Assert.NotEqual(host.Box.SelectionStart, host.Box.SelectionEnd);
        Assert.Contains(menu.Items.OfType<MenuItem>(), item => item.InputGesture?.Key == Key.C && item.IsEnabled);
        Assert.NotNull(menu.Theme);
    }

    [AvaloniaFact]
    public void Touch_Reveal_Button_Toggles_Password_Without_Stealing_Focus()
    {
        var box = new MdTextBox { Width = 300, IsPassword = true, Text = "secret" };
        using var host = Show(box);
        host.Box.Focus();
        Dispatcher.UIThread.RunJobs();
        var reveal = host.Box.GetVisualDescendants().OfType<ToggleButton>()
            .Single(control => control.Name == "PART_PasswordButton");
        var point = reveal.TranslatePoint(new Point(reveal.Bounds.Width / 2, reveal.Bounds.Height / 2), host.Window)!.Value;

        Touch(host.Window, point, point);
        Assert.True(host.Box.RevealPassword);
        Assert.True(host.Box.IsFocused);
        Touch(host.Window, point, point);
        Assert.False(host.Box.RevealPassword);
        Assert.True(host.Box.IsFocused);
    }

    [AvaloniaFact]
    public void Touch_Swipe_Long_Single_Line_Scrolls_Without_Moving_The_Caret()
    {
        var box = new MdTextBox { Width = 220, Text = string.Concat(Enumerable.Repeat(LongLine, 5)) };
        ScrollViewer.SetHorizontalScrollBarVisibility(box, ScrollBarVisibility.Hidden);
        using var host = Show(box);
        host.ScrollViewer.IsScrollInertiaEnabled = false;
        host.Box.Focus();
        host.Box.CaretIndex = 4;
        Dispatcher.UIThread.RunJobs();

        Assert.True(host.ScrollViewer.ScrollBarMaximum.X > 0);
        var start = host.ScrollViewer.TranslatePoint(
            new Point(host.ScrollViewer.Bounds.Width - 18, host.ScrollViewer.Bounds.Height / 2), host.Window)!.Value;
        var end = start.WithX(start.X - 100);
        Touch(host.Window, start, end);

        Assert.True(host.ScrollViewer.Offset.X > 0,
            $"touch swipe must scroll a long single line; offset={host.ScrollViewer.Offset}, extent={host.ScrollViewer.Extent}, viewport={host.ScrollViewer.Viewport}");
        Assert.Equal(4, host.Box.CaretIndex);
        Assert.Equal(4, host.Box.SelectionStart);
        Assert.Equal(4, host.Box.SelectionEnd);
    }

    [AvaloniaFact]
    public void Touch_Swipe_Long_Multiline_Field_Scrolls_Vertically_Without_Moving_The_Caret()
    {
        var box = new MdTextBox
        {
            Width = 260,
            Height = 120,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Text = string.Concat(Enumerable.Repeat("A long line that wraps in a narrow mobile text field.\n", 18))
        };
        ScrollViewer.SetVerticalScrollBarVisibility(box, ScrollBarVisibility.Auto);
        using var host = Show(box);
        host.ScrollViewer.IsScrollInertiaEnabled = false;
        host.Box.Focus();
        host.Box.CaretIndex = 0;
        Dispatcher.UIThread.RunJobs();

        Assert.True(host.ScrollViewer.ScrollBarMaximum.Y > 0,
            $"fixed multiline height must create a finite viewport; extent={host.ScrollViewer.Extent}, viewport={host.ScrollViewer.Viewport}");
        var start = host.ScrollViewer.TranslatePoint(
            new Point(host.ScrollViewer.Bounds.Width / 2, host.ScrollViewer.Bounds.Height - 15), host.Window)!.Value;
        var end = start.WithY(start.Y - 65);
        Touch(host.Window, start, end);

        Assert.True(host.ScrollViewer.Offset.Y > 0,
            $"touch swipe must scroll a long multiline field; offset={host.ScrollViewer.Offset}");
        Assert.Equal(0, host.Box.CaretIndex);
        Assert.Equal(0, host.Box.SelectionStart);
        Assert.Equal(0, host.Box.SelectionEnd);
    }

    [AvaloniaFact]
    public void Multiline_Caret_At_Last_Line_Is_Brought_Into_The_Fixed_Viewport()
    {
        var text = string.Concat(Enumerable.Repeat("A long mobile text field line.\n", 18));
        var box = new MdTextBox
        {
            Width = 260,
            Height = 120,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Text = text
        };
        ScrollViewer.SetVerticalScrollBarVisibility(box, ScrollBarVisibility.Auto);
        using var host = Show(box);
        host.Box.Focus();
        host.Box.CaretIndex = text.Length;
        Dispatcher.UIThread.RunJobs();

        Assert.True(host.ScrollViewer.ScrollBarMaximum.Y > 0);
        Assert.True(host.ScrollViewer.Offset.Y > 0,
            $"the last caret line must be visible in a fixed-height field; offset={host.ScrollViewer.Offset}");
        Assert.Equal(text.Length, host.Presenter.CaretIndex);
    }

    [AvaloniaFact]
    public void Home_And_End_Scroll_The_Long_Line_To_The_Caret()
    {
        var text = string.Concat(Enumerable.Repeat(LongLine, 5));
        var box = new MdTextBox { Width = 220, Text = text };
        ScrollViewer.SetHorizontalScrollBarVisibility(box, ScrollBarVisibility.Hidden);
        using var host = Show(box);
        host.Box.Focus();
        Dispatcher.UIThread.RunJobs();

        host.Window.KeyPress(Key.End, RawInputModifiers.None, PhysicalKey.End, null);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(text.Length, host.Box.CaretIndex);
        Assert.True(host.ScrollViewer.Offset.X > 0,
            $"End must reveal the caret at the right edge; offset={host.ScrollViewer.Offset}");

        host.Window.KeyPress(Key.Home, RawInputModifiers.None, PhysicalKey.Home, null);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, host.Box.CaretIndex);
        Assert.Equal(0, host.ScrollViewer.Offset.X);
    }

    private static Point GlyphPoint(Host host, int index, double fraction)
    {
        var rect = host.Presenter.TextLayout.HitTestTextPosition(index);
        return host.Presenter.TranslatePoint(
            new Point(rect.Left + rect.Width * fraction, rect.Top + rect.Height / 2), host.Window)!.Value;
    }

    private static void Touch(Window window, Point start, Point end, Action? afterPress = null)
    {
        var platform = window.PlatformImpl ?? throw new InvalidOperationException("headless platform is unavailable");
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        // The headless package exposes mouse/keyboard helpers, but not touch. Avalonia marks the raw
        // input plumbing as private API, so reference assemblies omit its members; use runtime reflection.
        var input = platform.GetType().GetProperty("Input", flags)?.GetValue(platform) as Delegate
            ?? throw new InvalidOperationException("headless input is unavailable");
        var root = platform.GetType().GetProperty("InputRoot", flags)?.GetValue(platform) as IInputRoot
            ?? throw new InvalidOperationException("headless input root is unavailable");
        var device = Activator.CreateInstance(typeof(TouchDevice), nonPublic: true)
            ?? throw new InvalidOperationException("headless touch device is unavailable");
        using var deviceLifetime = (IDisposable)device;
        var constructor = typeof(RawPointerEventArgs).GetConstructors(flags)
            .Single(candidate => candidate.GetParameters().Length == 6 && candidate.GetParameters()[4].ParameterType == typeof(Point));
        var pointerId = typeof(RawPointerEventArgs).GetProperty("RawPointerId", flags)
            ?? throw new InvalidOperationException("headless raw pointer identifier is unavailable");
        var id = Interlocked.Increment(ref s_pointerId);
        Flush();
        var hit = window.InputHitTest(start);
        Assert.True(hit is Visual visual && visual.GetSelfAndVisualAncestors().OfType<MdTextBox>().Any(),
            $"touch start {start} must hit the field; hit={hit}");

        void Send(RawPointerEventType type, Point point)
        {
            var raw = constructor.Invoke([device, unchecked((ulong)Interlocked.Add(ref s_timestamp, 16)), root,
                type, point, type == RawPointerEventType.TouchEnd ? RawInputModifiers.None : RawInputModifiers.LeftMouseButton]);
            pointerId.SetValue(raw, id);
            input.DynamicInvoke(raw);
            Flush();
        }

        Send(RawPointerEventType.TouchBegin, start);
        afterPress?.Invoke();
        if (start != end)
        {
            for (var i = 1; i <= 8; i++)
            {
                var t = (double)i / 8;
                Send(RawPointerEventType.TouchUpdate, new Point(start.X + (end.X - start.X) * t,
                    start.Y + (end.Y - start.Y) * t));
            }
        }
        Send(RawPointerEventType.TouchEnd, end);
    }

    private static void Flush()
    {
        // Match the headless mouse/keyboard helpers: hit testing uses the compositor scene, so
        // dispatcher jobs alone do not necessarily publish the latest layout before raw input.
        for (var i = 0; i < 10; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
        Dispatcher.UIThread.RunJobs();
    }

    private sealed record Host(Window Window, MdTextBox Box, TextPresenter Presenter, ScrollViewer ScrollViewer) : IDisposable
    {
        public void Dispose() => Window.Close();
    }

    private static Host Show(MdTextBox box)
    {
        var window = new Window
        {
            Width = 700,
            Height = 500,
            Content = new StackPanel
            {
                Margin = new Thickness(40),
                Spacing = 20,
                Children = { box }
            }
        };
        window.Show();
        Flush();

        var presenter = box.GetVisualDescendants().OfType<TextPresenter>().Single(control => control.Name == "PART_TextPresenter");
        var viewer = box.GetVisualDescendants().OfType<ScrollViewer>().Single(control => control.Name == "PART_ScrollViewer");
        Assert.True(presenter.Bounds.Width > 0);
        Assert.True(viewer.Bounds.Width > 0);
        return new Host(window, box, presenter, viewer);
    }
}
