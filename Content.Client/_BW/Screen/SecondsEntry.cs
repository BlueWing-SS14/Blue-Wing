// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Screen;

/// <summary>
///     A delay in seconds, written like <see cref="ScreenTime"/> shows it. Takes a point and a comma alike.
/// </summary>
public sealed class SecondsEntry : BoxContainer
{
    private const double Step = 0.1;

    private readonly LineEdit _line;
    private readonly Button _less;
    private readonly Button _more;
    private double _value;

    /// <summary>The user has set another value.</summary>
    public event Action<double>? OnValueChanged;

    public double Value
    {
        get => _value;
        set
        {
            _value = Math.Round(Math.Max(0, value), 2);
            Write();
        }
    }

    public bool Editable
    {
        set
        {
            _line.Editable = value;
            _less.Disabled = !value;
            _more.Disabled = !value;
        }
    }

    public SecondsEntry()
    {
        Orientation = LayoutOrientation.Horizontal;
        AddChild(_less = new Button { Text = "-", MinWidth = 28 });
        AddChild(_line = new LineEdit { HorizontalExpand = true, MinWidth = 70 });
        AddChild(_more = new Button { Text = "+", MinWidth = 28 });
        _less.OnPressed += _ => Set(_value - Step);
        _more.OnPressed += _ => Set(_value + Step);
        _line.OnTextEntered += args => Enter(args.Text);
        _line.OnFocusExit += args => Enter(args.Text);
        Write();
    }

    private void Enter(string text)
    {
        if (double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var seconds))
            Set(seconds);
        else
            Write();
    }

    private void Set(double seconds)
    {
        var before = _value;
        Value = seconds;
        if (!_value.Equals(before))
            OnValueChanged?.Invoke(_value);
    }

    private void Write()
    {
        _line.Text = _value.ToString("00.00");
    }
}
