// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Client.UserInterface.Controls;
using Content.Shared.FixedPoint;
using Content.Shared.Silicons.Laws;
using Content.Goobstation.Shared.CustomLawboard;
using Robust.Shared.Timing;

namespace Content.Goobstation.Client.CustomLawboard;

[GenerateTypedNameReferences]
public sealed partial class LawboardSiliconLawUi : FancyWindow
{
    private List<SiliconLaw> _laws = new();

    public event Action<List<SiliconLaw>, bool>? LawsChangedEvent;

    public LawboardSiliconLawUi()
    {
        RobustXamlLoader.Load(this);
        NewLawButton.OnPressed += _ => AddNewLaw();
        Save.OnPressed += _ => SaveLaws();
    }

    // BW start: what is on the board and what is only on the screen are kept apart
    /// <summary>The text and the place of every law the way they are on the board. A new law is not here.</summary>
    private List<(SiliconLaw Law, string Text, FixedPoint2 Order)> _saved = new();

    /// <summary>What has been sent and is not confirmed yet.</summary>
    private List<(SiliconLaw Law, string Text, FixedPoint2 Order)>? _sent;

    private static string GetText(string law)
    {
        return (Loc.TryGetString(law, out var text) ? text : law).Replace("\n", " ").Trim();
    }

    private static List<(SiliconLaw Law, string Text, FixedPoint2 Order)> Remember(List<SiliconLaw> laws)
    {
        return laws.Select(law => (law, GetText(law.LawString), law.Order)).ToList();
    }

    private static SiliconLaw Copy(SiliconLaw law)
    {
        return new SiliconLaw { LawString = law.LawString, Order = law.Order, LawIdentifierOverride = law.LawIdentifierOverride };
    }

    public void Load(List<SiliconLaw> laws)
    {
        var copies = laws.Select(Copy).ToList();
        _saved = Remember(copies);
        SetLaws(copies);
    }

    /// <summary>
    ///     The board tells its laws again on every update, only the ones that were sent from here count.
    /// </summary>
    public void Confirm(List<SiliconLaw> board)
    {
        if (_sent == null
            || !board.Select(law => (GetText(law.LawString), law.Order)).Order().SequenceEqual(_sent.Select(law => (law.Text, law.Order)).Order()))
            return;

        _saved = _sent;
        _sent = null;
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        var changed = _laws.Count != _saved.Count;
        foreach (var child in LawContainer.Children)
        {
            if (child is not LawboardSiliconLawContainer { Law: { } law } row)
                continue;

            // The very same law and not an equal one: two laws may read alike.
            var same = _saved.Any(old => ReferenceEquals(old.Law, law) && old.Text == GetText(law.LawString) && old.Order == law.Order);
            row.Changed = !same;
            changed |= !same;
        }

        CountLabel.Text = Loc.GetString("bw-device-law-count", ("count", _laws.Count), ("max", SharedCustomLawboardSystem.MaxLaws));
        StatusMark.Visible = changed || _sent != null;
        StatusMark.Text = Loc.GetString(_sent != null ? "bw-device-law-writing" : "bw-device-law-unsaved");
    }
    // BW end

    private void AddNewLaw()
    {
        var newLaw = new SiliconLaw();
        newLaw.Order = FixedPoint2.New(_laws.Count + 1);
        _laws.Add(newLaw);
        SetLaws(_laws);
    }

    public void SaveLaws()
    {
        Save.Disabled = true;
        Timer.Spawn(500, () => Save.Disabled = false); // This is so it feels like it did something. It's completely unnecessary but it adds some feedback

        ProcessLawsChanged(true);
    }

    public void ProcessLawsChanged(bool popup = false)
    {
        // BW start
        _sent = Remember(_laws);
        UpdateStatus();
        // BW end
        LawsChangedEvent?.Invoke(_laws.Select(Copy).ToList(), popup); // The popup is just for flavor. There's probably a better way to do this
    }

    public void SetLaws(List<SiliconLaw> sLaws)
    {
        _laws = sLaws;
        LawContainer.RemoveAllChildren();

        foreach (var law in sLaws.OrderBy(l => l.Order))
        {
            var lawControl = new LawboardSiliconLawContainer();
            lawControl.SetLaw(law);
            lawControl.MoveLawDown += MoveLawDown;
            lawControl.MoveLawUp += MoveLawUp;
            lawControl.DeleteAction += DeleteLaw;
            lawControl.ChangeLawEvent += ChangeLaw;

            LawContainer.AddChild(lawControl);
        }

        EmptyLabel.Visible = sLaws.Count == 0; // BW
        NewLawButton.Disabled = sLaws.Count >= SharedCustomLawboardSystem.MaxLaws;
        UpdateStatus(); // BW: nothing goes to the board until it is saved
    }

    public void DeleteLaw(SiliconLaw law)
    {
        _laws.Remove(law);
        SetLaws(_laws);
    }

    public void MoveLawDown(SiliconLaw law)
    {
        if (_laws.Count == 0)
        {
            return;
        }

        var index = _laws.IndexOf(law);
        if (index == -1)
        {
            return;
        }

        _laws[index].Order += FixedPoint2.New(1);
        SetLaws(_laws);
    }

    public void MoveLawUp(SiliconLaw law)
    {
        if (_laws.Count == 0)
        {
            return;
        }

        var index = _laws.IndexOf(law);
        if (index == -1)
        {
            return;
        }

        _laws[index].Order += FixedPoint2.New(-1);
        SetLaws(_laws);
    }

    public void ChangeLaw(SiliconLaw law)
    {
        if (_laws.Count == 0)
        {
            return;
        }

        var index = _laws.IndexOf(law);
        if (index == -1)
        {
            return;
        }

        if (law.LawString.Length > SharedCustomLawboardSystem.MaxLawLength)
        {
            law.LawString = law.LawString[..SharedCustomLawboardSystem.MaxLawLength]; // Makes the law have a max length to prevent the Horrors of a 9000 character law.
        }

        _laws[index].LawString = law.LawString;
        UpdateStatus(); // BW
    }

    public List<SiliconLaw> GetLaws()
    {
        return _laws;
    }
}
