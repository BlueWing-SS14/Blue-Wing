// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Client._BW.Power;

/// <summary>
///     A knife switch in the middle of a busbar, seen from the side. Pressed means closed. An open one has its blade up
///     in the air and leaves a gap one can see.
/// </summary>
public sealed partial class BusKnife : BaseButton
{
    /// <summary>Where the bus comes to the switch, in squares from its top.</summary>
    public const float BusY = 38;

    private const int Frames = 3;
    private const float Speed = 9;

    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    private readonly Texture[] _live = new Texture[Frames];
    private readonly Texture[] _dead = new Texture[Frames];
    private float _opened;
    private bool _drawn;

    public bool Live;

    public BusKnife()
    {
        IoCManager.InjectDependencies(this);
        for (var i = 0; i < Frames; i++)
        {
            _live[i] = _cache.GetTexture(DeviceStylesheet.DeviceRoot / $"bus_knife_live_{i}.png");
            _dead[i] = _cache.GetTexture(DeviceStylesheet.DeviceRoot / $"bus_knife_dead_{i}.png");
        }

        ToggleMode = true;
        MuteSounds = true;
        MouseFilter = MouseFilterMode.Stop;
        OnPressed += _ => UserInterfaceManager.GetUIController<DeviceSoundUIController>().Play(DeviceSound.Breaker);
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var target = Pressed ? 0 : 1;
        _opened = !_drawn || _config.GetCVar(CCVars.ReducedMotion)
            ? target
            : Math.Clamp(_opened + Math.Sign(target - _opened) * args.DeltaSeconds * Speed, 0, 1);
        _drawn = true;
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        return DevicePen.Fit(56, 52, UIScale);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var light = IsHovered && !Disabled ? 1.15f : 1f;
        var frame = (int) MathF.Round(_opened * (Frames - 1));
        DevicePen.Whole(handle, UIScale).Texture((Live ? _live : _dead)[frame], 0, 0, new Color(light, light, light));
    }
}
