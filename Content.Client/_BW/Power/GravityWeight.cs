// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Client._BW.Power;

/// <summary>
///     A test weight on a spring behind glass. Gravity pulls it down to the mark, without gravity the spring takes it up
///     to the stop.
/// </summary>
public sealed partial class GravityWeight : Control
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    private const float Stiffness = 26;
    private const float Damping = 3.2f;
    private const float Up = 18;
    private const float Down = 116;
    private const int Coils = 13;

    private readonly Texture _weight;
    private float _position = Up;
    private float _speed;
    private bool _drawn;

    /// <summary>Whether the field works now.</summary>
    public bool Pulled;

    public GravityWeight()
    {
        IoCManager.InjectDependencies(this);
        _weight = _cache.GetTexture(DeviceStylesheet.DeviceRoot / "weight.png");
        SetSize = new Vector2(84, 300);
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var target = Pulled ? Down : Up;
        if (!_drawn || _config.GetCVar(CCVars.ReducedMotion))
        {
            _drawn = true;
            _position = target;
            _speed = 0;
            return;
        }

        var time = Math.Min(args.DeltaSeconds, 0.04f);
        _speed += ((target - _position) * Stiffness - _speed * Damping) * time;
        _position = Math.Clamp(_position + _speed * time, Up - 2, Down + 8);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        const float middle = 21;

        // The stop at the top, the ruler with a mark where the weight has to hang.
        pen.Part(4, 1, 34, 6, DevicePalettes.SteelDark, DevicePalettes.Steel);
        for (var i = 0; i <= 15; i++)
        {
            pen.Rect(36, 18 + i * 8, i % 5 == 0 ? 5 : 3, 1, DevicePalettes.TextDim);
        }

        pen.Rect(1, Down + 7, 5, 2, DevicePalettes.Phosphor);
        pen.Rect(34, Down + 7, 7, 2, DevicePalettes.Phosphor);

        // The spring.
        var top = 7f;
        var end = MathF.Round(_position);
        var last = new Vector2(middle, top);
        for (var i = 1; i <= Coils * 2; i++)
        {
            var next = new Vector2(middle + (i == Coils * 2 ? 0 : i % 2 == 0 ? -6 : 6), MathHelper.Lerp(top, end, i / (Coils * 2f)));
            pen.Line(last, next, 1, i % 2 == 0 ? DevicePalettes.Steel : DevicePalettes.TextFaint);
            last = next;
        }

        pen.Texture(_weight, middle - 10, end);
    }
}
