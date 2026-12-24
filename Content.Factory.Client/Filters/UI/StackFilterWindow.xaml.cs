// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.UserInterface.Controls;
using Content.Factory.Shared.Filters;

namespace Content.Factory.Client.Filters.UI;

[GenerateTypedNameReferences]
public sealed partial class StackFilterWindow : FancyWindow
{
    [Dependency] private EntityManager _entMan = default!;

    public event Action<int>? OnSetMin;
    public event Action<int>? OnSetSize;

    public StackFilterWindow()
    {
        IoCManager.InjectDependencies(this);
        RobustXamlLoader.Load(this);

        // BW start: numbers are on drums
        MinEdit.OnValueChanged += _ => MinConfirmButton.Disabled = false;
        MinConfirmButton.OnPressed += _ =>
        {
            MinConfirmButton.Disabled = true;
            OnSetMin?.Invoke((int) MinEdit.Value);
        };
        SizeEdit.OnValueChanged += _ => SizeConfirmButton.Disabled = false;
        SizeConfirmButton.OnPressed += _ =>
        {
            SizeConfirmButton.Disabled = true;
            OnSetSize?.Invoke((int) SizeEdit.Value);
        };
        // BW end
    }

    public void SetEntity(EntityUid uid)
    {
        if (!_entMan.TryGetComponent<StackFilterComponent>(uid, out var comp))
            return;

        MinEdit.Value = comp.Min; // BW
        SizeEdit.Value = comp.Size; // BW
    }
}
