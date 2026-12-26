using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Md3.Avalonia.Localization;

namespace Md3.Avalonia.Controls;

internal sealed class MdAdaptiveProgressAutomationPeer : ControlAutomationPeer, IRangeValueProvider
{
    private readonly MdAdaptiveProgressIndicator _indicator;
    private string? _status;
    private double _minimum, _maximum, _value;

    public MdAdaptiveProgressAutomationPeer(MdAdaptiveProgressIndicator owner) : base(owner)
    {
        _indicator = owner;
        _status = GetItemStatusCore();
        _minimum = Minimum; _maximum = Maximum; _value = Value;
        owner.PropertyChanged += (_, e) =>
        {
            if (e.Property == MdAdaptiveProgressIndicator.MinimumProperty ||
                e.Property == MdAdaptiveProgressIndicator.MaximumProperty || e.Property == MdAdaptiveProgressIndicator.ValueProperty)
            {
                var minimum = Minimum; var maximum = Maximum; var value = Value;
                if (!owner.IsIndeterminate)
                {
                    if (minimum != _minimum) RaisePropertyChangedEvent(RangeValuePatternIdentifiers.MinimumProperty, _minimum, minimum);
                    if (maximum != _maximum) RaisePropertyChangedEvent(RangeValuePatternIdentifiers.MaximumProperty, _maximum, maximum);
                    if (value != _value) RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, _value, value);
                }
                _minimum = minimum; _maximum = maximum; _value = value;
            }
            if (e.Property == MdAdaptiveProgressIndicator.IsIndeterminateProperty || e.Property == MdLocalization.CultureProperty)
            {
                var status = GetItemStatusCore();
                if (status != _status) RaisePropertyChangedEvent(AutomationElementIdentifiers.ItemStatusProperty, _status, status);
                _status = status;
            }
            if (e.Property == AutomationProperties.ItemStatusProperty) _status = GetItemStatusCore();
        };
    }

    protected override object? GetProviderCore(Type providerType) =>
        providerType == typeof(IRangeValueProvider) && _indicator.IsIndeterminate ? null : base.GetProviderCore(providerType);
    protected override IReadOnlyList<AutomationPeer>? GetChildrenCore() => null;
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ProgressBar;
    protected override string? GetItemStatusCore()
    {
        var status = base.GetItemStatusCore();
        return !string.IsNullOrWhiteSpace(status) ? status : _indicator.IsIndeterminate ? MdLocalization.GetString("Loading", _indicator) : null;
    }
    public bool IsReadOnly => true;
    // Mirror the determinate ring's RangeBase coercion for finite input values.
    public double Minimum => double.IsFinite(_indicator.Minimum) ? _indicator.Minimum : 0;
    public double Maximum => Math.Max(Minimum, double.IsFinite(_indicator.Maximum) ? _indicator.Maximum : 100);
    public double Value => Math.Clamp(double.IsFinite(_indicator.Value) ? _indicator.Value : Minimum, Minimum, Maximum);
    public double SmallChange => double.NaN;
    public double LargeChange => double.NaN;
    public void SetValue(double value) => throw new InvalidOperationException("Progress is read-only.");
}
