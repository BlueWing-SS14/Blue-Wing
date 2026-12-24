// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Terminal;

/// <summary>
///     A level out of full, drawn as a row of text blocks with the percentage after it.
///     Amber below <see cref="Low"/>, red below half of that. For things that must not grow set <see cref="High"/>.
/// </summary>
public sealed class TerminalGauge : BoxContainer
{
    private readonly Blocks _blocks = new();
    private readonly Label _percent = new() { Align = Label.AlignMode.Right, MinWidth = 45, StyleClasses = { TerminalClass.Value } };

    private float _level;

    /// <summary>From 0 to 1.</summary>
    public float Level
    {
        get => _level;
        set
        {
            _level = float.IsFinite(value) ? Math.Clamp(value, 0, 1) : 0;
            var color = TerminalPalette.Text;
            if (_level < Low)
                color = _level < Low / 2 ? TerminalPalette.Red : TerminalPalette.Amber;
            else if (High > 0 && _level >= High)
                color = _level >= (1 + High) / 2 ? TerminalPalette.Red : TerminalPalette.Amber;

            _blocks.Level = _level;
            _blocks.Color = color;
            _percent.Text = $"{MathF.Round(_level * 100)}%";
            _percent.FontColorOverride = color == TerminalPalette.Text ? null : color;
        }
    }

    /// <summary>Level that already needs attention, 0 turns the warning colours off.</summary>
    public float Low { get; set; } = 0.4f;

    /// <summary>Level that is already too much, red from halfway between it and full. Off by default.</summary>
    public float High { get; set; }

    /// <summary>How many blocks a full gauge has.</summary>
    public int Cells
    {
        get => _blocks.Cells;
        set => _blocks.Cells = value;
    }

    public TerminalGauge()
    {
        Orientation = LayoutOrientation.Horizontal;
        VerticalAlignment = VAlignment.Center;
        SeparationOverride = 6;
        AddChild(_blocks);
        AddChild(_percent);
    }

    private sealed class Blocks : Control
    {
        private const float CellWidth = 9;
        private const float CellHeight = 12;
        private int _cells = 10;

        public float Level;
        public Color Color = TerminalPalette.Text;

        public int Cells
        {
            get => _cells;
            set
            {
                _cells = value;
                SetSize = new Vector2(value * CellWidth, CellHeight);
            }
        }

        public Blocks()
        {
            Cells = _cells;
            VerticalAlignment = VAlignment.Center;
        }

        protected override void Draw(DrawingHandleScreen handle)
        {
            // Anything above zero shows at least one block.
            var lit = Level <= 0 ? 0 : Math.Max(1, (int) MathF.Round(Level * Cells));
            var width = MathF.Round(CellWidth * UIScale);
            var gap = Math.Max(1, MathF.Round(2 * UIScale));
            for (var i = 0; i < Cells; i++)
            {
                handle.DrawRect(new UIBox2(i * width, 0, (i + 1) * width - gap, PixelHeight),
                    i < lit ? Color : TerminalPalette.GlassHover);
            }
        }
    }
}
