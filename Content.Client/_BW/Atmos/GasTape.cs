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

namespace Content.Client._BW.Atmos;

/// <summary>
///     A tape with names behind a little window, like the route sign of an old tram. It is wound to the chosen name, and
///     there is only a line across it when nothing is chosen.
/// </summary>
public sealed partial class GasTape : Control
{
    private const float RowHeight = 13;

    private readonly TapeWindow _window;

    public GasTape()
    {
        SetSize = new Vector2(148, 38);
        HorizontalAlignment = HAlignment.Center;
        AddChild(_window = new TapeWindow { Margin = new Thickness(14, 8) });
    }

    /// <summary>The names on the tape from its beginning. Null is the empty place.</summary>
    public void SetNames(IEnumerable<string?> names)
    {
        _window.Names.Clear();
        _window.Names.AddRange(names);
    }

    public void Select(int index)
    {
        _window.Selected = index;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var height = MathF.Floor(Height / DevicePen.Cell);
        pen.Part(0, 0, width, height, DevicePalettes.SteelDark, DevicePalettes.Steel);
        pen.Rect(6, 3, width - 12, height - 6, DevicePalettes.Outline);
        // The ends of the rollers.
        foreach (var x in new[] { 2, width - 5 })
        {
            pen.Rect(x, 5, 3, height - 10, DevicePalettes.Outline);
            pen.Rect(x, 6, 2, height - 12, DevicePalettes.Steel);
        }
    }

    private sealed partial class TapeWindow : Control
    {
        [Dependency] private IConfigurationManager _config = default!;

        private readonly Font _font;
        private float _shown;
        private bool _drawn;

        public readonly List<string?> Names = [];
        public int Selected;

        public TapeWindow()
        {
            IoCManager.InjectDependencies(this);
            _font = IoCManager.Resolve<IResourceCache>().GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
            RectClipContent = true;
            MouseFilter = MouseFilterMode.Ignore;
        }

        protected override void FrameUpdate(FrameEventArgs args)
        {
            base.FrameUpdate(args);

            if (!_drawn || _config.GetCVar(CCVars.ReducedMotion) || MathF.Abs(Selected - _shown) < 0.01f)
                _shown = Selected;
            else
                _shown = MathHelper.Lerp(_shown, Selected, Math.Min(1, args.DeltaSeconds * 9));
            _drawn = true;
        }

        protected override void Draw(DrawingHandleScreen handle)
        {
            base.Draw(handle);

            var pen = new DevicePen(handle, UIScale);
            var width = MathF.Floor(Width / DevicePen.Cell);
            var height = MathF.Floor(Height / DevicePen.Cell);
            pen.Rect(0, 0, width, height, DevicePalettes.Thread);
            var first = Math.Max(0, (int) _shown - 1);
            for (var i = first; i < Math.Min(Names.Count, first + 4); i++)
            {
                var y = height / 2 + (i - _shown) * RowHeight;
                pen.Rect(0, y - RowHeight / 2, width, 1, DevicePalettes.InkDim.WithAlpha(0.45f));
                if (Names[i] is { } name)
                    pen.Text(_font, name, width / 2, y, DevicePalettes.Ink);
                else
                    pen.Line(new Vector2(12, y + 2), new Vector2(width - 13, y - 2), 2, DevicePalettes.InkRed);
            }

            // Holes of the tape and the shadow of the frame.
            for (var y = -1f; y < height / RowHeight + 2; y++)
            {
                var at = (y - (_shown - MathF.Floor(_shown))) * RowHeight + height / 2 - RowHeight / 2 + 5;
                pen.Rect(2, at, 2, 3, DevicePalettes.Outline);
                pen.Rect(width - 4, at, 2, 3, DevicePalettes.Outline);
            }

            pen.Rect(0, 0, width, 1, DevicePalettes.Outline.WithAlpha(0.55f));
            pen.Rect(0, height - 1, width, 1, DevicePalettes.Outline.WithAlpha(0.35f));
        }
    }
}
