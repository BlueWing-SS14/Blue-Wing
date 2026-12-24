// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared.CustomLawboard;
using Content.Shared.Silicons.Laws;
using Content.Shared.Silicons.Laws.Components;
using JetBrains.Annotations;

namespace Content.Goobstation.Client.CustomLawboard;

/// <summary>
/// Initializes a <see cref="LawboardSiliconLawUi"/> and updates it when new server messages are received.
/// </summary>
[UsedImplicitly]
public sealed class CustomLawboardBoundInterface : BoundUserInterface
{
    [ViewVariables]
    private LawboardSiliconLawUi? _window;

    public CustomLawboardBoundInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<LawboardSiliconLawUi>();

        _window.LawsChangedEvent += (laws, popup) => OnLawsChanged(laws, popup);

        // BW start: a copy, or the edits would get on the board before they are saved
        var laws = EntMan.GetComponentOrNull<CustomLawboardComponent>(Owner)?.Laws;
        if (laws == null || laws.Count == 0)
            laws = EntMan.GetComponentOrNull<SiliconLawProviderComponent>(Owner)?.Lawset?.Laws;
        _window.Load(laws ?? new());
        // BW end
    }

    // BW: called when the server has told what is on the board
    public override void Update()
    {
        base.Update();
        if (EntMan.TryGetComponent<CustomLawboardComponent>(Owner, out var board))
            _window?.Confirm(board.Laws);
    }

    private void OnLawsChanged(List<SiliconLaw> value, bool popup)
    {
        SendPredictedMessage(new CustomLawboardChangeLawsMessage(value, popup));
    }
}
