using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Md3.Avalonia.Localization;

namespace Md3.Avalonia.Controls;

internal sealed class MdAdaptiveProgressAutomationPeer : ControlAutomationPeer, IRangeValueProvider
{
    private readonly MdAdaptiveProgressIndicator _indicator;
    private string? _status;

    public MdAdaptiveProgressAutomationPeer(MdAdaptiveProgressIndicator owner) : base(owner)
    {
        _indicator = owner;
        _status = GetItemStatusCore();
        owner.PropertyChanged += (_, e) =>
        {
            if (!owner.IsIndeterminate)
            {
                if (e.Property == MdAdaptiveProgressIndicator.ValueProperty)
                    RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, e.OldValue, e.NewValue);
                else if (e.Property == MdAdaptiveProgressIndicator.MinimumProperty)
                    RaisePropertyChangedEvent(RangeValuePatternIdentifiers.MinimumProperty, e.OldValue, e.NewValue);
                else if (e.Property == MdAdaptiveProgressIndicator.MaximumProperty)
                    RaisePropertyChangedEvent(RangeValuePatternIdentifiers.MaximumProperty, e.OldValue, e.NewValue);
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
    public double Minimum => _indicator.Minimum;
    public double Maximum => _indicator.Maximum;
    public double Value => _indicator.Value;
    public double SmallChange => double.NaN;
    public double LargeChange => double.NaN;
    public void SetValue(double value) => throw new InvalidOperationException("Progress is read-only.");
}
