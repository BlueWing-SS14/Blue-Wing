// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.UserInterface.Controls;
using Content.IntegrationTests.Fixtures;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Input;

namespace Content.IntegrationTests.Tests._BW;

[TestFixture]
[TestOf(typeof(DeviceDrum))]
public sealed class DeviceDrumTest : GameTest
{
    /// <summary>
    ///     Keys over the drums turn them one by one, a number can be typed in, and neither gets past the limits.
    /// </summary>
    [Test]
    public async Task TurnAndType()
    {
        var client = Pair.Client;
        var committed = new List<float>();
        DeviceDrum drum = default!;
        LineEdit input = default!;

        await client.WaitAssertion(() =>
        {
            drum = new DeviceDrum { Digits = 3, Decimals = 1, MinValue = 10, MaxValue = 300, Editable = true, Value = 101.3f };
            drum.OnCommitted += committed.Add;
            client.ResolveDependency<IUserInterfaceManager>().StateRoot.AddChild(drum);
            drum.Measure(Vector2Helpers.Infinity);
            drum.Arrange(UIBox2.FromDimensions(Vector2.Zero, drum.DesiredSize));
            input = drum.Children.OfType<LineEdit>().Single();
            Assert.That(committed, Is.Empty, "Setting the value is not a choice of the user");
        });

        var up = 2f;
        var down = drum.Height - 2;

        // The drum of tens, then the red one of tenths. The point is between them.
        await Click(drum, new Vector2(34, up));
        await Click(drum, new Vector2(80, down));
        Assert.That(drum.Value, Is.EqualTo(111.2f).Within(0.01f));
        Assert.That(committed, Has.Count.EqualTo(2));

        // Past the top it stops at the limit.
        for (var i = 0; i < 3; i++)
        {
            await Click(drum, new Vector2(14, up));
        }

        Assert.That(drum.Value, Is.EqualTo(300));

        // A click on the numbers starts the typing, both kinds of point will do.
        committed.Clear();
        await Click(drum, new Vector2(34, drum.Height / 2));
        await client.WaitAssertion(() =>
        {
            Assert.That(input.HasKeyboardFocus());
            input.InsertAtCursor("25,5");
            drum.Value = 50;
            Assert.That(drum.Value, Is.EqualTo(25.5f), "News from the server must not break the typing");
            Assert.That(committed, Is.Empty);
            input.ReleaseKeyboardFocus();
            Assert.That(committed, Is.EqualTo(new[] { 25.5f }));
        });

        await Click(drum, new Vector2(34, drum.Height / 2));
        await client.WaitAssertion(() =>
        {
            input.InsertAtCursor("4");
            input.ReleaseKeyboardFocus();
            Assert.That(drum.Value, Is.EqualTo(10), "Too little is raised to the least");
        });

        // What is sent is what the drums show, and words that parse as numbers are not numbers.
        committed.Clear();
        await Click(drum, new Vector2(34, drum.Height / 2));
        await client.WaitAssertion(() =>
        {
            input.InsertAtCursor("25,04");
            Assert.That(drum.Value, Is.EqualTo(25f));
            input.SetText("NaN", true);
            input.ReleaseKeyboardFocus();
            Assert.That(committed, Is.EqualTo(new[] { 25f }));
            Assert.That(drum.Limit(float.PositiveInfinity), Is.EqualTo(300f));
            drum.Orphan();
        });
    }

    /// <summary>
    ///     A stripe squeezed to nothing used to crash the options window.
    /// </summary>
    [Test]
    public async Task FlatStripeBack()
    {
        await Pair.Client.WaitAssertion(() =>
        {
            var stripe = new StripeBack { Children = { new Control() } };
            stripe.Measure(Vector2.Zero);
            Assert.DoesNotThrow(() => stripe.Arrange(UIBox2.FromDimensions(Vector2.Zero, Vector2.Zero)));
        });
    }

    private async Task Click(Control control, Vector2 at)
    {
        foreach (var state in new[] { BoundKeyState.Down, BoundKeyState.Up })
        {
            var args = new GUIBoundKeyEventArgs(EngineKeyFunctions.UIClick, state, default, default, at, at);
            await Pair.Client.DoGuiEvent(control, args);
        }
    }
}
