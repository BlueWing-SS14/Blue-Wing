// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Stylesheets;
using Content.Shared._BW.Anomaly;
using Content.Shared.Anomaly;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Screen;

/// <summary>
///     Which particles bring about which reaction of an anomaly, in two columns. Only a small mark before the name of
///     a reaction is coloured.
/// </summary>
public sealed class ReactionTable : BoxContainer
{
    private static readonly (string Name, Color Mark)[] Rows =
    [
        ("bw-device-anomaly-danger", DevicePalettes.Rust),
        ("bw-device-anomaly-unstable", DevicePalettes.BandScience),
        ("bw-device-anomaly-containment", DevicePalettes.FuelLight),
        ("bw-device-anomaly-transformation", DevicePalettes.Accent),
    ];

    private const float NameWidth = 176;

    private readonly Label[] _values = new Label[Rows.Length];

    public ReactionTable()
    {
        Orientation = LayoutOrientation.Vertical;
        SeparationOverride = 4;
        AddRow(new Label { Text = Loc.GetString("bw-device-anomaly-reaction"), StyleClasses = { DeviceClass.Marking } },
            new Label { Text = Loc.GetString("bw-device-anomaly-particles"), StyleClasses = { DeviceClass.Marking } });
        for (var i = 0; i < Rows.Length; i++)
        {
            AddRow(new BoxContainer
            {
                SeparationOverride = 8,
                Children =
                {
                    new PanelContainer { PanelOverride = new StyleBoxFlat(Rows[i].Mark), SetSize = new Vector2(8, 8), VerticalAlignment = VAlignment.Center },
                    new Label { Text = Loc.GetString(Rows[i].Name), StyleClasses = { DeviceClass.ReadoutGreen } },
                },
            }, _values[i] = new Label { StyleClasses = { DeviceClass.ReadoutGreen } });
        }
    }

    private void AddRow(Control name, Control value)
    {
        name.MinWidth = NameWidth;
        AddChild(new BoxContainer { SeparationOverride = 6, Children = { name, value } });
    }

    public void Show(AnomalyReading reading)
    {
        for (var i = 0; i < _values.Length; i++)
        {
            var name = reading.Particles[i] switch
            {
                AnomalousParticleType.Delta => Loc.GetString("anomaly-particles-delta"),
                AnomalousParticleType.Epsilon => Loc.GetString("anomaly-particles-epsilon"),
                AnomalousParticleType.Zeta => Loc.GetString("anomaly-particles-zeta"),
                AnomalousParticleType.Sigma => Loc.GetString("anomaly-particles-sigma"),
                _ => null,
            };
            _values[i].FontColorOverride = name == null ? DevicePalettes.Rust : null;
            _values[i].Text = name == null ? Loc.GetString("bw-device-anomaly-error")
                : reading.SecretParticles.Contains((AnomalyReaction) i) ? $"{name} {Loc.GetString("anomaly-secret-admin")}"
                : name;
        }
    }
}
