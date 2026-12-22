// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets; // BW
using Content.Client._BW.Terminal; // BW
using Content.Client.UserInterface.Controls;
using Content.Shared.Access.Systems;
using Content.Lavaland.Shared.Shuttles;
using Content.Lavaland.Shared.Shuttles.Components;
using Content.Shared.Shuttles.Systems;
using Content.Shared.Timing;
using Robust.Client.Player;
using Robust.Shared.Timing;

namespace Content.Lavaland.Client.Shuttles.UI;

[GenerateTypedNameReferences]
public sealed partial class DockingConsoleWindow : TerminalWindow // BW: was FancyWindow
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _player = default!;
    private readonly AccessReaderSystem _access;

    public event Action<int>? OnFTL;
    public event Action<bool>? OnShuttleCall;

    private readonly EntityUid _owner;

    private FTLState _state;
    private int? _selected;
    private StartEndTime _ftlTime;

    public DockingConsoleWindow(EntityUid owner)
    {
        RobustXamlLoader.Load(this);
        IoCManager.InjectDependencies(this);

        _access = _entMan.System<AccessReaderSystem>();
        _owner = owner;

        FTLButton.Disabled = false;
        ShuttleCallButton.Disabled = true;

        if (!_entMan.TryGetComponent<DockingConsoleComponent>(owner, out var comp))
            return;

        Title = Loc.GetString(comp.WindowTitle);

        if (!comp.HasShuttle)
        {
            MapFTLState.Text = Loc.GetString("docking-console-no-shuttle");
            MapFTLState.FontColorOverride = TerminalPalette.Red; // BW

            FTLButton.Disabled = true;
            ShuttleCallButton.Disabled = false;

            ShuttleCallButton.OnPressed += _ =>
            {
                OnShuttleCall?.Invoke(true);
            };

            return;
        }

        Destinations.OnItemSelected += args =>
        {
            _selected = args.ItemIndex;
            UpdateButton();
        };

        Destinations.OnItemDeselected += _ =>
        {
            _selected = null;
            UpdateButton();
        };

        FTLButton.OnPressed += _ =>
        {
            if (_selected is {} index)
                OnFTL?.Invoke(index);
        };
    }

    public void UpdateState(DockingConsoleState state)
    {
        _state = state.FTLState;
        _ftlTime = state.FTLTime;

        MapFTLState.Text = Loc.GetString($"shuttle-console-ftl-state-{_state.ToString()}");
        // BW start: the bar had a colour for every state
        MapFTLState.FontColorOverride = _state switch
        {
            FTLState.Available => null,
            FTLState.Invalid => TerminalPalette.Red,
            _ => TerminalPalette.Amber,
        };
        // BW end

        UpdateButton();

        if (Destinations.Count == state.Destinations.Count)
            return;

        Destinations.Clear();
        foreach (var dest in state.Destinations)
        {
            Destinations.AddItem(dest.Name);
        }
    }

    private void UpdateButton()
    {
        MiningFtlState state = MiningFtlState.Unknown;

        if (!HasAccess())
            state = MiningFtlState.NoAccess;
        else if (_selected == null)
            state = MiningFtlState.NoSelection;
        else
        {
            state = _state switch
            {
                FTLState.Available => MiningFtlState.Ready,
                FTLState.Cooldown => MiningFtlState.RechargingFtl,
                FTLState.Starting or FTLState.Travelling or FTLState.Arriving => MiningFtlState.InFtl,
                _ => state,
            };
        }

        FTLButton.Disabled = state != MiningFtlState.Ready;
        MapFTLMessage.Text = Loc.GetString($"docking-console-ftl-message-{state.ToString()}");
    }

    private bool HasAccess()
    {
        return _player.LocalSession?.AttachedEntity is {} player && _access.IsAllowed(player, _owner);
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        var progress = _ftlTime.ProgressAt(_timing.CurTime);
        FTLBar.Level = float.IsFinite(progress) ? progress : 1; // BW: was ProgressBar
    }

    private enum MiningFtlState
    {
        Unknown,
        Ready,
        NoSelection,
        NoAccess,
        InFtl,
        RechargingFtl,
    }
}
