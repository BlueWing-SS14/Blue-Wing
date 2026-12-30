using System.Linq;
using Content.Client.Stylesheets;
using Content.Shared._BW.NanoParty;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.NanoParty;

public sealed class BroadcastRules : BoxContainer
{
    private readonly Label _round = BroadcastStyle.Label(string.Empty, 12, BroadcastStyle.Amber);
    private readonly Label _title = BroadcastStyle.Label(string.Empty, 48, BroadcastStyle.Text);
    private readonly Label _tagline = BroadcastStyle.Label(string.Empty, 12, BroadcastStyle.Dim);
    private readonly BoxContainer _rules = new() { Orientation = LayoutOrientation.Vertical, SeparationOverride = 6 };

    public BroadcastRules()
    {
        Orientation = LayoutOrientation.Vertical;
        SeparationOverride = 2;
        AddChild(_round);
        AddChild(_title);
        AddChild(_tagline);
        AddChild(new Control { MinHeight = 10 });
        AddChild(_rules);
    }

    public void Set(NanoPartyShowComponent show, NanoPartyTestComponent test)
    {
        _round.Text = Loc.GetString("nanoparty-screen-round", ("round", show.Round), ("rounds", show.Rounds));
        _title.Text = Loc.GetString(test.Title);
        _tagline.Text = Loc.GetString(test.Tagline);
        _rules.RemoveAllChildren();
        for (var i = 0; i < test.Rules.Count; i++)
        {
            var row = new BoxContainer { SeparationOverride = 10 };
            row.AddChild(new PanelContainer
            {
                PanelOverride = BroadcastStyle.Box(BroadcastStyle.Amber, 5, 1),
                VerticalAlignment = VAlignment.Top,
                Children = { BroadcastStyle.Label((i + 1).ToString(), 12, DevicePalettes.Outline) },
            });
            row.AddChild(new BroadcastText
            {
                Text = Loc.GetString(test.Rules[i]),
                HorizontalExpand = true,
                VerticalAlignment = VAlignment.Center,
            });
            _rules.AddChild(row);
        }
    }
}

public sealed class BroadcastTable : BoxContainer
{
    private const int MaxRows = 8;

    public BroadcastTable()
    {
        SeparationOverride = 24;
    }

    public void Set(NanoPartyShowComponent show, bool scores)
    {
        RemoveAllChildren();
        var contestants = scores
            ? show.Contestants.OrderByDescending(contestant => contestant.Score).ThenBy(contestant => contestant.Number)
            : show.Contestants.AsEnumerable();
        foreach (var part in contestants.Chunk(MaxRows))
        {
            var column = new BoxContainer { Orientation = LayoutOrientation.Vertical, SeparationOverride = 3 };
            foreach (var contestant in part)
            {
                column.AddChild(CreateRow(contestant, scores));
            }

            AddChild(column);
        }
    }

    private static Control CreateRow(NanoPartyContestantInfo contestant, bool scores)
    {
        var gone = scores && contestant.Status == NanoPartyContestantStatus.Out;
        var row = new BoxContainer { SeparationOverride = 8, HorizontalExpand = true };
        row.AddChild(new BroadcastNumber(contestant) { VerticalAlignment = VAlignment.Center });
        var name = BroadcastStyle.Label(contestant.Name, 12, gone ? DevicePalettes.TextDim : BroadcastStyle.Text);
        name.ClipText = true;
        name.HorizontalExpand = true;
        name.MinWidth = 190;
        row.AddChild(name);
        if (scores)
            row.AddChild(BroadcastStyle.Label(contestant.Score.ToString(), 12, BroadcastStyle.Amber));

        return row;
    }
}

public sealed class BroadcastNumber : PanelContainer
{
    private readonly bool _out;

    public BroadcastNumber(NanoPartyContestantInfo contestant)
    {
        _out = contestant.Status == NanoPartyContestantStatus.Out;
        var (back, ink) = contestant.Status switch
        {
            NanoPartyContestantStatus.Out => (DevicePalettes.Bad.PressedElement, BroadcastStyle.Red),
            NanoPartyContestantStatus.Finished => (DevicePalettes.Good.PressedElement, BroadcastStyle.Green),
            _ => (DevicePalettes.Paper, DevicePalettes.Outline),
        };
        PanelOverride = BroadcastStyle.Box(back, 0, 2);
        SetWidth = 24;
        var label = BroadcastStyle.Label(contestant.Number.ToString(), 12, ink);
        label.HorizontalAlignment = HAlignment.Center;
        AddChild(label);
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        if (_out)
            handle.DrawRect(UIBox2.FromDimensions(0, PixelHeight - 2 * UIScale, PixelWidth, 2 * UIScale), BroadcastStyle.Red);
    }
}
