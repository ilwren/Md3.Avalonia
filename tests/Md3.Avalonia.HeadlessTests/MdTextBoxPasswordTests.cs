using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Md3.Avalonia.Controls;
using Xunit;

namespace Md3.Avalonia.HeadlessTests;

public sealed class MdTextBoxPasswordTests
{
    [AvaloniaFact]
    public void Temporary_Is_Default_And_Hides_On_Outside_Click_Without_Requiring_Focus_Change()
    {
        var box = new MdTextBox { IsPassword = true, Text = "secret", Width = 320 };
        var outside = new Button { Content = "Outside", Width = 100, Height = 40, Focusable = false };
        using var host = Show(box, outside);
        var reveal = RevealButton(box);

        Assert.Equal(MdPasswordRevealMode.Temporary, box.PasswordRevealMode);
        Assert.Equal('●', box.PasswordChar);
        Assert.False(box.RevealPassword);
        Assert.False(reveal.IsChecked);
        Assert.False(reveal.Focusable);

        box.Focus();
        Dispatcher.UIThread.RunJobs();
        PointerInput.Click(reveal);
        Assert.True(box.RevealPassword);
        Assert.True(reveal.IsChecked);
        Assert.True(box.IsFocused);

        PointerInput.Click(outside);
        Assert.False(box.RevealPassword);
        Assert.False(reveal.IsChecked);
    }

    [AvaloniaFact]
    public void Temporary_Hides_On_Focus_Loss_And_Second_Reveal_Click()
    {
        var box = new MdTextBox { IsPassword = true, Text = "secret", Width = 320 };
        var outside = new Button { Content = "Outside" };
        using var host = Show(box, outside);
        var reveal = RevealButton(box);

        box.Focus();
        Dispatcher.UIThread.RunJobs();
        PointerInput.Click(reveal);
        Assert.True(box.RevealPassword);
        PointerInput.Click(reveal);
        Assert.False(box.RevealPassword);
        Assert.False(reveal.IsChecked);

        PointerInput.Click(reveal);
        Assert.True(box.RevealPassword);
        outside.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.False(box.IsFocused);
        Assert.False(box.RevealPassword);
        Assert.False(reveal.IsChecked);
    }

    [AvaloniaFact]
    public void Persistent_Survives_Outside_Click_And_Focus_Loss_Until_Second_Reveal_Click()
    {
        var box = new MdTextBox
        {
            IsPassword = true,
            PasswordRevealMode = MdPasswordRevealMode.Persistent,
            Text = "secret",
            Width = 320
        };
        var outside = new Button { Content = "Outside" };
        using var host = Show(box, outside);
        var reveal = RevealButton(box);

        box.Focus();
        Dispatcher.UIThread.RunJobs();
        PointerInput.Click(reveal);
        Assert.True(box.RevealPassword);
        Assert.True(reveal.IsChecked);

        var sawHidden = false;
        box.PropertyChanged += (_, change) =>
        {
            if (change.Property == TextBox.RevealPasswordProperty && !change.GetNewValue<bool>())
                sawHidden = true;
        };

        PointerInput.Click(outside);
        outside.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.False(box.IsFocused);
        Assert.True(box.RevealPassword);
        box.CoerceValue(TextBox.RevealPasswordProperty);
        Assert.True(box.RevealPassword);
        Assert.True(reveal.IsChecked);
        Assert.False(sawHidden, "persistent reveal must not publish Avalonia's temporary false value during focus loss");

        PointerInput.Click(reveal);
        Assert.False(box.RevealPassword);
        Assert.False(reveal.IsChecked);
    }

    [AvaloniaFact]
    public void Switching_To_Temporary_While_Unfocused_And_Disabling_Password_Masks_Again()
    {
        var box = new MdTextBox
        {
            IsPassword = true,
            PasswordRevealMode = MdPasswordRevealMode.Persistent,
            Text = "secret",
            Width = 320
        };
        var outside = new Button { Content = "Outside" };
        using var host = Show(box, outside);
        var reveal = RevealButton(box);

        PointerInput.Click(reveal);
        Assert.True(box.RevealPassword);
        outside.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.False(box.IsFocused);
        box.PasswordRevealMode = MdPasswordRevealMode.Temporary;
        Assert.False(box.RevealPassword);

        box.PasswordRevealMode = MdPasswordRevealMode.Persistent;
        PointerInput.Click(reveal);
        Assert.True(box.RevealPassword);
        box.IsPassword = false;
        Assert.Equal('\0', box.PasswordChar);
        Assert.False(box.RevealPassword);
        Assert.False(reveal.IsVisible);
    }

    private static ToggleButton RevealButton(MdTextBox box) => box.GetVisualDescendants()
        .OfType<ToggleButton>().Single(control => control.Name == "PART_PasswordButton");

    private static WindowScope Show(MdTextBox box, Control outside)
    {
        var window = new Window
        {
            Width = 600,
            Height = 260,
            Content = new StackPanel
            {
                Margin = new Thickness(32),
                Spacing = 20,
                Children = { box, outside }
            }
        };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return new WindowScope(window);
    }

    private sealed class WindowScope(Window window) : IDisposable
    {
        public void Dispose() => window.Close();
    }
}
