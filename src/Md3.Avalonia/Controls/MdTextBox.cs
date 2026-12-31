using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Md3.Avalonia.Localization;
using Md3.Avalonia.Motion;

namespace Md3.Avalonia.Controls;

/// <summary>
/// A cross-platform, lookless Material Design 3 text field. It preserves Avalonia's native
/// TextBox editing, selection, IME and automation behavior while providing an independent theme.
/// </summary>
/// <remarks>
/// Double-click word selection on text without space-separated words (CJK and other non-Latin
/// scripts) is re-anchored to the Unicode word at the caret; the core word walk would otherwise
/// expand to the whole run back to the start of the line, so a second click inside the
/// double-click window turned a selection drag into a selection from the beginning of the field.
/// See <see cref="MdWordSelectionGuard"/>.
/// </remarks>
[PseudoClasses(
    ":filled", ":outlined", ":md-error", ":has-label", ":no-label", ":has-leading-icon",
    ":has-trailing-icon", ":has-prefix", ":has-suffix", ":has-supporting-text",
    ":has-error-text", ":show-counter", ":show-clear-button", ":password", ":has-end-action", ":multiline",
    ":reduced-motion", ":no-motion")]
public class MdTextBox : TextBox
{
    public static readonly StyledProperty<MdTextBoxVariant> VariantProperty =
        AvaloniaProperty.Register<MdTextBox, MdTextBoxVariant>(
            nameof(Variant),
            MdTextBoxVariant.Filled);

    public static readonly StyledProperty<object?> LabelProperty =
        AvaloniaProperty.Register<MdTextBox, object?>(nameof(Label));

    public static readonly StyledProperty<object?> SupportingTextProperty =
        AvaloniaProperty.Register<MdTextBox, object?>(nameof(SupportingText));

    public static readonly StyledProperty<object?> ErrorTextProperty =
        AvaloniaProperty.Register<MdTextBox, object?>(nameof(ErrorText));

    public static readonly StyledProperty<object?> LeadingIconProperty =
        AvaloniaProperty.Register<MdTextBox, object?>(nameof(LeadingIcon));

    public static readonly StyledProperty<object?> TrailingIconProperty =
        AvaloniaProperty.Register<MdTextBox, object?>(nameof(TrailingIcon));

    public static readonly StyledProperty<string?> PrefixTextProperty =
        AvaloniaProperty.Register<MdTextBox, string?>(nameof(PrefixText));

    public static readonly StyledProperty<string?> SuffixTextProperty =
        AvaloniaProperty.Register<MdTextBox, string?>(nameof(SuffixText));

    public static readonly StyledProperty<bool> IsErrorProperty =
        AvaloniaProperty.Register<MdTextBox, bool>(nameof(IsError));

    public static readonly StyledProperty<bool> ShowCharacterCounterProperty =
        AvaloniaProperty.Register<MdTextBox, bool>(nameof(ShowCharacterCounter));

    public static readonly StyledProperty<bool> ShowClearButtonProperty =
        AvaloniaProperty.Register<MdTextBox, bool>(nameof(ShowClearButton));

    public static readonly StyledProperty<bool> IsPasswordProperty =
        AvaloniaProperty.Register<MdTextBox, bool>(nameof(IsPassword));

    public static readonly StyledProperty<MdPasswordRevealMode> PasswordRevealModeProperty =
        AvaloniaProperty.Register<MdTextBox, MdPasswordRevealMode>(nameof(PasswordRevealMode), MdPasswordRevealMode.Temporary);

    public static readonly StyledProperty<IBrush?> LabelBrushProperty =
        AvaloniaProperty.Register<MdTextBox, IBrush?>(nameof(LabelBrush));

    public static readonly StyledProperty<IBrush?> SupportingTextBrushProperty =
        AvaloniaProperty.Register<MdTextBox, IBrush?>(nameof(SupportingTextBrush));

    public static readonly StyledProperty<IBrush?> LeadingIconBrushProperty =
        AvaloniaProperty.Register<MdTextBox, IBrush?>(nameof(LeadingIconBrush));

    public static readonly StyledProperty<IBrush?> TrailingIconBrushProperty =
        AvaloniaProperty.Register<MdTextBox, IBrush?>(nameof(TrailingIconBrush));

    public static readonly StyledProperty<IBrush?> ActiveIndicatorBrushProperty =
        AvaloniaProperty.Register<MdTextBox, IBrush?>(nameof(ActiveIndicatorBrush));

    public static readonly StyledProperty<IBrush?> OutlineLabelBackgroundProperty =
        AvaloniaProperty.Register<MdTextBox, IBrush?>(nameof(OutlineLabelBackground));

    public static readonly DirectProperty<MdTextBox, int> CharacterCountProperty =
        AvaloniaProperty.RegisterDirect<MdTextBox, int>(
            nameof(CharacterCount),
            control => control.CharacterCount);

    public static readonly DirectProperty<MdTextBox, string> CharacterCounterTextProperty =
        AvaloniaProperty.RegisterDirect<MdTextBox, string>(
            nameof(CharacterCounterText),
            control => control.CharacterCounterText);

    private int _characterCount;
    private string _characterCounterText = "0";
    private Button? _clearButton;
    private ToggleButton? _passwordButton;
    private ContentPresenter? _labelPresenter;
    private TextPresenter? _textPresenter;
    private ScrollViewer? _scrollViewer;
    private Grid? _rootGrid;
    private bool? _rootIsMultiline;
    private bool _generatedAutomationName;
    private bool _preserveRevealOnFocusLoss;
    private bool _revealResetWasCoerced;
    private TopLevel? _passwordRoot;
    private IPointer? _touchPointer;
    private Point _touchStart;
    private bool _touchDragging;

    static MdTextBox()
    {
        RevealPasswordProperty.OverrideMetadata<MdTextBox>(new StyledPropertyMetadata<bool>(coerce: (sender, value) =>
        {
            if (sender is MdTextBox { _preserveRevealOnFocusLoss: true } control && !value)
            {
                control._revealResetWasCoerced = true;
                return true;
            }
            return value;
        }));
        VariantProperty.Changed.AddClassHandler<MdTextBox>((control, _) => control.UpdateVariantPseudoClasses());
        LabelProperty.Changed.AddClassHandler<MdTextBox>((control, _) => { control.UpdateContentPseudoClasses(); control.UpdateAccessibility(); });
        SupportingTextProperty.Changed.AddClassHandler<MdTextBox>((control, _) => { control.UpdateContentPseudoClasses(); control.UpdateAccessibility(); });
        ErrorTextProperty.Changed.AddClassHandler<MdTextBox>((control, _) => { control.UpdateContentPseudoClasses(); control.UpdateAccessibility(); });
        LeadingIconProperty.Changed.AddClassHandler<MdTextBox>((control, _) => control.UpdateContentPseudoClasses());
        TrailingIconProperty.Changed.AddClassHandler<MdTextBox>((control, _) => control.UpdateContentPseudoClasses());
        PrefixTextProperty.Changed.AddClassHandler<MdTextBox>((control, _) => control.UpdateContentPseudoClasses());
        SuffixTextProperty.Changed.AddClassHandler<MdTextBox>((control, _) => control.UpdateContentPseudoClasses());
        IsErrorProperty.Changed.AddClassHandler<MdTextBox>((control, _) => { control.UpdateErrorPseudoClass(); control.UpdateAccessibility(); });
        ShowCharacterCounterProperty.Changed.AddClassHandler<MdTextBox>((control, _) => control.UpdateCounterPseudoClass());
        ShowClearButtonProperty.Changed.AddClassHandler<MdTextBox>((control, _) => control.UpdateContentPseudoClasses());
        IsPasswordProperty.Changed.AddClassHandler<MdTextBox>((control, _) => control.UpdatePasswordState());
        PasswordRevealModeProperty.Changed.AddClassHandler<MdTextBox>((control, _) => control.UpdateRevealMode());
        RevealPasswordProperty.Changed.AddClassHandler<MdTextBox>((control, change) => control.OnRevealPasswordChanged(change));
        AcceptsReturnProperty.Changed.AddClassHandler<MdTextBox>((control, _) => control.UpdateContentPseudoClasses());
        TextProperty.Changed.AddClassHandler<MdTextBox>((control, _) => control.UpdateCharacterCounter());
        MaxLengthProperty.Changed.AddClassHandler<MdTextBox>((control, _) => control.UpdateCharacterCounter());
        MdMotion.SchemeProperty.Changed.AddClassHandler<MdTextBox>((control, _) => control.UpdateMotion());
        MdLocalization.CultureProperty.Changed.AddClassHandler<MdTextBox>((control, _) => control.UpdateAccessibility());
    }

    public MdTextBox()
    {
        UpdateVariantPseudoClasses();
        UpdateContentPseudoClasses();
        UpdateErrorPseudoClass();
        UpdateCounterPseudoClass();
        UpdatePasswordState();
        UpdateCharacterCounter();
        AutomationProperties.SetLiveSetting(this, AutomationLiveSetting.Assertive);
        UpdateAccessibility();
        AddHandler(PointerMovedEvent, OnTouchPointerMovedTunnel, RoutingStrategies.Tunnel, handledEventsToo: true);
        MdTextEditingContextMenu.Attach(this, enableTouchSelectionMenu: true);
    }

    public MdTextBoxVariant Variant
    {
        get => GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    public object? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public object? SupportingText
    {
        get => GetValue(SupportingTextProperty);
        set => SetValue(SupportingTextProperty, value);
    }

    public object? ErrorText
    {
        get => GetValue(ErrorTextProperty);
        set => SetValue(ErrorTextProperty, value);
    }

    public object? LeadingIcon
    {
        get => GetValue(LeadingIconProperty);
        set => SetValue(LeadingIconProperty, value);
    }

    public object? TrailingIcon
    {
        get => GetValue(TrailingIconProperty);
        set => SetValue(TrailingIconProperty, value);
    }

    public string? PrefixText
    {
        get => GetValue(PrefixTextProperty);
        set => SetValue(PrefixTextProperty, value);
    }

    public string? SuffixText
    {
        get => GetValue(SuffixTextProperty);
        set => SetValue(SuffixTextProperty, value);
    }

    /// <summary>
    /// Gets or sets an explicit error state. Avalonia data-validation errors continue to use the
    /// inherited <c>:error</c> pseudo-class independently.
    /// </summary>
    public bool IsError
    {
        get => GetValue(IsErrorProperty);
        set => SetValue(IsErrorProperty, value);
    }

    public bool ShowCharacterCounter
    {
        get => GetValue(ShowCharacterCounterProperty);
        set => SetValue(ShowCharacterCounterProperty, value);
    }

    /// <summary>Shows an embedded clear action while the field contains text.</summary>
    public bool ShowClearButton
    {
        get => GetValue(ShowClearButtonProperty);
        set => SetValue(ShowClearButtonProperty, value);
    }

    /// <summary>Enables password masking and an embedded reveal/hide action.</summary>
    public bool IsPassword
    {
        get => GetValue(IsPasswordProperty);
        set => SetValue(IsPasswordProperty, value);
    }

    /// <summary>
    /// Controls whether revealing a password is temporary (hidden on focus loss or an outside
    /// press) or persistent until the reveal action is clicked again. Defaults to temporary.
    /// </summary>
    public MdPasswordRevealMode PasswordRevealMode
    {
        get => GetValue(PasswordRevealModeProperty);
        set => SetValue(PasswordRevealModeProperty, value);
    }

    public IBrush? LabelBrush
    {
        get => GetValue(LabelBrushProperty);
        set => SetValue(LabelBrushProperty, value);
    }

    public IBrush? SupportingTextBrush
    {
        get => GetValue(SupportingTextBrushProperty);
        set => SetValue(SupportingTextBrushProperty, value);
    }

    public IBrush? LeadingIconBrush
    {
        get => GetValue(LeadingIconBrushProperty);
        set => SetValue(LeadingIconBrushProperty, value);
    }

    public IBrush? TrailingIconBrush
    {
        get => GetValue(TrailingIconBrushProperty);
        set => SetValue(TrailingIconBrushProperty, value);
    }

    public IBrush? ActiveIndicatorBrush
    {
        get => GetValue(ActiveIndicatorBrushProperty);
        set => SetValue(ActiveIndicatorBrushProperty, value);
    }

    public IBrush? OutlineLabelBackground
    {
        get => GetValue(OutlineLabelBackgroundProperty);
        set => SetValue(OutlineLabelBackgroundProperty, value);
    }

    public int CharacterCount
    {
        get => _characterCount;
        private set => SetAndRaise(CharacterCountProperty, ref _characterCount, value);
    }

    public string CharacterCounterText
    {
        get => _characterCounterText;
        private set => SetAndRaise(CharacterCounterTextProperty, ref _characterCounterText, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        if (_clearButton is not null)
        {
            _clearButton.Click -= OnClearButtonClick;
        }
        if (_passwordButton is not null)
        {
            _passwordButton.Click -= OnPasswordButtonClick;
        }

        base.OnApplyTemplate(e);
        _clearButton = e.NameScope.Find<Button>("PART_ClearButton");
        _passwordButton = e.NameScope.Find<ToggleButton>("PART_PasswordButton");
        _labelPresenter = e.NameScope.Find<ContentPresenter>("PART_Label");
        _textPresenter = e.NameScope.Find<TextPresenter>("PART_TextPresenter");
        _scrollViewer = e.NameScope.Find<ScrollViewer>("PART_ScrollViewer");
        _rootGrid = e.NameScope.Find<Grid>("PART_Root");
        _rootIsMultiline = null;
        if (_clearButton is not null)
        {
            _clearButton.Click += OnClearButtonClick;
        }
        if (_passwordButton is not null)
        {
            _passwordButton.Click += OnPasswordButtonClick;
        }
        UpdateRootLayout();
        UpdateMotion();
    }

    // The core places the caret and anchors word selection from StringUtils word walks, which
    // treat a CJK run as one word spanning back to the line start. Re-derive that range after
    // the fact instead of overriding the core's pointer pipeline.
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        if (e.Pointer.Type == PointerType.Touch && e.Pointer.IsPrimary &&
            e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _touchPointer = e.Pointer;
            _touchStart = e.GetPosition(this);
            _touchDragging = false;
        }

        base.OnPointerPressed(e);
        MdWordSelectionGuard.CorrectAfterPress(this, e, _textPresenter);
        MdTextCaretSynchronizer.CopyCollapsedPresenterCaretToTextBox(this, _textPresenter);
    }

    private void OnTouchPointerMovedTunnel(object? sender, PointerEventArgs e)
    {
        if (e.Pointer.Type != PointerType.Touch || !ReferenceEquals(e.Pointer, _touchPointer) ||
            SelectionStart != SelectionEnd)
            return;

        var delta = e.GetPosition(this) - _touchStart;
        if (HasTouchScroll(delta))
            _touchDragging = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        // The native TextBox moves the caret (and suppresses gesture recognition) once a touch
        // leaves its radius. In a scrollable field, let the ScrollContentPresenter recognizer
        // own that movement, including its chaining and inertia; taps and short fields retain the
        // native touch-caret behavior. A selection remains draggable by touch or its handles.
        if (e.Pointer.Type == PointerType.Touch && ReferenceEquals(e.Pointer, _touchPointer) &&
            _touchDragging && HasTouchScroll() && SelectionStart == SelectionEnd)
            return;

        base.OnPointerMoved(e);
        MdWordSelectionGuard.ExtendDuringMove(this, e, _textPresenter);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        var wasTouchScroll = e.Pointer.Type == PointerType.Touch && ReferenceEquals(e.Pointer, _touchPointer) &&
            _touchDragging && HasTouchScroll() && SelectionStart == SelectionEnd;
        if (ReferenceEquals(e.Pointer, _touchPointer))
        {
            _touchPointer = null;
            _touchDragging = false;
        }

        if (!wasTouchScroll)
            base.OnPointerReleased(e);
        MdWordSelectionGuard.ClearOnRelease(this, e);
        if (!wasTouchScroll)
            MdTextCaretSynchronizer.CopyCollapsedPresenterCaretToTextBox(this, _textPresenter);
    }

    private bool HasTouchScroll(Vector? delta = null)
    {
        if (_scrollViewer is not { } viewer)
            return false;

        var maximum = viewer.ScrollBarMaximum;
        return (viewer.HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled && maximum.X > 0.5 &&
                (delta is null || Math.Abs(delta.Value.X) > 5)) ||
               (viewer.VerticalScrollBarVisibility != ScrollBarVisibility.Disabled && maximum.Y > 0.5 &&
                (delta is null || Math.Abs(delta.Value.Y) > 5));
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        MdTextCaretSynchronizer.CopyCollapsedPresenterCaretToTextBox(this, _textPresenter);
        base.OnTextInput(e);
        MdTextCaretSynchronizer.CopyTextBoxStateToPresenter(this, _textPresenter);
    }

    private void UpdateMotion()
    {
        var scheme = MdMotion.GetScheme(this);
        PseudoClasses.Set(":reduced-motion", scheme == MdMotionScheme.Reduced);
        PseudoClasses.Set(":no-motion", scheme == MdMotionScheme.None);
        if (_labelPresenter is not null)
            _labelPresenter.Transitions = MdMotionTransitions.Collect(
                MdMotionTransitions.CreateTransform(this, RenderTransformProperty, MdMotionSpeed.Fast),
                MdMotionTransitions.CreateBrush(this, ForegroundProperty, MdMotionSpeed.Fast));
    }

    private void OnClearButtonClick(object? sender, RoutedEventArgs e)
    {
        SetCurrentValue(TextProperty, string.Empty);
        Focus();
        e.Handled = true;
    }

    private void OnPasswordButtonClick(object? sender, RoutedEventArgs e)
    {
        if (!IsPassword || _passwordButton is null)
            return;

        SetCurrentValue(RevealPasswordProperty, !RevealPassword);
        e.Handled = true;
    }

    private void OnRevealPasswordChanged(AvaloniaPropertyChangedEventArgs change)
    {
        if (_passwordButton is not null && _passwordButton.IsChecked != change.GetNewValue<bool>())
            _passwordButton.SetCurrentValue(ToggleButton.IsCheckedProperty, change.GetNewValue<bool>());
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _passwordRoot = TopLevel.GetTopLevel(this);
        _passwordRoot?.AddHandler(PointerPressedEvent, OnRootPointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _passwordRoot?.RemoveHandler(PointerPressedEvent, OnRootPointerPressed);
        _passwordRoot = null;
        _touchPointer = null;
        _touchDragging = false;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnRootPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (IsPassword && PasswordRevealMode == MdPasswordRevealMode.Temporary && RevealPassword &&
            e.Source is Visual source && source != this && !this.IsVisualAncestorOf(source) &&
            !(IsFocused && source.GetSelfAndVisualAncestors().OfType<TextSelectionHandle>().Any()))
            SetCurrentValue(RevealPasswordProperty, false);
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        // Avalonia resets RevealPassword unconditionally in its lost-focus handler. Coerce only
        // that native write so bindings and the presenter never observe a transient false value;
        // the rest of the native selection/IME cleanup still runs normally.
        _preserveRevealOnFocusLoss = IsPassword && PasswordRevealMode == MdPasswordRevealMode.Persistent && RevealPassword;
        _revealResetWasCoerced = false;
        try
        {
            base.OnLostFocus(e);
        }
        finally
        {
            _preserveRevealOnFocusLoss = false;
            if (_revealResetWasCoerced)
            {
                _revealResetWasCoerced = false;
                // Keep Avalonia's uncoerced value aligned too, for a later explicit CoerceValue.
                SetCurrentValue(RevealPasswordProperty, true);
            }
        }
    }

    private void UpdateRevealMode()
    {
        if (IsPassword && PasswordRevealMode == MdPasswordRevealMode.Temporary && !IsFocused)
            SetCurrentValue(RevealPasswordProperty, false);
    }

    private void UpdateVariantPseudoClasses()
    {
        var isOutlined = Variant == MdTextBoxVariant.Outlined;
        PseudoClasses.Set(":filled", !isOutlined);
        PseudoClasses.Set(":outlined", isOutlined);
    }

    private void UpdateContentPseudoClasses()
    {
        var hasLabel = Label is not null;
        PseudoClasses.Set(":has-label", hasLabel);
        PseudoClasses.Set(":no-label", !hasLabel);
        PseudoClasses.Set(":has-leading-icon", LeadingIcon is not null);
        PseudoClasses.Set(":has-trailing-icon", TrailingIcon is not null);
        PseudoClasses.Set(":has-prefix", !string.IsNullOrEmpty(PrefixText));
        PseudoClasses.Set(":has-suffix", !string.IsNullOrEmpty(SuffixText));
        PseudoClasses.Set(":has-supporting-text", SupportingText is not null);
        PseudoClasses.Set(":has-error-text", ErrorText is not null);
        PseudoClasses.Set(":show-clear-button", ShowClearButton);
        PseudoClasses.Set(":has-end-action", TrailingIcon is not null || ShowClearButton || IsPassword);
        PseudoClasses.Set(":multiline", AcceptsReturn);
        UpdateRootLayout();
    }

    private void UpdateRootLayout()
    {
        if (_rootGrid is null || _rootIsMultiline == AcceptsReturn)
            return;

        _rootGrid.RowDefinitions = new RowDefinitions(AcceptsReturn ? "*,Auto" : "Auto,Auto");
        _rootIsMultiline = AcceptsReturn;
    }

    private void UpdatePasswordState()
    {
        PseudoClasses.Set(":password", IsPassword);
        SetCurrentValue(PasswordCharProperty, IsPassword ? '●' : '\0');
        if (!IsPassword)
        {
            SetCurrentValue(RevealPasswordProperty, false);
        }
        UpdateContentPseudoClasses();
    }

    private void UpdateErrorPseudoClass() => PseudoClasses.Set(":md-error", IsError);

    private void UpdateAccessibility()
    {
        var currentName = AutomationProperties.GetName(this);
        var label = AccessibleText(Label);
        if (!string.IsNullOrWhiteSpace(label) && (string.IsNullOrWhiteSpace(currentName) || _generatedAutomationName))
        {
            AutomationProperties.SetName(this, label);
            _generatedAutomationName = true;
        }

        var error = AccessibleText(ErrorText);
        var supporting = AccessibleText(SupportingText);
        var hasError = IsError || !string.IsNullOrWhiteSpace(error);
        AutomationProperties.SetHelpText(this, hasError
            ? string.IsNullOrWhiteSpace(error)
                ? MdLocalization.GetString("InvalidValue", this)
                : MdLocalization.Format("ErrorPrefix", this, error)
            : supporting);
    }

    private static string? AccessibleText(object? value) => value switch
    {
        null => null,
        TextBlock textBlock => textBlock.Text,
        ContentControl { Content: string text } => text,
        _ => value.ToString()
    };

    private void UpdateCounterPseudoClass() =>
        PseudoClasses.Set(":show-counter", ShowCharacterCounter);

    private void UpdateCharacterCounter()
    {
        CharacterCount = Text?.Length ?? 0;
        CharacterCounterText = MaxLength > 0
            ? $"{CharacterCount}/{MaxLength}"
            : CharacterCount.ToString(System.Globalization.CultureInfo.CurrentCulture);
    }
}
