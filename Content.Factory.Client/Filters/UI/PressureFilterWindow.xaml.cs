// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.UserInterface.Controls;
using Content.Factory.Shared.Filters;

namespace Content.Factory.Client.Filters.UI;

[GenerateTypedNameReferences]
public sealed partial class PressureFilterWindow : FancyWindow
{
    [Dependency] private EntityManager _entMan = default!;

    public event Action<float>? OnSetMin;
    public event Action<float>? OnSetMax;

    private float _min, _max;

    public PressureFilterWindow()
    {
        IoCManager.InjectDependencies(this);
        RobustXamlLoader.Load(this);

        // BW start: numbers are on drums
        MinEdit.OnValueChanged += _ => UpdateButtons();
        MaxEdit.OnValueChanged += _ => UpdateButtons();
        MinConfirmButton.OnPressed += _ => OnSetMin?.Invoke(MinEdit.Value);
        MaxConfirmButton.OnPressed += _ => OnSetMax?.Invoke(MaxEdit.Value);
        // BW end

        OnSetMin += min => { _min = min; UpdateButtons(); };
        OnSetMax += max => { _max = max; UpdateButtons(); };
    }

    public void SetEntity(EntityUid uid)
    {
        if (!_entMan.TryGetComponent<PressureFilterComponent>(uid, out var comp))
            return;

        _min = comp.Min;
        _max = comp.Max;
        MinEdit.Value = _min; // BW
        MaxEdit.Value = _max; // BW
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        // BW: a drum cannot show more than its digits
        MinConfirmButton.Disabled = MinEdit.Value > _max || MathHelper.CloseTo(MinEdit.Value, MinEdit.Limit(_min));
        MaxConfirmButton.Disabled = MaxEdit.Value < _min || MathHelper.CloseTo(MaxEdit.Value, MaxEdit.Limit(_max));
    }
}
