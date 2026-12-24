// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;

namespace Content.Client._BW.Terminal;

/// <summary>
///     Moving scanlines on the glass of a <see cref="TerminalWindow"/> or the chat. Lies between the case and the contents.
/// </summary>
public sealed class TerminalGlass : Control
{
    private static readonly ProtoId<ShaderPrototype> Shader = "BWTerminalGlass";

    /// <summary>Width of the metal case around the glass, as drawn in monitor.png.</summary>
    private const float Case = 8;

    private const float Pitch = 4;

    private ShaderInstance? _shader;

    /// <summary>How visible the lines are, for glass that can be see-through.</summary>
    public float Opacity { get; set; } = 1;

    public TerminalGlass()
    {
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var edge = MathF.Round(Case * UIScale);
        var glass = new UIBox2(edge, edge, PixelWidth - edge, PixelHeight - edge);
        if (glass.Width <= 0 || glass.Height <= 0)
            return;

        _shader ??= IoCManager.Resolve<IPrototypeManager>().Index(Shader).InstanceUnique();
        _shader.SetParameter("height", glass.Height);
        _shader.SetParameter("pitch", Pitch * UIScale);
        _shader.SetParameter("motion", IoCManager.Resolve<IConfigurationManager>().GetCVar(CCVars.ReducedMotion) ? 0f : 1f);

        _shader.SetParameter("opacity", Opacity);

        handle.UseShader(_shader);
        handle.DrawRect(glass, Color.White);
        handle.UseShader(null);
    }
}
