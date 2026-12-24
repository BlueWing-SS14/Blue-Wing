// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Computer;
using Content.Client.Stylesheets;
using Content.Client.UserInterface.Controls;
using Content.Shared.Shuttles.BUIStates;
using Content.Trauma.Shared.Gateway;
using Robust.Shared.Timing;

namespace Content.Trauma.Client.Gateway.UI;

[GenerateTypedNameReferences]
public sealed partial class GatewayWindow : FancyWindow,
    IComputerWindow<EmergencyConsoleBoundUserInterfaceState>
{
    [Dependency] private IEntityManager _ent = default!;
    [Dependency] private IGameTiming _timing = default!;

    public event Action<NetEntity>? OpenPortal;
    private List<GatewayDestinationData> _destinations = new();

    public NetEntity NetOwner;
    public EntityUid Owner;

    private NetEntity? _current;
    private TimeSpan _nextReady;
    private readonly List<Button> _buttons = new();

    public GatewayWindow()
    {
        RobustXamlLoader.Load(this);
        IoCManager.InjectDependencies(this);
    }

    public void UpdateState(GatewayBoundUserInterfaceState state)
    {
        _destinations = state.Destinations;
        _current = state.Current;

        Container.RemoveAllChildren();

        if (_destinations.Count == 0)
        {
            Container.AddChild(new BoxContainer()
            {
                HorizontalExpand = true,
                VerticalExpand = true,
                Children =
                {
                    new Label()
                    {
                        Text = Loc.GetString("gateway-window-no-destinations"),
                        HorizontalAlignment = HAlignment.Center
                    }
                }
            });
            return;
        }

        _buttons.Clear();
        foreach (var dest in _destinations)
        {
            var ent = dest.Entity;
            var here = ent == NetOwner;
            var open = ent == _current;

            var button = new Button
            {
                Text = Loc.GetString(here ? "bw-device-gateway-here" : open ? "bw-device-gateway-open" : "gateway-window-open-portal"),
                Disabled = true,
                MinWidth = 160,
                VerticalAlignment = VAlignment.Center,
            };
            button.OnPressed += _ => OpenPortal?.Invoke(ent);
            if (!here && !open)
                _buttons.Add(button);

            var name = new RichTextLabel { HorizontalExpand = true, VerticalAlignment = VAlignment.Center };
            name.SetMessage(dest.Name);
            Container.AddChild(new PanelContainer
            {
                StyleClasses = { DeviceClass.Plate },
                Children =
                {
                    new BoxContainer { Margin = new Thickness(8, 4), SeparationOverride = 8, Children = { name, button } },
                },
            });
        }
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        if (!_ent.TryGetComponent<GatewayComponent>(Owner, out var comp))
            return;

        _nextReady = comp.NextReady;
        var now = _timing.CurTime;
        foreach (var button in _buttons)
        {
            button.Disabled = now < _nextReady;
        }

        // if its not going to close then show it as empty
        if (_current == null)
        {
            NextReadyBar.Level = 1f;
            NextCloseText.Value = Loc.GetString("bw-device-gateway-ready");
            return;
        }

        if (now >= _nextReady)
        {
            NextReadyBar.Level = 1f;
            NextCloseText.Value = Loc.GetString("bw-device-gateway-ready");
        }
        else
        {
            var cooldown = comp.Cooldown;
            var remaining = _nextReady - now;
            NextReadyBar.Level = 1f - (float) (remaining.TotalSeconds / cooldown.TotalSeconds);
            NextCloseText.Value = $"{remaining.Minutes:00}:{remaining.Seconds:00}";
        }
    }
}
