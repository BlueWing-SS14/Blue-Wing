using System.Numerics;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.NanoParty;

public static class BroadcastStyle
{
    public static readonly Color Text = DevicePalettes.Paper;
    public static readonly Color Dim = DevicePalettes.Text;
    public static readonly Color Amber = DevicePalettes.FuelLight;
    public static readonly Color Red = DevicePalettes.Rust;
    public static readonly Color Green = DevicePalettes.Phosphor;
    public static readonly Color Strip = DevicePalettes.Outline.WithAlpha(0.84f);
    public static readonly Color Shade = DevicePalettes.Outline.WithAlpha(0.72f);

    public static Font GetFont(int size)
    {
        return new VectorFont(IoCManager.Resolve<IResourceCache>()
            .GetResource<FontResource>("/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"), size);
    }

    public static StyleBoxFlat Box(Color color, float horizontal = 8, float vertical = 4)
    {
        return new StyleBoxFlat(color)
        {
            ContentMarginLeftOverride = horizontal,
            ContentMarginRightOverride = horizontal,
            ContentMarginTopOverride = vertical,
            ContentMarginBottomOverride = vertical,
        };
    }

    public static Label Label(string text, int size, Color color)
    {
        return new Label
        {
            Text = text,
            FontOverride = GetFont(size),
            FontColorOverride = color,
        };
    }

    public static string Clock(TimeSpan time)
    {
        var seconds = (int) Math.Ceiling(time.TotalSeconds);
        return Loc.GetString("nanoparty-screen-time",
            ("minutes", (seconds / 60).ToString()),
            ("seconds", (seconds % 60).ToString("00")));
    }
}

public sealed class BroadcastText : Control
{
    private readonly Font _font;
    private readonly List<string> _lines = [];
    private string _text = string.Empty;
    private float _measured = -1;

    public Color Color { get; set; } = BroadcastStyle.Text;
    public bool Centered { get; set; }

    public string Text
    {
        get => _text;
        set
        {
            if (_text == value)
                return;

            _text = value;
            _measured = -1;
            InvalidateMeasure();
        }
    }

    public BroadcastText() : this(12)
    {
    }

    public BroadcastText(int size)
    {
        _font = BroadcastStyle.GetFont(size);
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        var limit = availableSize.X * UIScale;
        if (!MathHelper.CloseTo(_measured, limit))
        {
            _measured = limit;
            Wrap(limit);
        }

        var width = 0f;
        foreach (var line in _lines)
        {
            width = Math.Max(width, Measure(line));
        }

        return new Vector2(width, _lines.Count * _font.GetLineHeight(UIScale)) / UIScale;
    }

    private void Wrap(float limit)
    {
        _lines.Clear();
        if (_text.Length == 0)
            return;

        var line = string.Empty;
        foreach (var word in _text.Split(' '))
        {
            var longer = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && Measure(longer) > limit)
            {
                _lines.Add(line);
                line = word;
            }
            else
            {
                line = longer;
            }
        }

        _lines.Add(line);
    }

    private float Measure(string line)
    {
        var width = 0f;
        foreach (var rune in line.EnumerateRunes())
        {
            width += _font.GetCharMetrics(rune, UIScale)?.Advance ?? 0;
        }

        return width;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var y = 0f;
        foreach (var line in _lines)
        {
            var x = Centered ? MathF.Floor((PixelWidth - Measure(line)) / 2) : 0;
            handle.DrawString(_font, new Vector2(x, y), line, UIScale, Color);
            y += _font.GetLineHeight(UIScale);
        }
    }
}
