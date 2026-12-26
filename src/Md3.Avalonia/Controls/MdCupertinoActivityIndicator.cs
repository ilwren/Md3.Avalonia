using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Md3.Avalonia.Motion;

namespace Md3.Avalonia.Controls;

// Template part, not a separate public component. The adaptive wrapper owns accessible semantics.
internal sealed class MdCupertinoActivityIndicator : Control
{
    public static readonly StyledProperty<double> SizeProperty = AvaloniaProperty.Register<MdCupertinoActivityIndicator, double>(
        nameof(Size), 36, coerce: static (_, size) => double.IsFinite(size) ? Math.Max(0, size) : 36);
    public static readonly StyledProperty<IBrush?> StrokeBrushProperty =
        AvaloniaProperty.Register<MdCupertinoActivityIndicator, IBrush?>(nameof(StrokeBrush));

    private const int SpokeCount = 12;
    private const double FramesPerSecond = 12;
    private readonly DispatcherTimer _timer;
    private readonly List<Visual> _ancestors = [];
    private long _lastTick;
    private double _framePosition;
    private bool _attached;

    static MdCupertinoActivityIndicator()
    {
        AffectsRender<MdCupertinoActivityIndicator>(SizeProperty, StrokeBrushProperty);
        AffectsMeasure<MdCupertinoActivityIndicator>(SizeProperty);
        MdMotion.SchemeProperty.Changed.AddClassHandler<MdCupertinoActivityIndicator>((control, _) => control.UpdateAnimation());
        IsEffectivelyEnabledProperty.Changed.AddClassHandler<MdCupertinoActivityIndicator>((control, _) => control.UpdateAnimation());
        IsVisibleProperty.Changed.AddClassHandler<MdCupertinoActivityIndicator>((control, _) => control.UpdateAnimation());
    }

    public MdCupertinoActivityIndicator()
    {
        _timer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(1000 / FramesPerSecond) };
        _timer.Tick += OnTick;
    }

    public double Size { get => GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    public IBrush? StrokeBrush { get => GetValue(StrokeBrushProperty); set => SetValue(StrokeBrushProperty, value); }

    protected override Size MeasureOverride(Size availableSize) => new(Size, Size);

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var size = Math.Min(Bounds.Width, Bounds.Height);
        if (!double.IsFinite(size) || size <= 0 || StrokeBrush is null) return;
        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        var inner = size * 0.20;
        var outer = size * 0.40;
        var pen = new Pen(StrokeBrush, Math.Max(1, size * 0.08), lineCap: PenLineCap.Round);
        for (var i = 0; i < SpokeCount; i++)
        {
            var angle = i * Math.Tau / SpokeCount - Math.PI / 2;
            var x = Math.Cos(angle);
            var y = Math.Sin(angle);
            var age = (Phase - i + SpokeCount) % SpokeCount;
            using (context.PushOpacity(0.18 + 0.82 * (SpokeCount - 1 - age) / (SpokeCount - 1)))
                context.DrawLine(pen, new Point(center.X + x * inner, center.Y + y * inner),
                    new Point(center.X + x * outer, center.Y + y * outer));
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;
        UnsubscribeAncestors();
        foreach (var ancestor in this.GetVisualAncestors())
        {
            ancestor.PropertyChanged += OnAncestorPropertyChanged;
            _ancestors.Add(ancestor);
        }
        UpdateAnimation();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _attached = false;
        UnsubscribeAncestors();
        UpdateAnimation();
        base.OnDetachedFromVisualTree(e);
    }

    private void OnAncestorPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == IsVisibleProperty) UpdateAnimation();
    }

    private void UnsubscribeAncestors()
    {
        foreach (var ancestor in _ancestors) ancestor.PropertyChanged -= OnAncestorPropertyChanged;
        _ancestors.Clear();
    }

    private void UpdateAnimation()
    {
        if (_timer is null) return; // property changes may occur during construction
        var scheme = MdMotion.GetScheme(this);
        var run = _attached && IsEffectivelyVisible && IsEffectivelyEnabled &&
                  scheme is MdMotionScheme.Standard or MdMotionScheme.Expressive;
        if (run && !_timer.IsEnabled)
        {
            _lastTick = Stopwatch.GetTimestamp();
            _timer.Start();
        }
        else if (!run && _timer.IsEnabled)
        {
            _timer.Stop();
            _lastTick = 0;
        }
        InvalidateVisual();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var now = Stopwatch.GetTimestamp();
        var elapsed = Stopwatch.GetElapsedTime(_lastTick, now);
        _lastTick = now;
        Advance(elapsed);
    }

    internal int Phase => (int)_framePosition;
    internal bool IsAnimationRunning => _timer.IsEnabled;
    internal void Advance(TimeSpan elapsed)
    {
        if (!_timer.IsEnabled || elapsed <= TimeSpan.Zero) return;
        // Bound delayed frames so resuming a stalled UI does not jump through many rotations.
        _framePosition = (_framePosition + Math.Min(elapsed.TotalSeconds, 0.25) * FramesPerSecond) % SpokeCount;
        InvalidateVisual();
    }
}
